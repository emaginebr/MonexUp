using MonexUp.Application.Validators;
using MonexUp.DTO.Payment;

namespace MonexUp.UnitTests.Application
{
    public class ChargeMinimumAmountTest
    {
        [Theory]
        [InlineData(4.99, false)]
        [InlineData(0, false)]
        [InlineData(-10, false)]
        [InlineData(5.00, true)]
        [InlineData(5.01, true)]
        [InlineData(1000, true)]
        public void Validate_ShouldEnforceMinimumOfFiveReais_WhenAmountIsChecked(double amount, bool expected)
        {
            var charge = new ChargeInsertInfo
            {
                NetworkId = 1, CustomerName = "Ana Souza", CustomerEmail = "ana@example.com", CustomerDocument = "52998224725",
                Description = "Mensalidade", Amount = (decimal)amount, Frequency = ChargeFrequencyEnum.OneTime
            };

            Assert.Equal(expected, new ChargeInsertInfoValidator().Validate(charge).IsValid);
        }
    }
}
