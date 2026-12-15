using System.Threading.Tasks;
using MonexUp.Domain.Exceptions;
using MonexUp.Domain.Interfaces.Factory;
using MonexUp.Domain.Interfaces.Services;
using MonexUp.DTO.User;

namespace MonexUp.Domain.Impl.Services
{
    /// <summary>
    /// Permissões por rede. Escrita: <c>NetworkManager</c> da rede ou admin global.
    /// Leitura: membro ativo com <c>Role &gt;= User</c> ou admin global.
    /// </summary>
    public static class NetworkAccess
    {
        public static async Task<bool> IsManagerAsync(IUserNetworkDomainFactory userNetworkFactory, IUserService userService, long networkId, long userId)
        {
            var access = userNetworkFactory.BuildUserNetworkModel().Get(networkId, userId, userNetworkFactory);
            if (access != null && access.Role == UserRoleEnum.NetworkManager)
                return true;
            return await IsAdminAsync(userService, userId);
        }

        /// <summary>Lança MonexUpException 403 com a mensagem informada se o usuário não for gestor da rede nem admin.</summary>
        public static async Task EnsureManagerAsync(IUserNetworkDomainFactory userNetworkFactory, IUserService userService, long networkId, long userId, string forbiddenMessage)
        {
            if (!await IsManagerAsync(userNetworkFactory, userService, networkId, userId))
                throw new MonexUpException(403, forbiddenMessage);
        }

        public static async Task<bool> CanReadAsync(IUserNetworkDomainFactory userNetworkFactory, IUserService userService, long networkId, long userId)
        {
            var access = userNetworkFactory.BuildUserNetworkModel().Get(networkId, userId, userNetworkFactory);
            if (access != null && access.Status == UserNetworkStatusEnum.Active && access.Role >= UserRoleEnum.User)
                return true;
            return await IsAdminAsync(userService, userId);
        }

        public static async Task EnsureReaderAsync(IUserNetworkDomainFactory userNetworkFactory, IUserService userService, long networkId, long userId, string forbiddenMessage)
        {
            if (!await CanReadAsync(userNetworkFactory, userService, networkId, userId))
                throw new MonexUpException(403, forbiddenMessage);
        }

        private static async Task<bool> IsAdminAsync(IUserService userService, long userId)
        {
            var user = await userService.GetByIdAsync(userId);
            return user != null && user.IsAdmin;
        }
    }
}
