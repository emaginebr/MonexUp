using Core.Domain.Repository;
using MonexUp.Domain.Impl.Models;
using MonexUp.Domain.Interfaces.Factory;
using MonexUp.Domain.Interfaces.Models;

namespace MonexUp.Domain.Impl.Factory
{
    public class UserDomainFactory : IUserDomainFactory
    {
        private readonly IUserRepository<IUserModel, IUserDomainFactory> _repository;

        public UserDomainFactory(IUserRepository<IUserModel, IUserDomainFactory> repository)
        {
            _repository = repository;
        }

        public IUserModel BuildUserModel() => new UserModel(_repository);
    }
}
