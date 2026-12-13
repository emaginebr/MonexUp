using Moq;
using MonexUp.Domain.Exceptions;
using MonexUp.Domain.Impl.Services;
using MonexUp.Domain.Interfaces.Factory;
using MonexUp.Domain.Interfaces.Models;
using MonexUp.Infra.Interfaces.AppServices;

namespace MonexUp.UnitTests.Services
{
    /// <summary>
    /// Spec 013 / FR-015: enquanto Lofn e ProxyPay só aceitarem token do NAuth, as operações
    /// que repassam o token do usuário devem falhar com 503 sem chamar o serviço externo.
    /// </summary>
    public class ExternalAuthUnavailableTests
    {
        private const long NetworkId = 5;
        private const string Token = "monexup-jwt";

        private readonly Mock<INetworkDomainFactory> _networkFactory = new();
        private readonly Mock<INetworkModel> _network = new();
        private readonly Mock<IProxyPayClient> _proxyPayClient = new();
        private readonly Mock<ILofnStoreClient> _lofnStoreClient = new();

        public ExternalAuthUnavailableTests()
        {
            _network.SetupAllProperties();
            _network.Object.NetworkId = NetworkId;
            _network.Object.Name = "Rede";
            _network.Object.Email = "rede@ex.com";
            _network.Setup(m => m.GetById(NetworkId, It.IsAny<INetworkDomainFactory>())).Returns(_network.Object);
            _networkFactory.Setup(f => f.BuildNetworkModel()).Returns(_network.Object);
        }

        private ProxyPayService CreateProxyPayService() =>
            new ProxyPayService(new Mock<IProxyPayAppService>().Object, _proxyPayClient.Object, _networkFactory.Object);

        [Fact]
        public void UserTokenIntegration_ShouldBeDisabled()
        {
            Assert.False(ProxyPayService.UserTokenIntegrationEnabled);
        }

        [Fact]
        public async Task ProxyPay_EnsureStoreAsync_WithoutStore_ShouldThrowExternalAuthUnavailable()
        {
            var ex = await Assert.ThrowsAsync<ExternalAuthUnavailableException>(
                () => CreateProxyPayService().EnsureStoreAsync(_network.Object, Token));

            Assert.Equal(503, ex.StatusCode);
            Assert.Equal(ExternalAuthUnavailableException.MESSAGE, ex.Message);
            _proxyPayClient.Verify(c => c.InsertStoreAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task ProxyPay_EnsureStoreAsync_WithStoreAlreadyProvisioned_ShouldReturnNetworkWithoutCallingProxyPay()
        {
            _network.Object.ProxyPayStoreId = 7;
            _network.Object.ProxyPayClientId = "client-7";

            var result = await CreateProxyPayService().EnsureStoreAsync(_network.Object, Token);

            Assert.Same(_network.Object, result);
            _proxyPayClient.VerifyNoOtherCalls();
        }

        [Fact]
        public async Task ProxyPay_SetAbacatePayApiKey_ShouldThrowExternalAuthUnavailable()
        {
            _network.Object.ProxyPayStoreId = 7;

            await Assert.ThrowsAsync<ExternalAuthUnavailableException>(
                () => CreateProxyPayService().SetAbacatePayApiKey(NetworkId, "abc_key", Token));

            _proxyPayClient.Verify(c => c.SetAbacatePayApiKeyAsync(It.IsAny<long>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task ProxyPay_GetHasAbacatePayApiKey_ShouldThrowExternalAuthUnavailable()
        {
            await Assert.ThrowsAsync<ExternalAuthUnavailableException>(
                () => CreateProxyPayService().GetHasAbacatePayApiKey(Token));

            _proxyPayClient.Verify(c => c.GetHasAbacatePayApiKeyAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task Lofn_EnsureStoreAsync_WithoutStore_ShouldThrowExternalAuthUnavailable()
        {
            var service = new LofnStoreProvisioningService(_networkFactory.Object, _lofnStoreClient.Object);

            var ex = await Assert.ThrowsAsync<ExternalAuthUnavailableException>(() => service.EnsureStoreAsync(NetworkId, Token));

            Assert.Equal(503, ex.StatusCode);
            _lofnStoreClient.Verify(c => c.InsertAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
            _network.Verify(m => m.TrySetLofnStoreId(It.IsAny<long>(), It.IsAny<long>()), Times.Never);
        }

        [Fact]
        public async Task Lofn_EnsureStoreAsync_WithStoreAlreadyLinked_ShouldReturnExistingId()
        {
            _network.Object.LofnStoreId = 33;
            var service = new LofnStoreProvisioningService(_networkFactory.Object, _lofnStoreClient.Object);

            var storeId = await service.EnsureStoreAsync(NetworkId, Token);

            Assert.Equal(33, storeId);
            _lofnStoreClient.VerifyNoOtherCalls();
        }
    }
}
