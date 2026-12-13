using Core.Domain;
using MonexUp.Domain.Exceptions;
using MonexUp.Domain.Interfaces.Factory;
using MonexUp.Domain.Interfaces.Models;
using MonexUp.Domain.Interfaces.Services;
using MonexUp.DTO.User;
using MonexUp.Infra.Interfaces.AppServices;
using System;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace MonexUp.Domain.Impl.Services
{
    public class UserService : IUserService
    {
        public const string SLUG_IN_USE = "Este apelido já está em uso.";
        public const string WRONG_CURRENT_PASSWORD = "Senha atual incorreta.";
        public static readonly Regex SLUG_PATTERN = new("^[a-z0-9]+(-[a-z0-9]+)*$", RegexOptions.Compiled);

        private readonly IUserDomainFactory _factory;
        private readonly IPasswordHashAppService _passwordHash;

        public UserService(IUserDomainFactory factory, IPasswordHashAppService passwordHash)
        {
            _factory = factory;
            _passwordHash = passwordHash;
        }

        public static string NormalizeEmail(string email) => (email ?? string.Empty).Trim().ToLowerInvariant();

        public static string OnlyDigits(string value) =>
            new string((value ?? string.Empty).Where(char.IsDigit).ToArray());

        public static UserInfo ToInfo(IUserModel md) => md == null ? null : new UserInfo
        {
            UserId = md.UserId,
            Name = md.Name,
            Slug = md.Slug,
            Email = md.Email,
            Phone = md.Phone,
            IdDocument = md.IdDocument,
            IsAdmin = md.IsAdmin,
            ImageUrl = null
        };

        public static UserPublicInfo ToPublicInfo(IUserModel md) => md == null ? null : new UserPublicInfo
        {
            UserId = md.UserId,
            Name = md.Name,
            Slug = md.Slug,
            ImageUrl = null
        };

        private IUserModel Model() => _factory.BuildUserModel();

        private IUserModel Require(long userId) =>
            Model().GetById(userId, _factory) ?? throw new UnauthorizedException();

        public Task<UserInfo> GetByIdAsync(long userId) =>
            Task.FromResult(ToInfo(Model().GetById(userId, _factory)));

        public Task<UserInfo> GetByEmailAsync(string email) =>
            Task.FromResult(ToInfo(Model().GetByEmail(NormalizeEmail(email), _factory)));

        public Task<UserInfo> GetBySlugAsync(string slug) =>
            Task.FromResult(ToInfo(Model().GetBySlug((slug ?? string.Empty).Trim().ToLowerInvariant(), _factory)));

        public Task<UserPublicInfo> GetPublicBySlugAsync(string slug) =>
            Task.FromResult(ToPublicInfo(Model().GetBySlug((slug ?? string.Empty).Trim().ToLowerInvariant(), _factory)));

        public Task<UserInfo> UpdateAsync(long userId, UserUpdateInfo info)
        {
            var md = Require(userId);
            var slug = (info.Slug ?? string.Empty).Trim().ToLowerInvariant();
            if (md.ExistSlug(userId, slug))
                throw new ConflictException(SLUG_IN_USE);

            md.Name = info.Name.Trim();
            md.Slug = slug;
            md.Phone = OnlyDigits(info.Phone);
            md.IdDocument = OnlyDigits(info.IdDocument);
            return Task.FromResult(ToInfo(md.Update(_factory)));
        }

        public Task<UserInfo> UpdateBillingDataAsync(long userId, string phone, string idDocument)
        {
            var md = Require(userId);
            var changed = false;
            var digitsPhone = OnlyDigits(phone);
            if (digitsPhone.Length > 0 && digitsPhone != md.Phone)
            {
                md.Phone = digitsPhone;
                changed = true;
            }
            var digitsDoc = OnlyDigits(idDocument);
            if (digitsDoc.Length > 0 && digitsDoc != md.IdDocument)
            {
                md.IdDocument = digitsDoc;
                changed = true;
            }
            return Task.FromResult(ToInfo(changed ? md.Update(_factory) : md));
        }

        public Task ChangePasswordAsync(long userId, ChangePasswordInfo info)
        {
            var md = Require(userId);
            if (string.IsNullOrEmpty(md.PasswordHash) || !_passwordHash.Verify(md.PasswordHash, info.CurrentPassword ?? string.Empty).Valid)
                throw new ValidationException(WRONG_CURRENT_PASSWORD);

            md.PasswordHash = _passwordHash.Hash(info.NewPassword);
            md.Update(_factory);
            return Task.CompletedTask;
        }

        public string GenerateSlug(string name, long userId = 0)
        {
            var baseSlug = SlugHelper.GerarSlug(name ?? string.Empty);
            if (string.IsNullOrEmpty(baseSlug))
                baseSlug = "usuario";
            if (baseSlug.Length > 50)
                baseSlug = baseSlug.Substring(0, 50).Trim('-');

            var model = Model();
            var candidate = baseSlug;
            for (var c = 2; model.ExistSlug(userId, candidate); c++)
                candidate = $"{baseSlug}-{c}";
            return candidate;
        }
    }
}
