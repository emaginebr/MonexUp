using MonexUp.Application.Validators;
using MonexUp.DTO.Payment;

namespace MonexUp.UnitTests.Application
{
    public class PaymentValidatorsTests
    {
        private static ChargeInsertInfo ValidCharge() => new()
        {
            NetworkId = 1,
            CustomerName = "Ana Souza",
            CustomerEmail = "ana@example.com",
            CustomerDocument = "52998224725",
            ProductId = 3,
            Description = "Mensalidade",
            Amount = 50m,
            Frequency = ChargeFrequencyEnum.Monthly
        };

        [Fact]
        public void Charge_Valid_Passes() => Assert.True(new ChargeInsertInfoValidator().Validate(ValidCharge()).IsValid);

        [Fact]
        public void Charge_MissingProduct_Fails()
        {
            var c = ValidCharge();
            c.ProductId = 0;
            Assert.False(new ChargeInsertInfoValidator().Validate(c).IsValid);
        }

        [Theory]
        [InlineData(-1)]
        [InlineData(10.123)]
        public void Charge_InvalidAmount_Fails(double amount)
        {
            var c = ValidCharge();
            c.Amount = (decimal)amount;
            Assert.False(new ChargeInsertInfoValidator().Validate(c).IsValid);
        }

        [Fact]
        public void Charge_BelowMinimum_PassesValidator_BecauseServiceChecksMinimum()
        {
            // O mínimo de R$ 5,00 (preço + entrega) é conferido no ChargeService, que conhece o produto.
            var c = ValidCharge();
            c.Amount = 4.99m;
            Assert.True(new ChargeInsertInfoValidator().Validate(c).IsValid);
        }

        [Fact]
        public void Charge_InvalidDocumentCheckDigit_Fails()
        {
            var c = ValidCharge();
            c.CustomerDocument = "52998224726";
            Assert.False(new ChargeInsertInfoValidator().Validate(c).IsValid);
        }

        [Theory]
        [InlineData("4111111111111111", true)]
        [InlineData("4111 1111 1111 1111", true)]
        [InlineData("4111111111111112", false)]
        [InlineData("123", false)]
        public void CardNumber_Luhn(string number, bool expected) => Assert.Equal(expected, PaymentRules.ValidCardNumber(number));

        [Fact]
        public void Expiry_PastMonth_Fails_CurrentMonth_Passes()
        {
            var now = new DateTime(2026, 12, 14);
            Assert.False(PaymentRules.ValidExpiry("11", "2026", now));
            Assert.True(PaymentRules.ValidExpiry("12", "2026", now));
            Assert.False(PaymentRules.ValidExpiry("13", "2030", now));
            Assert.False(PaymentRules.ValidExpiry("12", "26", now));
        }

        [Theory]
        [InlineData("123", true)]
        [InlineData("1234", true)]
        [InlineData("12", false)]
        [InlineData("12a", false)]
        public void Cvv_Rules(string cvv, bool expected) => Assert.Equal(expected, PaymentRules.ValidCvv(cvv));

        [Fact]
        public void Checkout_CardWithoutCardData_Fails()
        {
            var r = new PaymentCheckoutRequest { Method = "credit_card" };
            Assert.False(new PaymentCheckoutRequestValidator().Validate(r).IsValid);
        }

        [Fact]
        public void Checkout_Pix_NeedsNoCard() =>
            Assert.True(new PaymentCheckoutRequestValidator().Validate(new PaymentCheckoutRequest { Method = "pix" }).IsValid);

        [Fact]
        public void Checkout_ErrorMessagesNeverEchoCardNumber()
        {
            var r = new PaymentCheckoutRequest
            {
                Method = "credit_card",
                CreditCard = new CheckoutCardInfo { HolderName = "A", Number = "4111111111111112", ExpiryMonth = "01", ExpiryYear = "2020", Ccv = "1" },
                Holder = new CheckoutHolderInfo()
            };
            var result = new PaymentCheckoutRequestValidator().Validate(r);
            Assert.False(result.IsValid);
            Assert.DoesNotContain(result.Errors, e => e.ErrorMessage.Contains("4111"));
        }
    }
}
