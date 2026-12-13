using MonexUp.DTO.User;
using System.Threading.Tasks;

namespace MonexUp.Domain.Interfaces.Services
{
    public interface IUserService
    {
        /// <summary>Usuário pelo id ou <c>null</c> se não existir.</summary>
        Task<UserInfo> GetByIdAsync(long userId);
        /// <summary>Usuário pelo email (normalizado) ou <c>null</c> se não existir.</summary>
        Task<UserInfo> GetByEmailAsync(string email);
        /// <summary>Usuário pelo apelido público ou <c>null</c> se não existir.</summary>
        Task<UserInfo> GetBySlugAsync(string slug);
        Task<UserPublicInfo> GetPublicBySlugAsync(string slug);
        Task<UserInfo> UpdateAsync(long userId, UserUpdateInfo info);
        /// <summary>Atualiza telefone/documento usados na cobrança; valores vazios são ignorados.</summary>
        Task<UserInfo> UpdateBillingDataAsync(long userId, string phone, string idDocument);
        Task ChangePasswordAsync(long userId, ChangePasswordInfo info);
        string GenerateSlug(string name, long userId = 0);
    }
}
