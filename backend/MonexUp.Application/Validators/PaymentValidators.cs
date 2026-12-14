using FluentValidation;
using MonexUp.Domain.Impl.Services;
using MonexUp.DTO.Payment;
using System;
using System.Linq;

namespace MonexUp.Application.Validators
{
    /// <summary>Regras de cartão e cobrança. Mensagens fixas: nunca ecoam o valor recebido.</summary>
    public static class PaymentRules
    {
        public const decimal MINIMUM_CHARGE = 5.00m;

        /// <summary>Algoritmo de Luhn sobre os dígitos do número (13 a 19 dígitos).</summary>
        public static bool ValidCardNumber(string number)
        {
            var digits = UserService.OnlyDigits(number);
            if (digits.Length < 13 || digits.Length > 19)
                return false;
            var sum = 0;
            var alternate = false;
            for (var i = digits.Length - 1; i >= 0; i--)
            {
                var n = digits[i] - '0';
                if (alternate)
                {
                    n *= 2;
                    if (n > 9) n -= 9;
                }
                sum += n;
                alternate = !alternate;
            }
            return sum % 10 == 0;
        }

        /// <summary>Mês 1-12 e ano de 4 dígitos, não vencido (vale até o último dia do mês).</summary>
        public static bool ValidExpiry(string month, string year, DateTime? now = null)
        {
            if (!int.TryParse(month, out var m) || m < 1 || m > 12)
                return false;
            if (string.IsNullOrWhiteSpace(year) || year.Trim().Length != 4 || !int.TryParse(year, out var y))
                return false;
            var reference = now ?? DateTime.UtcNow;
            var lastDay = new DateTime(y, m, 1).AddMonths(1).AddDays(-1);
            return lastDay.Date >= reference.Date;
        }

        /// <summary>CVV com 3 ou 4 dígitos.</summary>
        public static bool ValidCvv(string cvv) =>
            !string.IsNullOrEmpty(cvv) && (cvv.Length == 3 || cvv.Length == 4) && cvv.All(char.IsDigit);

        public static bool ValidDocument(string document) =>
            Core.Domain.DocumentoUtils.ValidarCpfOuCnpj(UserService.OnlyDigits(document));
    }

    public class ChargeInsertInfoValidator : AbstractValidator<ChargeInsertInfo>
    {
        public ChargeInsertInfoValidator()
        {
            RuleFor(x => x.NetworkId).GreaterThan(0).WithMessage("Rede inválida.");
            RuleFor(x => x.CustomerName)
                .Must(x => !string.IsNullOrWhiteSpace(x) && x.Trim().Length >= 2 && x.Trim().Length <= 120)
                .WithMessage("Informe o nome do cliente (2 a 120 caracteres).");
            RuleFor(x => x.CustomerEmail)
                .Must(x => !string.IsNullOrWhiteSpace(x) && x.Length <= 180 && Core.Domain.EmailValidator.IsValidEmail(x))
                .WithMessage("Email do cliente inválido.");
            RuleFor(x => x.CustomerDocument).Must(PaymentRules.ValidDocument).WithMessage("CPF/CNPJ inválido.");
            RuleFor(x => x.CustomerPhone)
                .Must(x =>
                {
                    if (string.IsNullOrWhiteSpace(x)) return true;
                    var digits = UserService.OnlyDigits(x);
                    return digits.Length >= 10 && digits.Length <= 13;
                })
                .WithMessage("Telefone inválido (DDD + número).");
            RuleFor(x => x.Description)
                .Must(x => !string.IsNullOrWhiteSpace(x) && x.Trim().Length <= 250)
                .WithMessage("Informe a descrição (até 250 caracteres).");
            RuleFor(x => x.Amount)
                .Must(x => x >= PaymentRules.MINIMUM_CHARGE && decimal.Round(x, 2) == x)
                .WithMessage("O valor mínimo da cobrança é R$ 5,00.");
            RuleFor(x => x.Frequency)
                .IsInEnum().WithMessage("Periodicidade inválida.");
        }
    }

    public class CheckoutCardInfoValidator : AbstractValidator<CheckoutCardInfo>
    {
        public CheckoutCardInfoValidator()
        {
            RuleFor(x => x.HolderName)
                .Must(x => !string.IsNullOrWhiteSpace(x) && x.Trim().Length >= 2 && x.Trim().Length <= 80)
                .WithMessage("Informe o nome impresso no cartão.");
            RuleFor(x => x.Number).Must(PaymentRules.ValidCardNumber).WithMessage("Número do cartão inválido.");
            RuleFor(x => x).Must(x => PaymentRules.ValidExpiry(x.ExpiryMonth, x.ExpiryYear)).WithMessage("Validade do cartão inválida.");
            RuleFor(x => x.Ccv).Must(PaymentRules.ValidCvv).WithMessage("Código de segurança inválido.");
        }
    }

    public class CheckoutHolderInfoValidator : AbstractValidator<CheckoutHolderInfo>
    {
        public CheckoutHolderInfoValidator()
        {
            RuleFor(x => x.Name)
                .Must(x => !string.IsNullOrWhiteSpace(x) && x.Trim().Length >= 2 && x.Trim().Length <= 120)
                .WithMessage("Informe o nome do titular.");
            RuleFor(x => x.Email)
                .Must(x => !string.IsNullOrWhiteSpace(x) && Core.Domain.EmailValidator.IsValidEmail(x))
                .WithMessage("Email do titular inválido.");
            RuleFor(x => x.Document).Must(PaymentRules.ValidDocument).WithMessage("CPF/CNPJ do titular inválido.");
            RuleFor(x => x.PostalCode)
                .Must(x => UserService.OnlyDigits(x).Length == 8)
                .WithMessage("CEP inválido.");
            RuleFor(x => x.AddressNumber)
                .Must(x => !string.IsNullOrWhiteSpace(x) && x.Trim().Length <= 10)
                .WithMessage("Informe o número do endereço.");
        }
    }

    public class PaymentCheckoutRequestValidator : AbstractValidator<PaymentCheckoutRequest>
    {
        public PaymentCheckoutRequestValidator()
        {
            RuleFor(x => x.Method)
                .Must(x => PaymentWire.TryParseMethod(x, out _))
                .WithMessage("Forma de pagamento inválida.");
            When(x => PaymentWire.TryParseMethod(x.Method, out var m) && m == PaymentMethodEnum.CreditCard, () =>
            {
                RuleFor(x => x.CreditCard).NotNull().WithMessage("Informe os dados do cartão.")
                    .SetValidator(new CheckoutCardInfoValidator());
                RuleFor(x => x.Holder).NotNull().WithMessage("Informe os dados do titular.")
                    .SetValidator(new CheckoutHolderInfoValidator());
            });
        }
    }

    public class ChangeCardRequestValidator : AbstractValidator<ChangeCardRequest>
    {
        public ChangeCardRequestValidator()
        {
            RuleFor(x => x.CreditCard).NotNull().WithMessage("Informe os dados do cartão.")
                .SetValidator(new CheckoutCardInfoValidator());
            RuleFor(x => x.Holder).NotNull().WithMessage("Informe os dados do titular.")
                .SetValidator(new CheckoutHolderInfoValidator());
        }
    }
}
