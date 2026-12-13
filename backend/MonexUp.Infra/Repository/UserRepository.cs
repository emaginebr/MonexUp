using Core.Domain.Repository;
using DB.Infra.Context;
using MonexUp.Domain.Interfaces.Factory;
using MonexUp.Domain.Interfaces.Models;
using System;
using System.Linq;

namespace DB.Infra.Repository
{
    public class UserRepository : IUserRepository<IUserModel, IUserDomainFactory>
    {
        private readonly MonexUpContext _ccsContext;

        public UserRepository(MonexUpContext ccsContext)
        {
            _ccsContext = ccsContext;
        }

        private static DateTime? ToDb(DateTime? value) =>
            value.HasValue ? DateTime.SpecifyKind(value.Value, DateTimeKind.Unspecified) : null;

        private static DateTime? FromDb(DateTime? value) =>
            value.HasValue ? DateTime.SpecifyKind(value.Value, DateTimeKind.Utc) : null;

        private static IUserModel DbToModel(IUserDomainFactory factory, User row)
        {
            var md = factory.BuildUserModel();
            md.UserId = row.UserId;
            md.Name = row.Name;
            md.Slug = row.Slug;
            md.Email = row.Email;
            md.Phone = row.Phone;
            md.IdDocument = row.IdDocument;
            md.PasswordHash = row.PasswordHash;
            md.IsAdmin = row.IsAdmin;
            md.FailedLoginCount = row.FailedLoginCount;
            md.LockoutUntil = FromDb(row.LockoutUntil);
            md.CreatedAt = FromDb(row.CreatedAt).Value;
            md.UpdatedAt = FromDb(row.UpdatedAt).Value;
            return md;
        }

        private static void ModelToDb(IUserModel md, User row)
        {
            row.Name = md.Name;
            row.Slug = md.Slug;
            row.Email = md.Email;
            row.Phone = md.Phone;
            row.IdDocument = md.IdDocument;
            row.PasswordHash = md.PasswordHash;
            row.IsAdmin = md.IsAdmin;
            row.FailedLoginCount = md.FailedLoginCount;
            row.LockoutUntil = ToDb(md.LockoutUntil);
            row.UpdatedAt = ToDb(DateTime.UtcNow).Value;
        }

        public IUserModel Insert(IUserModel model, IUserDomainFactory factory)
        {
            var row = new User { CreatedAt = ToDb(DateTime.UtcNow).Value };
            ModelToDb(model, row);
            _ccsContext.Users.Add(row);
            _ccsContext.SaveChanges();
            return DbToModel(factory, row);
        }

        public IUserModel Update(IUserModel model, IUserDomainFactory factory)
        {
            var row = _ccsContext.Users.Find(model.UserId)
                ?? throw new InvalidOperationException($"Usuário {model.UserId} não encontrado.");
            ModelToDb(model, row);
            _ccsContext.SaveChanges();
            return DbToModel(factory, row);
        }

        public IUserModel GetById(long userId, IUserDomainFactory factory)
        {
            var row = _ccsContext.Users.FirstOrDefault(x => x.UserId == userId);
            return row == null ? null : DbToModel(factory, row);
        }

        public IUserModel GetByEmail(string email, IUserDomainFactory factory)
        {
            var row = _ccsContext.Users.FirstOrDefault(x => x.Email == email);
            return row == null ? null : DbToModel(factory, row);
        }

        public IUserModel GetBySlug(string slug, IUserDomainFactory factory)
        {
            var row = _ccsContext.Users.FirstOrDefault(x => x.Slug == slug);
            return row == null ? null : DbToModel(factory, row);
        }

        public bool ExistEmail(string email) => _ccsContext.Users.Any(x => x.Email == email);

        public bool ExistSlug(long userId, string slug) =>
            _ccsContext.Users.Any(x => x.Slug == slug && x.UserId != userId);
    }
}
