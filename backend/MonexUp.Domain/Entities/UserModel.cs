using Core.Domain.Repository;
using MonexUp.Domain.Interfaces.Factory;
using MonexUp.Domain.Interfaces.Models;
using System;

namespace MonexUp.Domain.Impl.Models
{
    public class UserModel : IUserModel
    {
        private readonly IUserRepository<IUserModel, IUserDomainFactory> _repository;

        public UserModel(IUserRepository<IUserModel, IUserDomainFactory> repository)
        {
            _repository = repository;
        }

        public long UserId { get; set; }
        public string Name { get; set; }
        public string Slug { get; set; }
        public string Email { get; set; }
        public string Phone { get; set; }
        public string IdDocument { get; set; }
        public string PasswordHash { get; set; }
        public bool IsAdmin { get; set; }
        public int FailedLoginCount { get; set; }
        public DateTime? LockoutUntil { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }

        public IUserModel Insert(IUserDomainFactory factory) => _repository.Insert(this, factory);
        public IUserModel Update(IUserDomainFactory factory) => _repository.Update(this, factory);
        public IUserModel GetById(long userId, IUserDomainFactory factory) => _repository.GetById(userId, factory);
        public IUserModel GetByEmail(string email, IUserDomainFactory factory) => _repository.GetByEmail(email, factory);
        public IUserModel GetBySlug(string slug, IUserDomainFactory factory) => _repository.GetBySlug(slug, factory);
        public bool ExistEmail(string email) => _repository.ExistEmail(email);
        public bool ExistSlug(long userId, string slug) => _repository.ExistSlug(userId, slug);
    }
}
