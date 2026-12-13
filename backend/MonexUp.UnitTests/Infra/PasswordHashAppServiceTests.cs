using DB.Infra.AppServices;

namespace MonexUp.UnitTests.Infra
{
    public class PasswordHashAppServiceTests
    {
        private readonly PasswordHashAppService _service = new PasswordHashAppService();

        [Fact]
        public void Hash_ShouldNotReturnPlainPassword()
        {
            var hash = _service.Hash("Senha123");

            Assert.False(string.IsNullOrEmpty(hash));
            Assert.NotEqual("Senha123", hash);
            Assert.DoesNotContain("Senha123", hash);
        }

        [Fact]
        public void Verify_WithCorrectPassword_ShouldBeValid()
        {
            var hash = _service.Hash("Senha123");

            var (valid, needsRehash) = _service.Verify(hash, "Senha123");

            Assert.True(valid);
            Assert.False(needsRehash);
        }

        [Theory]
        [InlineData("senha123")]
        [InlineData("Senha1234")]
        [InlineData("")]
        public void Verify_WithWrongPassword_ShouldBeInvalid(string attempt)
        {
            var hash = _service.Hash("Senha123");

            var (valid, _) = _service.Verify(hash, attempt);

            Assert.False(valid);
        }

        [Fact]
        public void Hash_SamePasswordTwice_ShouldProduceDifferentHashes()
        {
            var first = _service.Hash("Senha123");
            var second = _service.Hash("Senha123");

            Assert.NotEqual(first, second);
            Assert.True(_service.Verify(first, "Senha123").Valid);
            Assert.True(_service.Verify(second, "Senha123").Valid);
        }
    }
}
