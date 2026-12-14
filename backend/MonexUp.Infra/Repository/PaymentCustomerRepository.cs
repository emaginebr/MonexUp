using Core.Domain.Repository;
using DB.Infra.Context;
using MonexUp.Domain.Interfaces.Factory;
using MonexUp.Domain.Interfaces.Models;
using System.Linq;

namespace DB.Infra.Repository
{
    public class PaymentCustomerRepository : IPaymentCustomerRepository<IPaymentCustomerModel, IPaymentCustomerDomainFactory>
    {
        private readonly MonexUpContext _ccsContext;

        public PaymentCustomerRepository(MonexUpContext ccsContext)
        {
            _ccsContext = ccsContext;
        }

        private static IPaymentCustomerModel DbToModel(IPaymentCustomerDomainFactory factory, PaymentCustomer row)
        {
            var md = factory.BuildPaymentCustomerModel();
            md.CustomerId = row.CustomerId;
            md.Document = row.Document;
            md.GatewayCustomerId = row.GatewayCustomerId;
            md.Name = row.Name;
            md.Email = row.Email;
            md.CreatedAt = row.CreatedAt;
            md.UpdatedAt = row.UpdatedAt;
            return md;
        }

        public IPaymentCustomerModel GetByDocument(string document, IPaymentCustomerDomainFactory factory)
        {
            if (string.IsNullOrWhiteSpace(document))
                return null;
            var row = _ccsContext.PaymentCustomers.FirstOrDefault(x => x.Document == document);
            return row == null ? null : DbToModel(factory, row);
        }

        public IPaymentCustomerModel Insert(IPaymentCustomerModel model, IPaymentCustomerDomainFactory factory)
        {
            var row = new PaymentCustomer
            {
                Document = model.Document,
                GatewayCustomerId = model.GatewayCustomerId,
                Name = model.Name,
                Email = model.Email,
                CreatedAt = OrderRepository.DbNow()
            };
            row.UpdatedAt = row.CreatedAt;
            _ccsContext.PaymentCustomers.Add(row);
            _ccsContext.SaveChanges();
            model.CustomerId = row.CustomerId;
            model.CreatedAt = row.CreatedAt;
            model.UpdatedAt = row.UpdatedAt;
            return model;
        }

        public IPaymentCustomerModel Update(IPaymentCustomerModel model, IPaymentCustomerDomainFactory factory)
        {
            var row = _ccsContext.PaymentCustomers.Find(model.CustomerId);
            if (row == null)
                return null;
            row.GatewayCustomerId = model.GatewayCustomerId;
            row.Name = model.Name;
            row.Email = model.Email;
            row.UpdatedAt = OrderRepository.DbNow();
            _ccsContext.SaveChanges();
            model.UpdatedAt = row.UpdatedAt;
            return model;
        }
    }
}
