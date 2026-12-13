using MonexUp.DTO.Auth;
using MonexUp.DTO.User;
using System.Threading.Tasks;

namespace MonexUp.Domain.Interfaces.Services
{
    public interface IAuthService
    {
        Task<AuthResult> RegisterAsync(RegisterInfo info);
        Task<AuthResult> LoginAsync(LoginInfo info);
        Task<UserInfo> GetMeAsync(long userId);
    }
}
