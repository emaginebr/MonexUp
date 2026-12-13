using Moq;
using MonexUp.Domain.Exceptions;
using MonexUp.Domain.Impl.Services;
using MonexUp.Domain.Interfaces.Factory;
using MonexUp.Domain.Interfaces.Models;
using MonexUp.Domain.Interfaces.Services;
using MonexUp.DTO.Auth;
using MonexUp.DTO.User;
using MonexUp.Infra.Interfaces.AppServices;

namespace MonexUp.UnitTests.Services
{
    public class AuthServiceTests
    {
        private const string Email = "joao@ex.com";
        private const string StoredHash = "stored-hash";

        private readonly Mock<IUserDomainFactory> _factory;
        private readonly Mock<IUserService> _userService;
        private readonly Mock<IPasswordHashAppService> _passwordHash;
        private readonly Mock<IJwtTokenAppService> _jwtToken;
        private readonly Mock<IUserModel> _model;
        private readonly DateTime _tokenExpiresAt = new DateTime(2027, 3, 13, 12, 0, 0, DateTimeKind.Utc);
        private readonly AuthService _service;

        public AuthServiceTests()
        {
            _factory = new Mock<IUserDomainFactory>();
            _userService = new Mock<IUserService>();
            _passwordHash = new Mock<IPasswordHashAppService>();
            _jwtToken = new Mock<IJwtTokenAppService>();

            _model = new Mock<IUserModel>();
            _model.SetupAllProperties();
            _model.Setup(m => m.Insert(It.IsAny<IUserDomainFactory>()))
                .Returns(() => { _model.Object.UserId = 10; return _model.Object; });
            _model.Setup(m => m.Update(It.IsAny<IUserDomainFactory>())).Returns(() => _model.Object);
            _factory.Setup(f => f.BuildUserModel()).Returns(_model.Object);

            _jwtToken.Setup(j => j.Generate(It.IsAny<long>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<IEnumerable<string>>()))
                .Returns(("jwt-token", _tokenExpiresAt));

            _service = new AuthService(_factory.Object, _userService.Object, _passwordHash.Object, _jwtToken.Object);
        }

        private static RegisterInfo CreateRegisterInfo(string email = "  Joao@Ex.COM ") => new RegisterInfo
        {
            Name = " João Silva ",
            Email = email,
            Phone = "(11) 98888-7777",
            IdDocument = "529.982.247-25",
            Password = "Senha123"
        };

        private void SetupExistingUser(int failedLoginCount = 0, DateTime? lockoutUntil = null)
        {
            _model.Object.UserId = 10;
            _model.Object.Name = "João Silva";
            _model.Object.Email = Email;
            _model.Object.PasswordHash = StoredHash;
            _model.Object.FailedLoginCount = failedLoginCount;
            _model.Object.LockoutUntil = lockoutUntil;
            _model.Setup(m => m.GetByEmail(Email, It.IsAny<IUserDomainFactory>())).Returns(_model.Object);
        }

        private void SetupPassword(string password, bool valid, bool needsRehash = false) =>
            _passwordHash.Setup(p => p.Verify(StoredHash, password)).Returns((valid, needsRehash));

        #region RegisterAsync

        [Fact]
        public async Task RegisterAsync_WithValidData_ShouldNormalizeEmailHashPasswordAndReturnToken()
        {
            // Arrange
            _model.Setup(m => m.ExistEmail(Email)).Returns(false);
            _userService.Setup(s => s.GenerateSlug("João Silva", 0)).Returns("joao-silva");
            _passwordHash.Setup(p => p.Hash("Senha123")).Returns("new-hash");

            // Act
            var result = await _service.RegisterAsync(CreateRegisterInfo());

            // Assert
            Assert.Equal("jwt-token", result.Token);
            Assert.Equal(_tokenExpiresAt, result.ExpiresAt);
            Assert.NotNull(result.User);
            Assert.Equal(10, result.User.UserId);
            Assert.Equal(Email, result.User.Email);
            Assert.Equal("joao-silva", result.User.Slug);
            Assert.Equal("11988887777", result.User.Phone);
            Assert.Equal("52998224725", result.User.IdDocument);
            Assert.False(result.User.IsAdmin);

            Assert.Equal(Email, _model.Object.Email);
            Assert.Equal("João Silva", _model.Object.Name);
            Assert.Equal("new-hash", _model.Object.PasswordHash);
            Assert.NotEqual("Senha123", _model.Object.PasswordHash);
            _model.Verify(m => m.ExistEmail(Email), Times.Once);
            _model.Verify(m => m.Insert(It.IsAny<IUserDomainFactory>()), Times.Once);
            _jwtToken.Verify(j => j.Generate(10, Email, "João Silva", null), Times.Once);
        }

        [Theory]
        [InlineData("joao@ex.com")]
        [InlineData("  JOAO@ex.com  ")]
        public async Task RegisterAsync_WithDuplicateEmail_ShouldThrowConflict(string email)
        {
            // Arrange
            _model.Setup(m => m.ExistEmail(Email)).Returns(true);

            // Act & Assert
            var ex = await Assert.ThrowsAsync<ConflictException>(() => _service.RegisterAsync(CreateRegisterInfo(email)));
            Assert.Equal(409, ex.StatusCode);
            Assert.Equal(AuthService.EMAIL_IN_USE, ex.Message);
            _model.Verify(m => m.Insert(It.IsAny<IUserDomainFactory>()), Times.Never);
            _passwordHash.Verify(p => p.Hash(It.IsAny<string>()), Times.Never);
        }

        #endregion

        #region LoginAsync

        [Fact]
        public async Task LoginAsync_WithUnknownEmail_ShouldThrowGenericInvalidCredentials()
        {
            // Arrange
            _model.Setup(m => m.GetByEmail(It.IsAny<string>(), It.IsAny<IUserDomainFactory>())).Returns((IUserModel)null!);

            // Act & Assert
            var ex = await Assert.ThrowsAsync<UnauthorizedException>(
                () => _service.LoginAsync(new LoginInfo { Email = "nobody@ex.com", Password = "Senha123" }));
            Assert.Equal(AuthService.INVALID_CREDENTIALS, ex.Message);
        }

        [Fact]
        public async Task LoginAsync_WithWrongPassword_ShouldThrowGenericInvalidCredentialsAndIncrementCounter()
        {
            // Arrange
            SetupExistingUser(failedLoginCount: 1);
            SetupPassword("errada1", valid: false);

            // Act & Assert
            var ex = await Assert.ThrowsAsync<UnauthorizedException>(
                () => _service.LoginAsync(new LoginInfo { Email = Email, Password = "errada1" }));
            Assert.Equal(AuthService.INVALID_CREDENTIALS, ex.Message);
            Assert.Equal(2, _model.Object.FailedLoginCount);
            Assert.Null(_model.Object.LockoutUntil);
            _model.Verify(m => m.Update(It.IsAny<IUserDomainFactory>()), Times.Once);
        }

        [Fact]
        public async Task LoginAsync_WithLockedAccount_ShouldThrowSameMessageEvenWithCorrectPassword()
        {
            // Arrange
            SetupExistingUser(lockoutUntil: DateTime.UtcNow.AddMinutes(10));
            SetupPassword("Senha123", valid: true);

            // Act & Assert
            var ex = await Assert.ThrowsAsync<UnauthorizedException>(
                () => _service.LoginAsync(new LoginInfo { Email = Email, Password = "Senha123" }));
            Assert.Equal(AuthService.INVALID_CREDENTIALS, ex.Message);
            _passwordHash.Verify(p => p.Verify(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
            _jwtToken.Verify(j => j.Generate(It.IsAny<long>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<IEnumerable<string>>()), Times.Never);
        }

        [Fact]
        public async Task LoginAsync_FiveConsecutiveFailures_ShouldLockFor15MinutesAndResetCounter()
        {
            // Arrange
            SetupExistingUser();
            SetupPassword("errada1", valid: false);
            var login = new LoginInfo { Email = Email, Password = "errada1" };

            // Act
            for (var i = 0; i < AuthService.MAX_FAILED_LOGINS; i++)
            {
                await Assert.ThrowsAsync<UnauthorizedException>(() => _service.LoginAsync(login));
            }

            // Assert
            Assert.Equal(0, _model.Object.FailedLoginCount);
            Assert.NotNull(_model.Object.LockoutUntil);
            var expected = DateTime.UtcNow.AddMinutes(15);
            Assert.InRange(_model.Object.LockoutUntil!.Value, expected.AddSeconds(-10), expected.AddSeconds(1));
        }

        [Fact]
        public async Task LoginAsync_FourFailures_ShouldNotLock()
        {
            // Arrange
            SetupExistingUser();
            SetupPassword("errada1", valid: false);
            var login = new LoginInfo { Email = Email, Password = "errada1" };

            // Act
            for (var i = 0; i < AuthService.MAX_FAILED_LOGINS - 1; i++)
            {
                await Assert.ThrowsAsync<UnauthorizedException>(() => _service.LoginAsync(login));
            }

            // Assert
            Assert.Equal(4, _model.Object.FailedLoginCount);
            Assert.Null(_model.Object.LockoutUntil);
        }

        [Fact]
        public async Task LoginAsync_WithCorrectPassword_ShouldResetCounterAndReturnToken()
        {
            // Arrange
            SetupExistingUser(failedLoginCount: 3, lockoutUntil: DateTime.UtcNow.AddMinutes(-1));
            SetupPassword("Senha123", valid: true);

            // Act
            var result = await _service.LoginAsync(new LoginInfo { Email = "  JOAO@ex.com ", Password = "Senha123" });

            // Assert
            Assert.Equal("jwt-token", result.Token);
            Assert.Equal(Email, result.User.Email);
            Assert.Equal(0, _model.Object.FailedLoginCount);
            Assert.Null(_model.Object.LockoutUntil);
            _model.Verify(m => m.Update(It.IsAny<IUserDomainFactory>()), Times.Once);
        }

        [Fact]
        public async Task LoginAsync_AdminUser_ShouldIssueTokenWithAdminRole()
        {
            // Arrange
            SetupExistingUser();
            _model.Object.IsAdmin = true;
            SetupPassword("Senha123", valid: true);

            // Act
            await _service.LoginAsync(new LoginInfo { Email = Email, Password = "Senha123" });

            // Assert
            _jwtToken.Verify(j => j.Generate(10, Email, "João Silva",
                It.Is<IEnumerable<string>>(r => r != null && r.Contains("admin"))), Times.Once);
            _model.Verify(m => m.Update(It.IsAny<IUserDomainFactory>()), Times.Never);
        }

        #endregion

        #region GetMeAsync

        [Fact]
        public async Task GetMeAsync_WithUnknownUser_ShouldThrowUnauthorized()
        {
            // Arrange
            _userService.Setup(s => s.GetByIdAsync(99)).ReturnsAsync((UserInfo)null!);

            // Act & Assert
            var ex = await Assert.ThrowsAsync<UnauthorizedException>(() => _service.GetMeAsync(99));
            Assert.Equal(401, ex.StatusCode);
        }

        [Fact]
        public async Task GetMeAsync_WithExistingUser_ShouldReturnUser()
        {
            // Arrange
            _userService.Setup(s => s.GetByIdAsync(10)).ReturnsAsync(new UserInfo { UserId = 10, Email = Email });

            // Act
            var result = await _service.GetMeAsync(10);

            // Assert
            Assert.Equal(10, result.UserId);
        }

        #endregion
    }
}
