using Microsoft.Extensions.Logging;
using Moq;
using MonexUp.Domain.Exceptions;
using MonexUp.Domain.Impl.Services;
using MonexUp.Domain.Interfaces.Factory;
using MonexUp.Domain.Interfaces.Models;
using MonexUp.Domain.Interfaces.Services;
using MonexUp.DTO.Storage;
using MonexUp.DTO.User;
using MonexUp.Infra.Interfaces.AppServices;

namespace MonexUp.UnitTests.Services
{
    public class NetworkImageServiceTests
    {
        private const long NetworkId = 1;
        private const long UserId = 10;

        private readonly Mock<INetworkDomainFactory> _networkFactory = new();
        private readonly Mock<IUserNetworkDomainFactory> _userNetworkFactory = new();
        private readonly Mock<IUserService> _userService = new();
        private readonly Mock<IS3AppService> _s3 = new();
        private readonly Mock<INetworkModel> _network = new();
        private readonly NetworkImageService _service;

        public NetworkImageServiceTests()
        {
            _network.SetupAllProperties();
            var builder = new Mock<INetworkModel>();
            builder.Setup(m => m.GetById(NetworkId, It.IsAny<INetworkDomainFactory>())).Returns(_network.Object);
            _networkFactory.Setup(f => f.BuildNetworkModel()).Returns(builder.Object);
            _service = new NetworkImageService(_networkFactory.Object, _userNetworkFactory.Object,
                _userService.Object, _s3.Object, new Mock<ILogger<NetworkImageService>>().Object);
        }

        private void SetRole(UserRoleEnum? role)
        {
            var un = new Mock<IUserNetworkModel>();
            if (role.HasValue)
            {
                var access = new Mock<IUserNetworkModel>();
                access.SetupGet(m => m.Role).Returns(role.Value);
                un.Setup(m => m.Get(NetworkId, UserId, It.IsAny<IUserNetworkDomainFactory>())).Returns(access.Object);
            }
            _userNetworkFactory.Setup(f => f.BuildUserNetworkModel()).Returns(un.Object);
        }

        private Task<string> Upload(string type = "image/png", string name = "a.png", long length = 10)
            => _service.UploadAsync(NetworkId, UserId, new MemoryStream(new byte[10]), name, type, length);

        [Fact]
        public async Task Upload_Manager_StoresKeyAndReturnsUrl()
        {
            SetRole(UserRoleEnum.NetworkManager);
            _network.Object.Image = "networks/old.png";
            _s3.Setup(s => s.UploadAsync(It.IsAny<Stream>(), "a.png", "image/png", "networks", It.IsAny<CancellationToken>()))
                .ReturnsAsync(new S3UploadResult { Key = "networks/new.png" });
            _s3.Setup(s => s.GetUrlAsync("networks/new.png", It.IsAny<CancellationToken>())).ReturnsAsync("http://u/new.png");

            var url = await Upload();

            Assert.Equal("http://u/new.png", url);
            Assert.Equal("networks/new.png", _network.Object.Image);
            _network.Verify(n => n.Update(_networkFactory.Object), Times.Once);
            _s3.Verify(s => s.DeleteAsync("networks/old.png", It.IsAny<CancellationToken>()), Times.Once);
        }

        [Theory]
        [InlineData("application/pdf", "a.pdf", 10)]
        [InlineData("image/png", "a.png", 6 * 1024 * 1024)]
        [InlineData("image/png", "a.png", 0)]
        public async Task Upload_InvalidFile_Returns400(string type, string name, long length)
        {
            SetRole(UserRoleEnum.NetworkManager);
            var ex = await Assert.ThrowsAsync<ValidationException>(() => Upload(type, name, length));
            Assert.Equal(400, ex.StatusCode);
            _s3.VerifyNoOtherCalls();
        }

        [Fact]
        public async Task Upload_NonManagerNonAdmin_Returns403()
        {
            SetRole(UserRoleEnum.User);
            _userService.Setup(u => u.GetByIdAsync(UserId)).ReturnsAsync(new MonexUp.DTO.User.UserInfo { UserId = UserId, IsAdmin = false });
            var ex = await Assert.ThrowsAsync<MonexUpException>(() => Upload());
            Assert.Equal(403, ex.StatusCode);
            _s3.VerifyNoOtherCalls();
        }

        [Fact]
        public async Task Upload_StorageDown_Returns503AndKeepsImage()
        {
            SetRole(UserRoleEnum.NetworkManager);
            _network.Object.Image = "networks/old.png";
            _s3.Setup(s => s.UploadAsync(It.IsAny<Stream>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .ThrowsAsync(new S3StorageException("down"));
            var ex = await Assert.ThrowsAsync<MonexUpException>(() => Upload());
            Assert.Equal(503, ex.StatusCode);
            Assert.Equal("networks/old.png", _network.Object.Image);
        }
    }
}
