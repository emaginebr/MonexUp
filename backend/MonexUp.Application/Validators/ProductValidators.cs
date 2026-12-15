using FluentValidation;
using MonexUp.DTO.Product;
using System;

namespace MonexUp.Application.Validators
{
    public static class ProductRules
    {
        public const decimal MINIMUM_PRICE = 5.00m;
        public static readonly int[] SUBSCRIPTION_FREQUENCIES = { 1, 2, 3, 6, 12 };

        public static bool TwoDecimals(decimal value) => decimal.Round(value, 2) == value;
    }

    /// <summary>Regras FR-002 a FR-007 compartilhadas por insert e update.</summary>
    public abstract class ProductInfoValidatorBase<T> : AbstractValidator<T> where T : ProductInsertInfo
    {
        protected ProductInfoValidatorBase()
        {
            RuleFor(x => x.NetworkId).GreaterThan(0).WithMessage("Rede inválida.");
            RuleFor(x => x.Code)
                .Must(x => !string.IsNullOrWhiteSpace(x) && x.Trim().Length <= 30)
                .WithMessage("Informe o código do produto (até 30 caracteres).");
            RuleFor(x => x.Name)
                .Must(x => !string.IsNullOrWhiteSpace(x) && x.Trim().Length <= 120)
                .WithMessage("Informe o nome do produto (até 120 caracteres).");
            RuleFor(x => x.Description)
                .Must(x => x == null || x.Length <= 4000)
                .WithMessage("A descrição deve ter até 4.000 caracteres.");
            RuleFor(x => x.PriceType).IsInEnum().WithMessage("Tipo de preço inválido.");
            RuleFor(x => x.Price)
                .Must(x => x.HasValue && x.Value >= ProductRules.MINIMUM_PRICE && ProductRules.TwoDecimals(x.Value))
                .When(x => x.PriceType == ProductPriceTypeEnum.Fixed)
                .WithMessage("O valor do produto deve ser de no mínimo R$ 5,00.");
            RuleFor(x => x.DeliveryPrice)
                .Must(x => x >= 0 && ProductRules.TwoDecimals(x))
                .WithMessage("O valor da entrega deve ser maior ou igual a zero.");
            RuleFor(x => x.CommissionType)
                .Must(x => !x.HasValue || Enum.IsDefined(typeof(ProductCommissionTypeEnum), x.Value))
                .WithMessage("Tipo de comissão inválido.");
            RuleFor(x => x.CommissionValue)
                .Must(x => x.HasValue && x.Value >= 0 && x.Value <= 100 && ProductRules.TwoDecimals(x.Value))
                .When(x => x.CommissionType == ProductCommissionTypeEnum.Percent)
                .WithMessage("A comissão em porcentagem deve ficar entre 0 e 100.");
            RuleFor(x => x.CommissionValue)
                .Must(x => x.HasValue && x.Value > 0 && ProductRules.TwoDecimals(x.Value))
                .When(x => x.CommissionType == ProductCommissionTypeEnum.Fixed)
                .WithMessage("A comissão em valor fixo deve ser maior que zero.");
            RuleFor(x => x)
                .Must(x => !(x.PriceType == ProductPriceTypeEnum.Fixed && x.Price.HasValue && x.CommissionValue.HasValue)
                           || x.CommissionValue.Value <= x.Price.Value)
                .When(x => x.CommissionType == ProductCommissionTypeEnum.Fixed)
                .WithMessage("A comissão em valor fixo não pode ser maior que o valor do produto.");
            RuleFor(x => x.ProductType).IsInEnum().WithMessage("Tipo de produto inválido.");
            RuleFor(x => x.Frequency)
                .Must(x => x == 0)
                .When(x => x.ProductType == ProductTypeEnum.Purchase)
                .WithMessage("Produto do tipo Compra usa a frequência única.");
            RuleFor(x => x.Frequency)
                .Must(x => Array.IndexOf(ProductRules.SUBSCRIPTION_FREQUENCIES, x) >= 0)
                .When(x => x.ProductType == ProductTypeEnum.Subscription)
                .WithMessage("Assinatura deve ser mensal, bimestral, trimestral, semestral ou anual.");
            RuleFor(x => x.Status).IsInEnum().WithMessage("Situação inválida.");
        }
    }

    public class ProductInsertInfoValidator : ProductInfoValidatorBase<ProductInsertInfo>
    {
    }

    public class ProductUpdateInfoValidator : ProductInfoValidatorBase<ProductUpdateInfo>
    {
        public ProductUpdateInfoValidator()
        {
            RuleFor(x => x.ProductId).GreaterThan(0).WithMessage("Produto inválido.");
        }
    }

    public class ProductCategoryInsertInfoValidator : AbstractValidator<ProductCategoryInsertInfo>
    {
        public ProductCategoryInsertInfoValidator()
        {
            RuleFor(x => x.NetworkId).GreaterThan(0).WithMessage("Rede inválida.");
            RuleFor(x => x.Name)
                .Must(x => !string.IsNullOrWhiteSpace(x) && x.Trim().Length <= 80)
                .WithMessage("Informe o nome da categoria (até 80 caracteres).");
        }
    }

    public class ProductCategoryUpdateInfoValidator : AbstractValidator<ProductCategoryUpdateInfo>
    {
        public ProductCategoryUpdateInfoValidator()
        {
            RuleFor(x => x.CategoryId).GreaterThan(0).WithMessage("Categoria inválida.");
            RuleFor(x => x.Name)
                .Must(x => !string.IsNullOrWhiteSpace(x) && x.Trim().Length <= 80)
                .WithMessage("Informe o nome da categoria (até 80 caracteres).");
        }
    }
}
