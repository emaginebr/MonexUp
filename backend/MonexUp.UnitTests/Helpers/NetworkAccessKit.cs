using Moq;
using MonexUp.Domain.Interfaces.Factory;
using MonexUp.Domain.Interfaces.Models;
using MonexUp.Domain.Interfaces.Services;
using MonexUp.DTO.User;

namespace MonexUp.UnitTests.Helpers
{
    /// <summary>Permissões por rede (NetworkAccess) para os testes dos serviços de produto (spec 022).</summary>
    public static class NetworkAccessKit
    {
        public const long NetworkId = 1;
        public const long Manager = 10;
        public const long Member = 11;
        public const long Admin = 12;
        public const long Outsider = 13;
        public const long InactiveMember = 14;

        /// <summary>Fábrica de vínculos: 10 gestor, 11 membro comum, 14 membro inativo; os demais sem vínculo.</summary>
        public static Mock<IUserNetworkDomainFactory> UserNetworkFactory()
        {
            var model = new Mock<IUserNetworkModel>();
            model.Setup(m => m.Get(It.IsAny<long>(), It.IsAny<long>(), It.IsAny<IUserNetworkDomainFactory>()))
                .Returns((long network, long user, IUserNetworkDomainFactory _) =>
                {
                    if (network != NetworkId) return null!;
                    return user switch
                    {
                        Manager => Link(UserRoleEnum.NetworkManager, UserNetworkStatusEnum.Active),
                        Member => Link(UserRoleEnum.User, UserNetworkStatusEnum.Active),
                        InactiveMember => Link(UserRoleEnum.User, UserNetworkStatusEnum.Inactive),
                        _ => null!
                    };
                });
            var factory = new Mock<IUserNetworkDomainFactory>();
            factory.Setup(f => f.BuildUserNetworkModel()).Returns(model.Object);
            return factory;
        }

        /// <summary>Serviço de usuários em que só o id 12 é admin global.</summary>
        public static Mock<IUserService> UserService()
        {
            var svc = new Mock<IUserService>();
            svc.Setup(s => s.GetByIdAsync(It.IsAny<long>()))
                .ReturnsAsync((long id) => new UserInfo { UserId = id, IsAdmin = id == Admin });
            return svc;
        }

        private static IUserNetworkModel Link(UserRoleEnum role, UserNetworkStatusEnum status)
        {
            var m = new Mock<IUserNetworkModel>();
            m.SetupAllProperties();
            m.Object.Role = role;
            m.Object.Status = status;
            return m.Object;
        }
    }
}
