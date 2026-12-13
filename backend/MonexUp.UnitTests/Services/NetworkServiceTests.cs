using Microsoft.Extensions.Logging;
using Moq;
using MonexUp.Domain.Impl.Services;
using MonexUp.Domain.Interfaces.Factory;
using MonexUp.Domain.Interfaces.Models;
using MonexUp.Domain.Interfaces.Services;
using MonexUp.DTO.Network;
using MonexUp.DTO.User;
using MonexUp.Infra.Interfaces.AppServices;

namespace MonexUp.UnitTests.Services
{
    public class NetworkServiceTests
    {
        private readonly Mock<IUserService> _userService;
        private readonly Mock<INetworkDomainFactory> _networkFactory;
        private readonly Mock<IUserNetworkDomainFactory> _userNetworkFactory;
        private readonly Mock<IUserProfileDomainFactory> _userProfileFactory;
        private readonly Mock<IProfileService> _profileService;
        private readonly Mock<IInviteEmailService> _inviteEmail = new();
        private readonly Mock<IS3AppService> _s3;
        private readonly Mock<IInviteTokenSigner> _inviteTokenSigner;
        private readonly NetworkService _service;

        public NetworkServiceTests()
        {
            _userService = new Mock<IUserService>();
            _networkFactory = new Mock<INetworkDomainFactory>();
            _userNetworkFactory = new Mock<IUserNetworkDomainFactory>();
            _userProfileFactory = new Mock<IUserProfileDomainFactory>();
            _profileService = new Mock<IProfileService>();
            _s3 = new Mock<IS3AppService>();
            _inviteTokenSigner = new Mock<IInviteTokenSigner>();

            _service = new NetworkService(
                _userService.Object,
                _networkFactory.Object,
                _userNetworkFactory.Object,
                _userProfileFactory.Object,
                _profileService.Object,
                _s3.Object,
                _inviteTokenSigner.Object,
                new Mock<INetworkInviteDomainFactory>().Object,
                _inviteEmail.Object,
                new Mock<ILogger<NetworkService>>().Object
            );
        }

        private NetworkInsertInfo CreateValidInsertInfo()
        {
            return new NetworkInsertInfo
            {
                Name = "Test Network",
                Email = "test@example.com",
                Commission = 10,
                Plan = NetworkPlanEnum.Free
            };
        }

        private Mock<INetworkModel> SetupNetworkModel(long networkId = 1)
        {
            var mockModel = new Mock<INetworkModel>();
            mockModel.SetupAllProperties();
            mockModel.Setup(m => m.GetByName(It.IsAny<string>(), It.IsAny<INetworkDomainFactory>())).Returns((INetworkModel)null!);
            mockModel.Setup(m => m.GetByEmail(It.IsAny<string>(), It.IsAny<INetworkDomainFactory>())).Returns((INetworkModel)null!);
            mockModel.Setup(m => m.ExistSlug(It.IsAny<long>(), It.IsAny<string>())).Returns(false);
            mockModel.Setup(m => m.Insert(It.IsAny<INetworkDomainFactory>())).Returns(mockModel.Object);
            mockModel.SetupGet(m => m.NetworkId).Returns(networkId);
            _networkFactory.Setup(f => f.BuildNetworkModel()).Returns(mockModel.Object);
            return mockModel;
        }

        private Mock<IUserNetworkModel> SetupUserNetworkModel()
        {
            var mockModel = new Mock<IUserNetworkModel>();
            mockModel.SetupAllProperties();
            mockModel.Setup(m => m.Insert(It.IsAny<IUserNetworkDomainFactory>())).Returns(mockModel.Object);
            _userNetworkFactory.Setup(f => f.BuildUserNetworkModel()).Returns(mockModel.Object);
            return mockModel;
        }

        private Mock<IUserProfileModel> SetupUserProfileModel()
        {
            var mockModel = new Mock<IUserProfileModel>();
            mockModel.SetupAllProperties();
            mockModel.Setup(m => m.Insert(It.IsAny<IUserProfileDomainFactory>())).Returns(mockModel.Object);
            mockModel.Setup(m => m.ListByNetwork(It.IsAny<long>(), It.IsAny<IUserProfileDomainFactory>()))
                .Returns(new List<IUserProfileModel>());
            _userProfileFactory.Setup(f => f.BuildUserProfileModel()).Returns(mockModel.Object);
            return mockModel;
        }

        [Fact]
        public void Insert_WithValidData_ShouldCreateNetworkAndDefaults()
        {
            // Arrange
            var insertInfo = CreateValidInsertInfo();
            long userId = 10;

            var mockNetworkModel = SetupNetworkModel(1);
            var mockUserNetworkModel = SetupUserNetworkModel();
            var mockProfileModel = SetupUserProfileModel();

            // Act
            var result = _service.Insert(insertInfo, userId);

            // Assert
            Assert.NotNull(result);
            mockNetworkModel.Verify(m => m.Insert(It.IsAny<INetworkDomainFactory>()), Times.Once);
            mockUserNetworkModel.Verify(m => m.Insert(It.IsAny<IUserNetworkDomainFactory>()), Times.Once);
            // Two profiles created: "Gerente" (L1) and "Vendedor" (L2)
            mockProfileModel.Verify(m => m.Insert(It.IsAny<IUserProfileDomainFactory>()), Times.Exactly(2));
        }

        [Fact]
        public void Insert_WithEmptyName_ShouldThrow()
        {
            // Arrange
            var insertInfo = CreateValidInsertInfo();
            insertInfo.Name = "";
            SetupNetworkModel();

            // Act & Assert
            var ex = Assert.Throws<Exception>(() => _service.Insert(insertInfo, 1));
            Assert.Equal("Name is empty", ex.Message);
        }

        [Fact]
        public void Insert_WithNullName_ShouldThrow()
        {
            // Arrange
            var insertInfo = CreateValidInsertInfo();
            insertInfo.Name = null!;
            SetupNetworkModel();

            // Act & Assert
            var ex = Assert.Throws<Exception>(() => _service.Insert(insertInfo, 1));
            Assert.Equal("Name is empty", ex.Message);
        }

        [Fact]
        public void Insert_WithDuplicateName_ShouldThrow()
        {
            // Arrange
            var insertInfo = CreateValidInsertInfo();

            var existingNetwork = new Mock<INetworkModel>();
            existingNetwork.SetupGet(m => m.NetworkId).Returns(99);

            var mockModel = new Mock<INetworkModel>();
            mockModel.SetupAllProperties();
            mockModel.SetupGet(m => m.NetworkId).Returns(0);
            mockModel.Setup(m => m.GetByName(insertInfo.Name, It.IsAny<INetworkDomainFactory>()))
                .Returns(existingNetwork.Object);
            _networkFactory.Setup(f => f.BuildNetworkModel()).Returns(mockModel.Object);

            // Act & Assert
            var ex = Assert.Throws<Exception>(() => _service.Insert(insertInfo, 1));
            Assert.Equal("Network with this name already registered", ex.Message);
        }

        [Fact]
        public void Insert_WithEmptyEmail_ShouldThrow()
        {
            // Arrange
            var insertInfo = CreateValidInsertInfo();
            insertInfo.Email = "";
            SetupNetworkModel();

            // Act & Assert
            var ex = Assert.Throws<Exception>(() => _service.Insert(insertInfo, 1));
            Assert.Equal("Email is empty", ex.Message);
        }

        [Fact]
        public void Insert_WithInvalidEmail_ShouldThrow()
        {
            // Arrange
            var insertInfo = CreateValidInsertInfo();
            insertInfo.Email = "not-an-email";
            SetupNetworkModel();

            // Act & Assert
            var ex = Assert.Throws<Exception>(() => _service.Insert(insertInfo, 1));
            Assert.Equal("Email is not valid", ex.Message);
        }

        [Fact]
        public void Insert_WithDuplicateEmail_ShouldThrow()
        {
            // Arrange
            var insertInfo = CreateValidInsertInfo();

            var existingNetwork = new Mock<INetworkModel>();
            existingNetwork.SetupGet(m => m.NetworkId).Returns(99);

            var mockModel = new Mock<INetworkModel>();
            mockModel.SetupAllProperties();
            mockModel.SetupGet(m => m.NetworkId).Returns(0);
            mockModel.Setup(m => m.GetByName(It.IsAny<string>(), It.IsAny<INetworkDomainFactory>()))
                .Returns((INetworkModel)null!);
            mockModel.Setup(m => m.GetByEmail(insertInfo.Email, It.IsAny<INetworkDomainFactory>()))
                .Returns(existingNetwork.Object);
            _networkFactory.Setup(f => f.BuildNetworkModel()).Returns(mockModel.Object);

            // Act & Assert
            var ex = Assert.Throws<Exception>(() => _service.Insert(insertInfo, 1));
            Assert.Equal("Network with email already registered", ex.Message);
        }

        [Fact]
        public void GetBySlug_ShouldDelegateToFactoryAndReturnModel()
        {
            // Arrange
            string slug = "teste1";
            var expectedModel = new Mock<INetworkModel>();

            var mockBuilder = new Mock<INetworkModel>();
            mockBuilder.Setup(m => m.GetBySlug(slug, It.IsAny<INetworkDomainFactory>()))
                .Returns(expectedModel.Object);
            _networkFactory.Setup(f => f.BuildNetworkModel()).Returns(mockBuilder.Object);

            // Act
            var result = _service.GetBySlug(slug);

            // Assert
            Assert.Same(expectedModel.Object, result);
            mockBuilder.Verify(m => m.GetBySlug(slug, _networkFactory.Object), Times.Once);
        }

        [Fact]
        public void GetBySlug_WhenNotFound_ShouldReturnNull()
        {
            // Arrange
            string slug = "missing-slug";
            var mockBuilder = new Mock<INetworkModel>();
            mockBuilder.Setup(m => m.GetBySlug(slug, It.IsAny<INetworkDomainFactory>()))
                .Returns((INetworkModel)null!);
            _networkFactory.Setup(f => f.BuildNetworkModel()).Returns(mockBuilder.Object);

            // Act
            var result = _service.GetBySlug(slug);

            // Assert
            Assert.Null(result);
        }

        [Fact]
        public void GetUserNetwork_ShouldDelegateToUserNetworkFactory()
        {
            // Arrange
            long networkId = 7;
            long userId = 42;
            var expected = new Mock<IUserNetworkModel>();

            var mockBuilder = new Mock<IUserNetworkModel>();
            mockBuilder.Setup(m => m.Get(networkId, userId, It.IsAny<IUserNetworkDomainFactory>()))
                .Returns(expected.Object);
            _userNetworkFactory.Setup(f => f.BuildUserNetworkModel()).Returns(mockBuilder.Object);

            // Act
            var result = _service.GetUserNetwork(networkId, userId);

            // Assert
            Assert.Same(expected.Object, result);
            mockBuilder.Verify(m => m.Get(networkId, userId, _userNetworkFactory.Object), Times.Once);
        }

        [Fact]
        public async Task GetUserNetworkInfo_WhenModelIsNull_ShouldReturnNull()
        {
            // Act
            var result = await _service.GetUserNetworkInfo(null!, token: "any-token");

            // Assert
            Assert.Null(result);
        }

        [Fact]
        public async Task GetNetworkInfo_WithImageKey_BuildsUrlFromS3()
        {
            var model = new Mock<INetworkModel>();
            model.SetupGet(m => m.Image).Returns("networks/a.png");
            _userNetworkFactory.Setup(f => f.BuildUserNetworkModel()).Returns(new Mock<IUserNetworkModel>().Object);
            _s3.Setup(s => s.GetUrlAsync("networks/a.png", It.IsAny<CancellationToken>())).ReturnsAsync("http://cdn/networks/a.png");

            var info = await _service.GetNetworkInfo(model.Object);

            Assert.Equal("http://cdn/networks/a.png", info.ImageUrl);
        }

        [Fact]
        public async Task GetNetworkInfo_WhenStorageFails_ReturnsInfoWithoutImageUrl()
        {
            var model = new Mock<INetworkModel>();
            model.SetupGet(m => m.Image).Returns("networks/a.png");
            _userNetworkFactory.Setup(f => f.BuildUserNetworkModel()).Returns(new Mock<IUserNetworkModel>().Object);
            _s3.Setup(s => s.GetUrlAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .ThrowsAsync(new MonexUp.DTO.Storage.S3StorageException("down"));

            var info = await _service.GetNetworkInfo(model.Object);

            Assert.NotNull(info);
            Assert.Null(info.ImageUrl);
        }

        [Fact]
        public void GetById_ShouldDelegateToFactory()
        {
            // Arrange
            long networkId = 5;
            var expectedModel = new Mock<INetworkModel>();

            var mockBuilder = new Mock<INetworkModel>();
            mockBuilder.Setup(m => m.GetById(networkId, It.IsAny<INetworkDomainFactory>()))
                .Returns(expectedModel.Object);
            _networkFactory.Setup(f => f.BuildNetworkModel()).Returns(mockBuilder.Object);

            // Act
            var result = _service.GetById(networkId);

            // Assert
            Assert.Same(expectedModel.Object, result);
            mockBuilder.Verify(m => m.GetById(networkId, _networkFactory.Object), Times.Once);
        }

        [Fact]
        public void ListByStatus_ShouldDelegateToFactory()
        {
            // Arrange
            var status = NetworkStatusEnum.Active;
            var networkList = new List<INetworkModel>
            {
                new Mock<INetworkModel>().Object,
                new Mock<INetworkModel>().Object
            };

            var mockBuilder = new Mock<INetworkModel>();
            mockBuilder.Setup(m => m.ListByStatus(status, It.IsAny<INetworkDomainFactory>()))
                .Returns(networkList);
            _networkFactory.Setup(f => f.BuildNetworkModel()).Returns(mockBuilder.Object);

            // Act
            var result = _service.ListByStatus(status);

            // Assert
            Assert.Equal(2, result.Count);
            mockBuilder.Verify(m => m.ListByStatus(status, _networkFactory.Object), Times.Once);
        }

        [Fact]
        public void RequestAccess_ShouldCreateUserNetworkWithWaitForApproval()
        {
            // Arrange
            long networkId = 1;
            long userId = 10;
            long referrerId = 5;

            var lowerProfile = new Mock<IUserProfileModel>();
            lowerProfile.SetupGet(m => m.ProfileId).Returns(42);
            lowerProfile.SetupGet(m => m.Level).Returns(2);

            var profileBuilder = new Mock<IUserProfileModel>();
            profileBuilder.Setup(m => m.ListByNetwork(networkId, It.IsAny<IUserProfileDomainFactory>()))
                .Returns(new List<IUserProfileModel> { lowerProfile.Object });
            _userProfileFactory.Setup(f => f.BuildUserProfileModel()).Returns(profileBuilder.Object);

            var mockUserNetwork = new Mock<IUserNetworkModel>();
            mockUserNetwork.SetupAllProperties();
            mockUserNetwork.Setup(m => m.Insert(It.IsAny<IUserNetworkDomainFactory>())).Returns(mockUserNetwork.Object);
            _userNetworkFactory.Setup(f => f.BuildUserNetworkModel()).Returns(mockUserNetwork.Object);

            // Act
            _service.RequestAccess(networkId, userId, referrerId);

            // Assert
            mockUserNetwork.Verify(m => m.Insert(It.IsAny<IUserNetworkDomainFactory>()), Times.Once);
            mockUserNetwork.VerifySet(m => m.Status = UserNetworkStatusEnum.WaitForApproval);
            mockUserNetwork.VerifySet(m => m.Role = UserRoleEnum.Seller);
            mockUserNetwork.VerifySet(m => m.ProfileId = 42);
            mockUserNetwork.VerifySet(m => m.ReferrerId = referrerId);
        }

        [Fact]
        public void ListByNetwork_Authenticated_ShouldRequestAllStatuses()
        {
            // Arrange
            long networkId = 7;
            var rows = new List<IUserNetworkModel> { new Mock<IUserNetworkModel>().Object };

            var mockBuilder = new Mock<IUserNetworkModel>();
            mockBuilder.Setup(m => m.ListByNetwork(networkId, true, It.IsAny<IUserNetworkDomainFactory>()))
                .Returns(rows);
            _userNetworkFactory.Setup(f => f.BuildUserNetworkModel()).Returns(mockBuilder.Object);

            // Act
            var result = _service.ListByNetwork(networkId, includeAllStatuses: true);

            // Assert
            Assert.Single(result);
            mockBuilder.Verify(m => m.ListByNetwork(networkId, true, _userNetworkFactory.Object), Times.Once);
        }

        [Fact]
        public void ListByNetwork_Anonymous_ShouldRequestActiveOnly()
        {
            // Arrange
            long networkId = 7;

            var mockBuilder = new Mock<IUserNetworkModel>();
            mockBuilder.Setup(m => m.ListByNetwork(networkId, false, It.IsAny<IUserNetworkDomainFactory>()))
                .Returns(new List<IUserNetworkModel>());
            _userNetworkFactory.Setup(f => f.BuildUserNetworkModel()).Returns(mockBuilder.Object);

            // Act
            var result = _service.ListByNetwork(networkId, includeAllStatuses: false);

            // Assert
            Assert.Empty(result);
            mockBuilder.Verify(m => m.ListByNetwork(networkId, false, _userNetworkFactory.Object), Times.Once);
        }
    }
}
