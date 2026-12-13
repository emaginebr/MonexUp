using Moq;
using MonexUp.Domain.Exceptions;
using MonexUp.Domain.Impl.Services;
using MonexUp.Domain.Interfaces.Factory;
using MonexUp.Domain.Interfaces.Models;
using MonexUp.DTO.User;
using MonexUp.Infra.Interfaces.AppServices;

namespace MonexUp.UnitTests.Services
{
    public class UserServiceTests
    {
        private const long UserId = 10;

        private readonly Mock<IUserDomainFactory> _factory;
        private readonly Mock<IPasswordHashAppService> _passwordHash;
        private readonly Mock<IUserModel> _model;
        private readonly UserService _service;

        public UserServiceTests()
        {
            _factory = new Mock<IUserDomainFactory>();
            _passwordHash = new Mock<IPasswordHashAppService>();

            _model = new Mock<IUserModel>();
            _model.SetupAllProperties();
            _model.Setup(m => m.Update(It.IsAny<IUserDomainFactory>())).Returns(() => _model.Object);
            _factory.Setup(f => f.BuildUserModel()).Returns(_model.Object);

            _service = new UserService(_factory.Object, _passwordHash.Object);
        }

        private void SetupExistingUser()
        {
            _model.Object.UserId = UserId;
            _model.Object.Name = "João Silva";
            _model.Object.Slug = "joao-silva";
            _model.Object.Email = "joao@ex.com";
            _model.Object.Phone = "11988887777";
            _model.Object.IdDocument = "52998224725";
            _model.Object.PasswordHash = "stored-hash";
            _model.Setup(m => m.GetById(UserId, It.IsAny<IUserDomainFactory>())).Returns(_model.Object);
        }

        #region GenerateSlug

        [Fact]
        public void GenerateSlug_WhenBaseIsFree_ShouldReturnBaseSlug()
        {
            _model.Setup(m => m.ExistSlug(0, It.IsAny<string>())).Returns(false);

            Assert.Equal("joao-silva", _service.GenerateSlug("João Silva"));
        }

        [Fact]
        public void GenerateSlug_WhenBaseIsTaken_ShouldAppendSuffix2()
        {
            _model.Setup(m => m.ExistSlug(0, "joao-silva")).Returns(true);
            _model.Setup(m => m.ExistSlug(0, "joao-silva-2")).Returns(false);

            Assert.Equal("joao-silva-2", _service.GenerateSlug("João Silva"));
        }

        [Fact]
        public void GenerateSlug_WhenBaseAndSuffix2AreTaken_ShouldAppendSuffix3()
        {
            _model.Setup(m => m.ExistSlug(0, "joao-silva")).Returns(true);
            _model.Setup(m => m.ExistSlug(0, "joao-silva-2")).Returns(true);
            _model.Setup(m => m.ExistSlug(0, "joao-silva-3")).Returns(false);

            Assert.Equal("joao-silva-3", _service.GenerateSlug("João Silva"));
        }

        [Fact]
        public void GenerateSlug_WithEmptyName_ShouldFallBackToUsuario()
        {
            _model.Setup(m => m.ExistSlug(0, It.IsAny<string>())).Returns(false);

            Assert.Equal("usuario", _service.GenerateSlug("   "));
        }

        #endregion

        #region UpdateAsync

        [Fact]
        public async Task UpdateAsync_WithSlugInUse_ShouldThrowConflict()
        {
            // Arrange
            SetupExistingUser();
            _model.Setup(m => m.ExistSlug(UserId, "em-uso")).Returns(true);
            var info = new UserUpdateInfo { Name = "João", Slug = " Em-Uso ", Phone = "11988887777", IdDocument = "52998224725" };

            // Act & Assert
            var ex = await Assert.ThrowsAsync<ConflictException>(() => _service.UpdateAsync(UserId, info));
            Assert.Equal(UserService.SLUG_IN_USE, ex.Message);
            _model.Verify(m => m.Update(It.IsAny<IUserDomainFactory>()), Times.Never);
        }

        [Fact]
        public async Task UpdateAsync_WithFreeSlug_ShouldPersistNormalizedData()
        {
            // Arrange
            SetupExistingUser();
            _model.Setup(m => m.ExistSlug(UserId, "novo-apelido")).Returns(false);
            var info = new UserUpdateInfo { Name = " João S. ", Slug = "novo-apelido", Phone = "(21) 97777-6666", IdDocument = "11.222.333/0001-81" };

            // Act
            var result = await _service.UpdateAsync(UserId, info);

            // Assert
            Assert.Equal("João S.", result.Name);
            Assert.Equal("novo-apelido", result.Slug);
            Assert.Equal("21977776666", result.Phone);
            Assert.Equal("11222333000181", result.IdDocument);
            _model.Verify(m => m.Update(It.IsAny<IUserDomainFactory>()), Times.Once);
        }

        #endregion

        #region ChangePasswordAsync

        [Fact]
        public async Task ChangePasswordAsync_WithWrongCurrentPassword_ShouldThrowValidation()
        {
            // Arrange
            SetupExistingUser();
            _passwordHash.Setup(p => p.Verify("stored-hash", "errada1")).Returns((false, false));

            // Act & Assert
            var ex = await Assert.ThrowsAsync<ValidationException>(() => _service.ChangePasswordAsync(UserId,
                new ChangePasswordInfo { CurrentPassword = "errada1", NewPassword = "NovaSenha1" }));
            Assert.Equal(UserService.WRONG_CURRENT_PASSWORD, ex.Message);
            Assert.Equal("stored-hash", _model.Object.PasswordHash);
            _passwordHash.Verify(p => p.Hash(It.IsAny<string>()), Times.Never);
            _model.Verify(m => m.Update(It.IsAny<IUserDomainFactory>()), Times.Never);
        }

        [Fact]
        public async Task ChangePasswordAsync_WithCorrectCurrentPassword_ShouldStoreNewHash()
        {
            // Arrange
            SetupExistingUser();
            _passwordHash.Setup(p => p.Verify("stored-hash", "Senha123")).Returns((true, false));
            _passwordHash.Setup(p => p.Hash("NovaSenha1")).Returns("new-hash");

            // Act
            await _service.ChangePasswordAsync(UserId, new ChangePasswordInfo { CurrentPassword = "Senha123", NewPassword = "NovaSenha1" });

            // Assert
            Assert.Equal("new-hash", _model.Object.PasswordHash);
            _model.Verify(m => m.Update(It.IsAny<IUserDomainFactory>()), Times.Once);
        }

        #endregion

        #region UpdateBillingDataAsync

        [Theory]
        [InlineData("", null)]
        [InlineData(null, "")]
        [InlineData("   ", "---")]
        public async Task UpdateBillingDataAsync_WithEmptyValues_ShouldKeepCurrentDataAndNotPersist(string? phone, string? idDocument)
        {
            // Arrange
            SetupExistingUser();

            // Act
            var result = await _service.UpdateBillingDataAsync(UserId, phone!, idDocument!);

            // Assert
            Assert.Equal("11988887777", result.Phone);
            Assert.Equal("52998224725", result.IdDocument);
            _model.Verify(m => m.Update(It.IsAny<IUserDomainFactory>()), Times.Never);
        }

        [Fact]
        public async Task UpdateBillingDataAsync_WithNewPhoneOnly_ShouldUpdatePhoneAndKeepDocument()
        {
            // Arrange
            SetupExistingUser();

            // Act
            var result = await _service.UpdateBillingDataAsync(UserId, "(21) 97777-6666", "");

            // Assert
            Assert.Equal("21977776666", result.Phone);
            Assert.Equal("52998224725", result.IdDocument);
            _model.Verify(m => m.Update(It.IsAny<IUserDomainFactory>()), Times.Once);
        }

        [Fact]
        public async Task UpdateBillingDataAsync_WithSameValues_ShouldNotPersist()
        {
            // Arrange
            SetupExistingUser();

            // Act
            await _service.UpdateBillingDataAsync(UserId, "(11) 98888-7777", "529.982.247-25");

            // Assert
            _model.Verify(m => m.Update(It.IsAny<IUserDomainFactory>()), Times.Never);
        }

        #endregion

        #region Lookups

        [Fact]
        public async Task GetByIdAsync_WhenUserDoesNotExist_ShouldReturnNull()
        {
            _model.Setup(m => m.GetById(It.IsAny<long>(), It.IsAny<IUserDomainFactory>())).Returns((IUserModel)null!);

            Assert.Null(await _service.GetByIdAsync(404));
        }

        [Fact]
        public async Task GetByEmailAsync_ShouldNormalizeEmailBeforeLookup()
        {
            SetupExistingUser();
            _model.Setup(m => m.GetByEmail("joao@ex.com", It.IsAny<IUserDomainFactory>())).Returns(_model.Object);

            var result = await _service.GetByEmailAsync("  JOAO@Ex.com ");

            Assert.NotNull(result);
            Assert.Equal(UserId, result.UserId);
        }

        #endregion
    }
}
