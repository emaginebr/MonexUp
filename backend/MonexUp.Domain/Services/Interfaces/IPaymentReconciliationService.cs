using System.Threading;
using System.Threading.Tasks;

namespace MonexUp.Domain.Interfaces.Services
{
    public class PaymentReconciliationResult
    {
        public int PaymentsChecked { get; set; }
        public int PaymentsChanged { get; set; }
        public int InstallmentsCreated { get; set; }
        public int EventsReprocessed { get; set; }
        public int Failures { get; set; }
    }

    /// <summary>Rede de segurança do webhook: pendentes/vencidas, parcelas novas de assinaturas e eventos pendentes.</summary>
    public interface IPaymentReconciliationService
    {
        Task<PaymentReconciliationResult> RunAsync(CancellationToken cancellationToken = default);
    }
}
