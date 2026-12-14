using MonexUp.Domain.Interfaces.Factory;
using System;

namespace MonexUp.Domain.Interfaces.Models
{
    /// <summary>Cliente pagador: um por CPF/CNPJ (monexup_payment_customers).</summary>
    public interface IPaymentCustomerModel
    {
        long CustomerId { get; set; }
        string Document { get; set; }
        /// <summary>Id no provedor. Nunca sai da API.</summary>
        string GatewayCustomerId { get; set; }
        string Name { get; set; }
        string Email { get; set; }
        DateTime CreatedAt { get; set; }
        DateTime UpdatedAt { get; set; }

        IPaymentCustomerModel GetByDocument(string document, IPaymentCustomerDomainFactory factory);
        IPaymentCustomerModel Insert(IPaymentCustomerDomainFactory factory);
        IPaymentCustomerModel Update(IPaymentCustomerDomainFactory factory);
    }
}
