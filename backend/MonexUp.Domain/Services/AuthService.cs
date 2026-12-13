using MonexUp.Domain.Exceptions;
using MonexUp.Domain.Interfaces.Factory;
using MonexUp.Domain.Interfaces.Models;
using MonexUp.Domain.Interfaces.Services;
using MonexUp.DTO.Auth;
using MonexUp.DTO.User;
using MonexUp.Infra.Interfaces.AppServices;
using System;
using System.Threading.Tasks;

namespace MonexUp.Domain.Impl.Services
{
    public class AuthService : IAuthService
    {
        public const string INVALID_CREDENTIALS = "Email ou senha inválidos.";
        public const string EMAIL_IN_USE = "Este email já está em uso.";
        public const int MAX_FAILED_LOGINS = 5;
        public static readonly TimeSpan LOCKOUT_DURATION = TimeSpan.FromMinutes(15);

        private readonly IUserDomainFactory _factory;
        private readonly IUserService _userService;
        private readonly IPasswordHashAppService _passwordHash;
        private readonly IJwtTokenAppService _jwtToken;

        public AuthService(
            IUserDomainFactory factory,
            IUserService userService,
            IPasswordHashAppService passwordHash,
            IJwtTokenAppService jwtToken)
        {
            _factory = factory;
            _userService = userService;
            _passwordHash = passwordHash;
            _jwtToken = jwtToken;
        }

        public Task<AuthResult> RegisterAsync(RegisterInfo info)
        {
            var email = UserService.NormalizeEmail(info.Email);
            var md = _factory.BuildUserModel();
            if (md.ExistEmail(email))
                throw new ConflictException(EMAIL_IN_USE);

            md.Name = info.Name.Trim();
            md.Email = email;
            md.Slug = _userService.GenerateSlug(md.Name);
            md.Phone = UserService.OnlyDigits(info.Phone);
            md.IdDocument = UserService.OnlyDigits(info.IdDocument);
            md.PasswordHash = _passwordHash.Hash(info.Password);
            md.IsAdmin = false;
            md.FailedLoginCount = 0;
            md.LockoutUntil = null;

            return Task.FromResult(BuildResult(md.Insert(_factory)));
        }

        public Task<AuthResult> LoginAsync(LoginInfo info)
        {
            var md = _factory.BuildUserModel().GetByEmail(UserService.NormalizeEmail(info.Email), _factory);
            // Mensagem sempre genérica: não revelar se o email existe nem se a conta está bloqueada.
            if (md == null || string.IsNullOrEmpty(md.PasswordHash))
                throw new UnauthorizedException(INVALID_CREDENTIALS);

            var now = DateTime.UtcNow;
            if (md.LockoutUntil.HasValue && md.LockoutUntil.Value > now)
                throw new UnauthorizedException(INVALID_CREDENTIALS);

            var (valid, needsRehash) = _passwordHash.Verify(md.PasswordHash, info.Password ?? string.Empty);
            if (!valid)
            {
                md.FailedLoginCount++;
                if (md.FailedLoginCount >= MAX_FAILED_LOGINS)
                {
                    md.FailedLoginCount = 0;
                    md.LockoutUntil = now.Add(LOCKOUT_DURATION);
                }
                md.Update(_factory);
                throw new UnauthorizedException(INVALID_CREDENTIALS);
            }

            if (needsRehash || md.FailedLoginCount != 0 || md.LockoutUntil.HasValue)
            {
                if (needsRehash) md.PasswordHash = _passwordHash.Hash(info.Password);
                md.FailedLoginCount = 0;
                md.LockoutUntil = null;
                md = md.Update(_factory);
            }
            return Task.FromResult(BuildResult(md));
        }

        public async Task<UserInfo> GetMeAsync(long userId) =>
            await _userService.GetByIdAsync(userId) ?? throw new UnauthorizedException();

        private AuthResult BuildResult(IUserModel md)
        {
            var roles = md.IsAdmin ? new[] { "admin" } : null;
            var (token, expiresAt) = _jwtToken.Generate(md.UserId, md.Email, md.Name, roles);
            return new AuthResult { Token = token, ExpiresAt = expiresAt, User = UserService.ToInfo(md) };
        }
    }
}
