using MonexUp.DTO.Payment;
using System.Threading;
using System.Threading.Tasks;

namespace MonexUp.Domain.Interfaces.Services
{
    /// <summary>Cobranças criadas por membros da rede (lado autenticado).</summary>
    public interface IChargeService
    {
        /// <summary>Cria a cobrança (não chama o provedor). Quem cria é o membro ativo da rede.</summary>
        Task<ChargeCreatedInfo> CreateAsync(ChargeInsertInfo info, long sellerId, CancellationToken cancellationToken = default);

        /// <summary>Cancela. Criador, gestor da rede ou admin. Devolve a situação em texto público.</summary>
        Task<string> CancelAsync(long orderId, long callerUserId, bool callerIsAdmin, CancellationToken cancellationToken = default);

        /// <summary>Reenvia o link ao cliente por email. Mesmas permissões do cancelamento.</summary>
        Task ResendAsync(long orderId, long callerUserId, bool callerIsAdmin, CancellationToken cancellationToken = default);
    }
}
