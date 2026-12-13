using MonexUp.Domain.Interfaces.Factory;
using System;

namespace MonexUp.Domain.Interfaces.Models
{
    public interface IUserModel
    {
        long UserId { get; set; }
        string Name { get; set; }
        string Slug { get; set; }
        string Email { get; set; }
        string Phone { get; set; }
        string IdDocument { get; set; }
        string PasswordHash { get; set; }
        bool IsAdmin { get; set; }
        int FailedLoginCount { get; set; }
        DateTime? LockoutUntil { get; set; }
        DateTime CreatedAt { get; set; }
        DateTime UpdatedAt { get; set; }

        IUserModel Insert(IUserDomainFactory factory);
        IUserModel Update(IUserDomainFactory factory);
        IUserModel GetById(long userId, IUserDomainFactory factory);
        IUserModel GetByEmail(string email, IUserDomainFactory factory);
        IUserModel GetBySlug(string slug, IUserDomainFactory factory);
        bool ExistEmail(string email);
        bool ExistSlug(long userId, string slug);
    }
}
