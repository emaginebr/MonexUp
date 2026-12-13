using Core.Domain;
using FluentValidation;
using MonexUp.Domain.Impl.Services;
using MonexUp.DTO.Auth;
using MonexUp.DTO.User;
using System.Linq;

namespace MonexUp.Application.Validators
{
    internal static class AuthRules
    {
        public const string PASSWORD_POLICY = "A senha deve ter ao menos 8 caracteres, com letras e números.";

        public static bool ValidPassword(string password) =>
            !string.IsNullOrEmpty(password)
            && password.Length >= 8
            && password.Any(char.IsLetter)
            && password.Any(char.IsDigit);

        public static bool ValidPhone(string phone)
        {
            var digits = UserService.OnlyDigits(phone);
            return digits.Length >= 10 && digits.Length <= 13;
        }

        public static bool ValidDocument(string document) =>
            DocumentoUtils.ValidarCpfOuCnpj(UserService.OnlyDigits(document));

        public static void Name<T>(AbstractValidator<T> v, System.Linq.Expressions.Expression<System.Func<T, string>> field) =>
            v.RuleFor(field)
                .Must(x => !string.IsNullOrWhiteSpace(x) && x.Trim().Length >= 2 && x.Trim().Length <= 120)
                .WithMessage("Informe o nome (2 a 120 caracteres).");

        public static void Phone<T>(AbstractValidator<T> v, System.Linq.Expressions.Expression<System.Func<T, string>> field) =>
            v.RuleFor(field).Must(ValidPhone).WithMessage("Telefone inválido (DDD + número).");

        public static void Document<T>(AbstractValidator<T> v, System.Linq.Expressions.Expression<System.Func<T, string>> field) =>
            v.RuleFor(field).Must(ValidDocument).WithMessage("CPF/CNPJ inválido.");
    }

    public class RegisterInfoValidator : AbstractValidator<RegisterInfo>
    {
        public RegisterInfoValidator()
        {
            AuthRules.Name(this, x => x.Name);
            RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(180).WithMessage("Email inválido.");
            AuthRules.Phone(this, x => x.Phone);
            AuthRules.Document(this, x => x.IdDocument);
            RuleFor(x => x.Password).Must(AuthRules.ValidPassword).WithMessage(AuthRules.PASSWORD_POLICY);
        }
    }

    public class LoginInfoValidator : AbstractValidator<LoginInfo>
    {
        public LoginInfoValidator()
        {
            RuleFor(x => x.Email).NotEmpty().WithMessage("Informe o email.");
            RuleFor(x => x.Password).NotEmpty().WithMessage("Informe a senha.");
        }
    }

    public class UserUpdateInfoValidator : AbstractValidator<UserUpdateInfo>
    {
        public UserUpdateInfoValidator()
        {
            AuthRules.Name(this, x => x.Name);
            RuleFor(x => x.Slug)
                .Must(s => !string.IsNullOrWhiteSpace(s)
                    && s.Trim().Length >= 3 && s.Trim().Length <= 60
                    && UserService.SLUG_PATTERN.IsMatch(s.Trim()))
                .WithMessage("Apelido inválido: use 3 a 60 letras minúsculas, números e hífen.");
            AuthRules.Phone(this, x => x.Phone);
            AuthRules.Document(this, x => x.IdDocument);
        }
    }

    public class ChangePasswordInfoValidator : AbstractValidator<ChangePasswordInfo>
    {
        public ChangePasswordInfoValidator()
        {
            RuleFor(x => x.CurrentPassword).NotEmpty().WithMessage("Informe a senha atual.");
            RuleFor(x => x.NewPassword).Must(AuthRules.ValidPassword).WithMessage(AuthRules.PASSWORD_POLICY);
        }
    }
}
