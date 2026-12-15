using MonexUp.Application.Validators;
using MonexUp.DTO.Payment;

namespace MonexUp.UnitTests.Application
{
    /// <summary>
    /// O validador só exige produto e valor bem formado; o mínimo de R$ 5,00 por parcela (preço + entrega)
    /// é aplicado no ChargeService (ver ChargeServiceProductTests).
    /// </summary>
    public class ChargeMinimumAmountTest
    {
        private static ChargeInsertInfo Charge(decimal amount, long productId = 1) => new()
        {
            NetworkId = 1, CustomerName = "Ana Souza", CustomerEmail = "ana@example.com", CustomerDocument = "52998224725",
            ProductId = productId, Description = "Mensalidade", Amount = amount, Frequency = ChargeFrequencyEnum.OneTime
        };

        [Theory]
        [InlineData(0, true)]
        [InlineData(5.00, true)]
        [InlineData(5.01, true)]
        [InlineData(1000, true)]
        [InlineData(-10, false)]
        [InlineData(5.005, false)]
        public void Validate_ShouldAcceptWellFormedAmount_WhenProductIsInformed(double amount, bool expected)
        {
            Assert.Equal(expected, new ChargeInsertInfoValidator().Validate(Charge((decimal)amount)).IsValid);
        }

        [Fact]
        public void Validate_ShouldFail_WhenProductIsMissing()
        {
            Assert.False(new ChargeInsertInfoValidator().Validate(Charge(50m, productId: 0)).IsValid);
        }
    }
}
