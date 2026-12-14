namespace MonexUp.DTO.Payment
{
    /// <summary>Dados do pagador para criar/atualizar o cliente no provedor.</summary>
    public class PaymentCustomerRequest
    {
        /// <summary>CPF/CNPJ (só dígitos serão usados).</summary>
        public string Document { get; set; }
        public string Name { get; set; }
        public string Email { get; set; }
        public string Phone { get; set; }

        public override string ToString() => "PaymentCustomerRequest(***)";
    }
}
