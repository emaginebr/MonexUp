using DB.Infra.Context;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using MonexUp.Domain.Interfaces.Factory;
using MonexUp.Domain.Interfaces.Models;
using MonexUp.Domain.Interfaces.Services;
using Npgsql;
using System;
using System.Linq;

namespace DB.Infra.Services
{
    public class BillingFeeService : IBillingFeeService
    {
        private const double PLATAFORM_FEE = 0.05;

        private readonly MonexUpContext _context;
        private readonly INetworkDomainFactory _networkFactory;
        private readonly ILogger<BillingFeeService> _logger;

        public BillingFeeService(MonexUpContext context, INetworkDomainFactory networkFactory, ILogger<BillingFeeService> logger)
        {
            _context = context;
            _networkFactory = networkFactory;
            _logger = logger;
        }

        public int RecordFeesForPayment(long paymentId)
        {
            var payment = _context.OrderPayments.FirstOrDefault(x => x.PaymentId == paymentId);
            if (payment == null)
            {
                _logger.LogWarning("Commission skipped: payment {PaymentId} not found.", paymentId);
                return 0;
            }

            var order = _context.Orders.FirstOrDefault(x => x.OrderId == payment.OrderId);
            if (order == null)
            {
                _logger.LogWarning("Commission skipped: order {OrderId} of payment {PaymentId} not found.", payment.OrderId, paymentId);
                return 0;
            }

            var networkId = order.NetworkId;
            var network = _networkFactory.BuildNetworkModel().GetById(networkId, _networkFactory);
            if (network == null) return 0;

            // Base da comissão = valor efetivamente pago e conferido (nunca o valor do corpo do aviso).
            var paid = payment.PaidAmount ?? payment.Amount;
            var effectiveCents = (long)Math.Round(paid * 100m, MidpointRounding.AwayFromZero);

            if (effectiveCents <= 0)
            {
                // Sem valor positivo pago não há comissão: nunca criar linha com amount = 0.
                _logger.LogWarning(
                    "Commission skipped: no positive paid amount for payment {PaymentId} (network {NetworkId}).",
                    paymentId, networkId);
                return 0;
            }

            var paidAmount = effectiveCents / 100.0;
            var paidAtBase = payment.PaidAt ?? DateTime.UtcNow;
            var paidAtUnspec = DateTime.SpecifyKind(paidAtBase, DateTimeKind.Unspecified);
            var withdrawalDue = DateTime.SpecifyKind(paidAtBase.Date.AddDays(network.WithdrawalPeriod), DateTimeKind.Unspecified);
            var inserted = 0;

            if (network.Plan == MonexUp.DTO.Network.NetworkPlanEnum.Free)
            {
                inserted += InsertFeeIfAbsent(
                    paymentId,
                    networkId: null,
                    userId: null,
                    role: null,
                    amount: Math.Round(paidAmount * PLATAFORM_FEE, 2),
                    paidAmountCents: effectiveCents,
                    paidAt: paidAtUnspec,
                    withdrawalDueDate: withdrawalDue);
            }

            if (network.Commission > 0)
            {
                inserted += InsertFeeIfAbsent(
                    paymentId,
                    networkId: networkId,
                    userId: null,
                    role: null,
                    amount: Math.Round(paidAmount * (network.Commission / 100.0), 2),
                    paidAmountCents: effectiveCents,
                    paidAt: paidAtUnspec,
                    withdrawalDueDate: withdrawalDue);
            }

            if (order.SellerId.HasValue && order.SellerId.Value > 0)
            {
                var profile = _context.UserNetworks
                    .Where(un => un.NetworkId == networkId && un.UserId == order.SellerId.Value)
                    .Select(un => un.Profile)
                    .FirstOrDefault();
                if (profile != null && profile.Commission > 0)
                {
                    inserted += InsertFeeIfAbsent(
                        paymentId,
                        networkId: null,
                        userId: order.SellerId.Value,
                        role: null,
                        amount: Math.Round(paidAmount * (profile.Commission / 100.0), 2),
                        paidAmountCents: effectiveCents,
                        paidAt: paidAtUnspec,
                        withdrawalDueDate: withdrawalDue);
                }
            }

            return inserted;
        }

        public int ReversePayment(long paymentId, decimal refundedAmount, decimal originalPaidAmount)
        {
            if (originalPaidAmount <= 0 || refundedAmount <= 0) return 0;
            var nowUnspec = DateTime.SpecifyKind(DateTime.UtcNow, DateTimeKind.Unspecified);

            if (refundedAmount >= originalPaidAmount)
            {
                return _context.Database.ExecuteSqlInterpolated(
                    $@"UPDATE monexup_invoice_fees
                       SET reversed_at = {nowUnspec}
                       WHERE payment_id = {paymentId} AND reversed_at IS NULL");
            }

            var factor = (double)(refundedAmount / originalPaidAmount);
            return _context.Database.ExecuteSqlInterpolated(
                $@"INSERT INTO monexup_invoice_fees
                       (payment_id, network_id, user_id, role, amount, paid_amount_cents_at_record, paid_at, withdrawal_due_date, reversed_at)
                   SELECT payment_id, network_id, user_id, role,
                          ROUND((-amount * {factor})::numeric, 2),
                          paid_amount_cents_at_record, paid_at, withdrawal_due_date, {nowUnspec}
                   FROM monexup_invoice_fees
                   WHERE payment_id = {paymentId} AND reversed_at IS NULL");
        }

        private int InsertFeeIfAbsent(long paymentId, long? networkId, long? userId, int? role, double amount, long paidAmountCents, DateTime paidAt, DateTime withdrawalDueDate)
        {
            // Never mint a zero (or negative) commission row. A fee that computes to 0
            // (no percentage, or an amount too small to round to a cent) is simply "no
            // commission" and must not create a ledger entry.
            if (amount <= 0)
            {
                return 0;
            }

            var row = new InvoiceFee
            {
                PaymentId = paymentId,
                NetworkId = networkId,
                UserId = userId,
                Role = role,
                Amount = amount,
                PaidAmountCentsAtRecord = paidAmountCents,
                PaidAt = paidAt,
                WithdrawalDueDate = withdrawalDueDate
            };
            try
            {
                _context.Add(row);
                _context.SaveChanges();
                return 1;
            }
            catch (DbUpdateException ex)
            {
                // Detach the failed row so a subsequent SaveChanges (the next fee) isn't
                // re-attempted against the broken entity and cascade-fail.
                _context.Entry(row).State = EntityState.Detached;

                // A unique-index violation (23505) is the expected idempotency signal:
                // this fee was already recorded for (invoice, user, role). Anything else is
                // a real failure (schema drift, FK, connectivity) that must NOT be swallowed
                // silently — otherwise commissions vanish with no trace.
                if (ex.InnerException is PostgresException pg && pg.SqlState == PostgresErrorCodes.UniqueViolation)
                {
                    return 0;
                }

                _logger.LogError(ex,
                    "Failed to record commission fee row. paymentId={PaymentId}, networkId={NetworkId}, userId={UserId}, role={Role}, amount={Amount}.",
                    paymentId, networkId, userId, role, amount);
                return 0;
            }
        }
    }
}
