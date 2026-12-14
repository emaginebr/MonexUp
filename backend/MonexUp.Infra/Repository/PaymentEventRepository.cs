using Core.Domain.Repository;
using DB.Infra.Context;
using Microsoft.EntityFrameworkCore;
using MonexUp.Domain.Interfaces.Factory;
using MonexUp.Domain.Interfaces.Models;
using Npgsql;
using System;
using System.Collections.Generic;
using System.Linq;

namespace DB.Infra.Repository
{
    public class PaymentEventRepository : IPaymentEventRepository<IPaymentEventModel, IPaymentEventDomainFactory>
    {
        private const int MAX_ERROR = 250;

        private readonly MonexUpContext _ccsContext;

        public PaymentEventRepository(MonexUpContext ccsContext)
        {
            _ccsContext = ccsContext;
        }

        private static IPaymentEventModel DbToModel(IPaymentEventDomainFactory factory, PaymentEvent row)
        {
            var md = factory.BuildPaymentEventModel();
            md.EventId = row.EventId;
            md.GatewayEventId = row.GatewayEventId;
            md.EventType = row.EventType;
            md.GatewayPaymentId = row.GatewayPaymentId;
            md.ReceivedAt = row.ReceivedAt;
            md.ProcessedAt = row.ProcessedAt;
            md.Error = row.Error;
            return md;
        }

        public bool TryInsert(IPaymentEventModel model, IPaymentEventDomainFactory factory)
        {
            var row = new PaymentEvent
            {
                GatewayEventId = model.GatewayEventId,
                EventType = model.EventType,
                GatewayPaymentId = model.GatewayPaymentId,
                ReceivedAt = OrderRepository.DbNow()
            };
            _ccsContext.PaymentEvents.Add(row);
            try
            {
                _ccsContext.SaveChanges();
            }
            catch (DbUpdateException ex) when (ex.InnerException is PostgresException pg && pg.SqlState == PostgresErrorCodes.UniqueViolation)
            {
                // Aviso repetido: descarta a linha rejeitada para não contaminar o próximo SaveChanges.
                _ccsContext.Entry(row).State = EntityState.Detached;
                return false;
            }
            model.EventId = row.EventId;
            model.ReceivedAt = row.ReceivedAt;
            return true;
        }

        public IPaymentEventModel GetByGatewayEventId(string gatewayEventId, IPaymentEventDomainFactory factory)
        {
            if (string.IsNullOrWhiteSpace(gatewayEventId))
                return null;
            var row = _ccsContext.PaymentEvents.FirstOrDefault(x => x.GatewayEventId == gatewayEventId);
            return row == null ? null : DbToModel(factory, row);
        }

        public void MarkProcessed(long eventId, string error)
        {
            var row = _ccsContext.PaymentEvents.Find(eventId);
            if (row == null)
                return;
            row.ProcessedAt = string.IsNullOrEmpty(error) ? OrderRepository.DbNow() : (DateTime?)null;
            row.Error = string.IsNullOrEmpty(error) ? null : (error.Length > MAX_ERROR ? error.Substring(0, MAX_ERROR) : error);
            _ccsContext.SaveChanges();
        }

        public IEnumerable<IPaymentEventModel> ListUnprocessed(DateTime receivedBefore, int max, IPaymentEventDomainFactory factory)
        {
            return _ccsContext.PaymentEvents
                .Where(x => x.ProcessedAt == null && x.ReceivedAt < receivedBefore)
                .OrderBy(x => x.EventId)
                .Take(max)
                .ToList()
                .Select(x => DbToModel(factory, x));
        }
    }
}
