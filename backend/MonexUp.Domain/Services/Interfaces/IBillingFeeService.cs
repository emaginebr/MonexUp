namespace MonexUp.Domain.Interfaces.Services
{
    public interface IBillingFeeService
    {
        /// <summary>
        /// Grava as comissões de uma parcela paga (plataforma, rede e vendedor). Idempotente pelo índice único
        /// (payment_id, user_id, role). Devolve quantas linhas novas entraram.
        /// </summary>
        int RecordFeesForPayment(long paymentId);

        /// <summary>
        /// Estorna as comissões da parcela. Estorno total marca as linhas como revertidas; parcial insere
        /// linhas negativas proporcionais. Devolve as linhas afetadas.
        /// </summary>
        int ReversePayment(long paymentId, decimal refundedAmount, decimal originalPaidAmount);
    }
}
