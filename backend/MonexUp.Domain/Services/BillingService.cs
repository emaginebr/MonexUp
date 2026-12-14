using Microsoft.Extensions.Logging;
using MonexUp.Domain.Interfaces.Factory;
using MonexUp.Domain.Interfaces.Models;
using MonexUp.Domain.Interfaces.Services;
using MonexUp.DTO.Invoice;
using MonexUp.DTO.Order;
using MonexUp.DTO.Payment;
using MonexUp.DTO.User;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace MonexUp.Domain.Impl.Services
{
    public class BillingService : IBillingService
    {
        private readonly INetworkDomainFactory _networkFactory;
        private readonly IUserNetworkDomainFactory _userNetworkFactory;
        private readonly IInvoiceFeeDomainFactory _feeFactory;
        private readonly IOrderDomainFactory _orderFactory;
        private readonly IOrderPaymentDomainFactory _paymentFactory;
        private readonly INetworkService _networkService;
        private readonly IUserService _userService;
        private readonly ILogger<BillingService> _logger;

        public BillingService(
            INetworkDomainFactory networkFactory,
            IUserNetworkDomainFactory userNetworkFactory,
            IInvoiceFeeDomainFactory feeFactory,
            IOrderDomainFactory orderFactory,
            IOrderPaymentDomainFactory paymentFactory,
            INetworkService networkService,
            IUserService userService,
            ILogger<BillingService> logger)
        {
            _networkFactory = networkFactory;
            _userNetworkFactory = userNetworkFactory;
            _feeFactory = feeFactory;
            _orderFactory = orderFactory;
            _paymentFactory = paymentFactory;
            _networkService = networkService;
            _userService = userService;
            _logger = logger;
        }

        public async Task<StatementListPagedResult> SearchStatement(StatementSearchParam param, string token)
        {
            int pageCount = 0;
            var fees = _feeFactory.BuildInvoiceFeeModel().Search(param.NetworkId, param.UserId, param.Ini, param.End, param.PageNum, out pageCount, _feeFactory);
            var statements = new List<StatementInfo>();
            foreach (var fee in fees)
            {
                statements.Add(await GetStatementInfo(fee, token));
            }
            return new StatementListPagedResult
            {
                PageNum = param.PageNum,
                PageCount = pageCount,
                Statements = statements
            };
        }

        public double GetBalance(long? networkId, long? userId)
        {
            return _feeFactory.BuildInvoiceFeeModel().GetBalance(networkId, userId);
        }

        public double GetAvailableBalance(long userId)
        {
            return _feeFactory.BuildInvoiceFeeModel().GetAvailableBalance(userId);
        }

        public MemberBalanceInfo GetMemberBalance(long networkId, long userId)
        {
            var fee = _feeFactory.BuildInvoiceFeeModel();
            var total = fee.GetTotalBalance(networkId, userId);
            var released = fee.GetReleasedBalance(networkId, userId);
            return new MemberBalanceInfo
            {
                Total = total,
                Released = released,
                Maturing = total - released
            };
        }

        public MemberBalanceInfo GetNetworkBalance(long networkId)
        {
            var fee = _feeFactory.BuildInvoiceFeeModel();
            // userId == null → network own-cut rows (UserId IS NULL).
            var total = fee.GetTotalBalance(networkId, null);
            var released = fee.GetReleasedBalance(networkId, null);
            return new MemberBalanceInfo
            {
                Total = total,
                Released = released,
                Maturing = total - released
            };
        }

        public async Task<InvoiceListPagedResult> SearchInvoicesAsync(InvoiceSearchParam param, long callerUserId, string token, CancellationToken ct = default)
        {
            var pageSize = Math.Min(Math.Max(param?.PageSize ?? 20, 1), 50);
            var pageNum = param == null || param.PageNum <= 0 ? 1 : param.PageNum;
            var empty = new InvoiceListPagedResult
            {
                Invoices = new List<PaymentListItemInfo>(),
                PageNum = pageNum,
                PageSize = pageSize,
                TotalCount = 0,
                TotalPages = 0,
                PageCount = 0
            };

            if (param == null || param.NetworkId <= 0)
            {
                return empty;
            }

            // Visibilidade por papel:
            //  - Administrator / NetworkManager: toda a rede
            //  - Seller: cobranças em que é o vendedor
            //  - User: cobranças vinculadas ao próprio usuário
            var un = _userNetworkFactory.BuildUserNetworkModel().Get(param.NetworkId, callerUserId, _userNetworkFactory);
            var role = un?.Role ?? UserRoleEnum.MoRole;

            long? filterUserId = null;
            long? filterSellerId = null;
            switch (role)
            {
                case UserRoleEnum.Administrator:
                case UserRoleEnum.NetworkManager:
                    break;
                case UserRoleEnum.Seller:
                    filterSellerId = callerUserId;
                    break;
                case UserRoleEnum.User:
                    filterUserId = callerUserId;
                    break;
                default:
                    // Sem papel válido na rede: nada (o controller já barra antes, isto é a rede de segurança).
                    return empty;
            }

            var rows = _paymentFactory.BuildOrderPaymentModel().Search(
                param.NetworkId, filterUserId, filterSellerId, param.Status, param.Keyword,
                param.FromDate, param.ToDate, pageNum, pageSize, out var totalCount, _paymentFactory);

            var orderCache = new Dictionary<long, IOrderModel>();
            var sellerCache = new Dictionary<long, string>();
            var items = new List<PaymentListItemInfo>();
            foreach (var payment in rows)
            {
                if (!orderCache.TryGetValue(payment.OrderId, out var order))
                {
                    order = _orderFactory.BuildOrderModel().GetById(payment.OrderId, _orderFactory);
                    orderCache[payment.OrderId] = order;
                }
                if (order == null)
                {
                    continue;
                }

                string sellerName = null;
                if (order.SellerId.HasValue && !sellerCache.TryGetValue(order.SellerId.Value, out sellerName))
                {
                    sellerName = (await _userService.GetByIdAsync(order.SellerId.Value))?.Name;
                    sellerCache[order.SellerId.Value] = sellerName;
                }

                var item = new PaymentListItemInfo();
                PaymentMapper.Fill(item, payment, order, sellerName);
                items.Add(item);
            }

            var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);
            return new InvoiceListPagedResult
            {
                Invoices = items,
                PageNum = pageNum,
                PageSize = pageSize,
                TotalCount = totalCount,
                TotalPages = totalPages,
                PageCount = totalPages
            };
        }

        public async Task<PaymentDetailInfo> GetPaymentDetailAsync(long networkId, long paymentId, long callerUserId, CancellationToken ct = default)
        {
            var payment = _paymentFactory.BuildOrderPaymentModel().GetById(paymentId, _paymentFactory);
            if (payment == null)
            {
                return null;
            }

            var order = _orderFactory.BuildOrderModel().GetById(payment.OrderId, _orderFactory);
            if (order == null || order.NetworkId != networkId)
            {
                return null;
            }

            var role = _userNetworkFactory.BuildUserNetworkModel().Get(networkId, callerUserId, _userNetworkFactory)?.Role ?? UserRoleEnum.MoRole;
            var visible = role == UserRoleEnum.Administrator
                || role == UserRoleEnum.NetworkManager
                || (role == UserRoleEnum.Seller && order.SellerId == callerUserId)
                || (role == UserRoleEnum.User && order.UserId == callerUserId);
            if (!visible)
            {
                return null;
            }

            string sellerName = null;
            if (order.SellerId.HasValue)
            {
                sellerName = (await _userService.GetByIdAsync(order.SellerId.Value))?.Name;
            }

            var detail = new PaymentDetailInfo();
            PaymentMapper.Fill(detail, payment, order, sellerName);
            foreach (var fee in _feeFactory.BuildInvoiceFeeModel().ListByPayment(paymentId, _feeFactory))
            {
                detail.Fees.Add(new InvoiceFeeInfo
                {
                    FeeId = fee.FeeId,
                    PaymentId = fee.PaymentId,
                    NetworkId = fee.NetworkId,
                    UserId = fee.UserId,
                    Amount = fee.Amount,
                    PaidAt = fee.PaidAt,
                    WithdrawalDueDate = fee.WithdrawalDueDate
                });
            }
            return detail;
        }

        private async Task<StatementInfo> GetStatementInfo(IInvoiceFeeModel fee, string token)
        {
            string networkName = null;
            string buyerName = null;
            string sellerName = null;
            string description = null;
            long? sellerId = null;
            long? buyerUserId = null;

            if (fee.NetworkId.HasValue)
            {
                var net = _networkService.GetById(fee.NetworkId.Value);
                networkName = net?.Name;
            }

            if (fee.PaymentId.HasValue)
            {
                var payment = _paymentFactory.BuildOrderPaymentModel().GetById(fee.PaymentId.Value, _paymentFactory);
                var order = payment == null ? null : _orderFactory.BuildOrderModel().GetById(payment.OrderId, _orderFactory);
                if (order != null)
                {
                    if (string.IsNullOrEmpty(networkName))
                    {
                        var net = _networkService.GetById(order.NetworkId);
                        networkName = net?.Name;
                    }
                    sellerId = order.SellerId;
                    buyerUserId = order.UserId;

                    // O comprador é o pagador da cobrança (pode não ter conta MonexUp).
                    buyerName = order.CustomerName;

                    if (order.SellerId.HasValue)
                    {
                        var seller = await _userService.GetByIdAsync(order.SellerId.Value);
                        sellerName = seller?.Name;
                    }

                    description = order.Description;
                }
            }

            var reversed = fee.ReversedAt.HasValue;
            string status;
            if (reversed)
            {
                status = "reversed";
            }
            else if (fee.WithdrawalDueDate.HasValue && fee.WithdrawalDueDate.Value <= DateTime.Today)
            {
                status = "released";
            }
            else
            {
                status = "maturing";
            }

            return new StatementInfo
            {
                PaymentId = fee.PaymentId,
                FeeId = fee.FeeId,
                NetworkId = fee.NetworkId,
                NetworkName = networkName,
                UserId = buyerUserId,
                BuyerName = buyerName,
                SellerId = sellerId,
                SellerName = sellerName,
                Description = description,
                Amount = fee.Amount,
                PaidAt = fee.PaidAt,
                WithdrawalDueDate = fee.WithdrawalDueDate,
                Reversed = reversed,
                Status = status
            };
        }

        private bool IsManager(long userId, long networkId)
        {
            var un = _userNetworkFactory.BuildUserNetworkModel().Get(networkId, userId, _userNetworkFactory);
            if (un == null) return false;
            return un.Role == UserRoleEnum.NetworkManager || un.Role == UserRoleEnum.Administrator;
        }

        private bool IsMember(long userId, long networkId)
        {
            var un = _userNetworkFactory.BuildUserNetworkModel().Get(networkId, userId, _userNetworkFactory);
            return un != null && un.Role >= UserRoleEnum.User;
        }
    }
}
