using MonexUp.Application.Validators;
using MonexUp.DTO.Auth;
using MonexUp.DTO.User;

namespace MonexUp.UnitTests.Application
{
    public class AuthValidatorsTests
    {
        private const string ValidCpf = "529.982.247-25";
        private const string ValidCnpj = "11.222.333/0001-81";
        private const string ValidPhone = "(11) 98888-7777";

        private static RegisterInfo CreateRegisterInfo() => new RegisterInfo
        {
            Name = "João Silva",
            Email = "joao@ex.com",
            Phone = ValidPhone,
            IdDocument = ValidCpf,
            Password = "Senha123"
        };

        private static UserUpdateInfo CreateUpdateInfo(string slug = "joao-silva") => new UserUpdateInfo
        {
            Name = "João Silva",
            Slug = slug,
            Phone = ValidPhone,
            IdDocument = ValidCpf
        };

        #region Password policy

        [Fact]
        public void RegisterInfoValidator_WithValidData_ShouldPass()
        {
            var result = new RegisterInfoValidator().Validate(CreateRegisterInfo());

            Assert.True(result.IsValid, string.Join("; ", result.Errors.Select(e => e.ErrorMessage)));
        }

        [Theory]
        [InlineData("")]
        [InlineData("Abc1234")]      // 7 caracteres
        [InlineData("abcdefgh")]     // só letras
        [InlineData("12345678")]     // só números
        public void RegisterInfoValidator_WithPasswordOutsidePolicy_ShouldFail(string password)
        {
            var info = CreateRegisterInfo();
            info.Password = password;

            var result = new RegisterInfoValidator().Validate(info);

            Assert.False(result.IsValid);
            Assert.Contains(result.Errors, e => e.PropertyName == nameof(RegisterInfo.Password));
        }

        [Theory]
        [InlineData("abcdefg1")]
        [InlineData("Senha123")]
        public void RegisterInfoValidator_WithPasswordInsidePolicy_ShouldPass(string password)
        {
            var info = CreateRegisterInfo();
            info.Password = password;

            var result = new RegisterInfoValidator().Validate(info);

            Assert.DoesNotContain(result.Errors, e => e.PropertyName == nameof(RegisterInfo.Password));
        }

        [Theory]
        [InlineData("1234567")]
        [InlineData("somenteletras")]
        public void ChangePasswordInfoValidator_WithNewPasswordOutsidePolicy_ShouldFail(string newPassword)
        {
            var result = new ChangePasswordInfoValidator().Validate(
                new ChangePasswordInfo { CurrentPassword = "Senha123", NewPassword = newPassword });

            Assert.Contains(result.Errors, e => e.PropertyName == nameof(ChangePasswordInfo.NewPassword));
        }

        #endregion

        #region CPF/CNPJ

        [Theory]
        [InlineData("529.982.247-20")]
        [InlineData("111.111.111-11")]
        [InlineData("11.222.333/0001-80")]
        [InlineData("123")]
        [InlineData("")]
        public void RegisterInfoValidator_WithInvalidDocument_ShouldFail(string document)
        {
            var info = CreateRegisterInfo();
            info.IdDocument = document;

            var result = new RegisterInfoValidator().Validate(info);

            Assert.Contains(result.Errors, e => e.PropertyName == nameof(RegisterInfo.IdDocument));
        }

        [Theory]
        [InlineData(ValidCpf)]
        [InlineData(ValidCnpj)]
        public void RegisterInfoValidator_WithValidCpfOrCnpj_ShouldPass(string document)
        {
            var info = CreateRegisterInfo();
            info.IdDocument = document;

            var result = new RegisterInfoValidator().Validate(info);

            Assert.DoesNotContain(result.Errors, e => e.PropertyName == nameof(RegisterInfo.IdDocument));
        }

        [Fact]
        public void UserUpdateInfoValidator_WithInvalidDocument_ShouldFail()
        {
            var info = CreateUpdateInfo();
            info.IdDocument = "529.982.247-20";

            var result = new UserUpdateInfoValidator().Validate(info);

            Assert.Contains(result.Errors, e => e.PropertyName == nameof(UserUpdateInfo.IdDocument));
        }

        #endregion

        #region Slug

        [Theory]
        [InlineData("joao silva")]   // espaço
        [InlineData("ab")]           // < 3
        [InlineData("")]
        [InlineData("joao_silva")]
        [InlineData("-joao")]
        [InlineData("joao--silva")]
        public void UserUpdateInfoValidator_WithInvalidSlug_ShouldFail(string slug)
        {
            var result = new UserUpdateInfoValidator().Validate(CreateUpdateInfo(slug));

            Assert.Contains(result.Errors, e => e.PropertyName == nameof(UserUpdateInfo.Slug));
        }

        [Theory]
        [InlineData("joao-silva")]
        [InlineData("abc")]
        [InlineData("joao2")]
        public void UserUpdateInfoValidator_WithValidSlug_ShouldPass(string slug)
        {
            var result = new UserUpdateInfoValidator().Validate(CreateUpdateInfo(slug));

            Assert.True(result.IsValid, string.Join("; ", result.Errors.Select(e => e.ErrorMessage)));
        }

        /// <summary>Spec FR-010a: apelido fora do padrão (inclusive com maiúsculas) é recusado.</summary>
        [Fact]
        public void UserUpdateInfoValidator_WithUppercaseSlug_IsRejected()
        {
            var result = new UserUpdateInfoValidator().Validate(CreateUpdateInfo("Joao-Silva"));

            Assert.Contains(result.Errors, e => e.PropertyName == nameof(UserUpdateInfo.Slug));
        }

        #endregion
    }
}
