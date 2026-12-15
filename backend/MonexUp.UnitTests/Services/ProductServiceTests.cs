using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using MonexUp.Domain.Exceptions;
using MonexUp.Domain.Impl.Services;
using MonexUp.Domain.Interfaces.Factory;
using MonexUp.Domain.Interfaces.Models;
using MonexUp.DTO.Product;
using MonexUp.DTO.Storage;
using MonexUp.Infra.Interfaces.AppServices;
using MonexUp.UnitTests.Helpers;
using static MonexUp.UnitTests.Helpers.NetworkAccessKit;

namespace MonexUp.UnitTests.Services
{
    /// <summary>ProductService (spec 022): permissões, padrões, código único, categoria da rede, exclusão e leitura.</summary>
    public class ProductServiceTests
    {
        private readonly Mock<IProductModel> _newModel = new();
        private readonly Mock<IProductModel> _prototype = new();
        private IProductModel? _stored;
        private readonly Mock<IProductCategoryModel> _categoryPrototype = new();
        private readonly Mock<IProductImageModel> _imagePrototype = new();
        private readonly Mock<IS3AppService> _s3 = new();
        private readonly CapturingLogger<ProductService> _logger = new();
        private readonly ProductService _sut;
        private bool _codeExists;
        private bool _hasCharges;
        private int _searchedPageCount = 1;
        private ProductStatusEnum? _searchedStatus;
        private List<IProductImageModel> _images = new();

        public ProductServiceTests()
        {
            _newModel.SetupAllProperties();
            _newModel.Setup(m => m.ExistsCode(It.IsAny<long>(), It.IsAny<string>(), It.IsAny<long>(), It.IsAny<IProductDomainFactory>()))
                .Returns(() => _codeExists);
            _newModel.Setup(m => m.HasCharges(It.IsAny<IProductDomainFactory>())).Returns(() => _hasCharges);
            _newModel.Setup(m => m.Insert(It.IsAny<IProductDomainFactory>())).Returns(_newModel.Object);
            _newModel.Setup(m => m.Update(It.IsAny<IProductDomainFactory>())).Returns(_newModel.Object);

            _prototype.Setup(m => m.GetById(It.IsAny<long>(), It.IsAny<IProductDomainFactory>()))
                .Returns((long id, IProductDomainFactory _) => _stored!);
            _prototype.Setup(m => m.Search(It.IsAny<long>(), It.IsAny<string>(), It.IsAny<long?>(), It.IsAny<ProductStatusEnum?>(),
                    It.IsAny<int>(), out It.Ref<int>.IsAny, It.IsAny<IProductDomainFactory>()))
                .Returns(new SearchDelegate(Search));

            var productFactory = new Mock<IProductDomainFactory>();
            // Build devolve o protótipo (leituras) até que um teste de escrita o troque pelo modelo novo.
            productFactory.Setup(f => f.BuildProductModel()).Returns(() => _stored == null ? _newModel.Object : _prototype.Object);

            var categoryFactory = new Mock<IProductCategoryDomainFactory>();
            categoryFactory.Setup(f => f.BuildProductCategoryModel()).Returns(_categoryPrototype.Object);
            _categoryPrototype.Setup(m => m.GetById(It.IsAny<long>(), It.IsAny<IProductCategoryDomainFactory>())).Returns((IProductCategoryModel)null!);

            var imageFactory = new Mock<IProductImageDomainFactory>();
            imageFactory.Setup(f => f.BuildProductImageModel()).Returns(_imagePrototype.Object);
            _imagePrototype.Setup(m => m.ListByProduct(It.IsAny<long>(), It.IsAny<IProductImageDomainFactory>()))
                .Returns(() => _images);

            var network = new Mock<INetworkModel>();
            network.Setup(m => m.GetById(NetworkId, It.IsAny<INetworkDomainFactory>())).Returns(new Mock<INetworkModel>().Object);
            var networkFactory = new Mock<INetworkDomainFactory>();
            networkFactory.Setup(f => f.BuildNetworkModel()).Returns(network.Object);

            _s3.Setup(s => s.GetUrlAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((string key, CancellationToken _) => "http://s3.test/" + key);

            _sut = new ProductService(productFactory.Object, categoryFactory.Object, imageFactory.Object, networkFactory.Object,
                UserNetworkFactory().Object, UserService().Object, _s3.Object, _logger);
        }

        private delegate IEnumerable<IProductModel> SearchDelegate(long networkId, string keyword, long? categoryId,
            ProductStatusEnum? status, int pageNum, out int pageCount, IProductDomainFactory factory);

        private IEnumerable<IProductModel> Search(long networkId, string keyword, long? categoryId, ProductStatusEnum? status,
            int pageNum, out int pageCount, IProductDomainFactory factory)
        {
            _searchedStatus = status;
            pageCount = _searchedPageCount;
            return new[] { _storedForSearch() };
        }

        private IProductModel _storedForSearch()
        {
            var m = new Mock<IProductModel>();
            m.SetupAllProperties();
            m.Object.ProductId = 3;
            m.Object.NetworkId = NetworkId;
            m.Object.Code = "A";
            return m.Object;
        }

        private static ProductInsertInfo NewInfo() => new()
        {
            NetworkId = NetworkId, Code = "  CURSO-01 ", Name = " Curso ", Price = 100m
        };

        private void ExistingProduct(ProductStatusEnum status = ProductStatusEnum.Active, long networkId = NetworkId)
        {
            var m = new Mock<IProductModel>();
            m.SetupAllProperties();
            m.Object.ProductId = 3;
            m.Object.NetworkId = networkId;
            m.Object.Code = "OLD";
            m.Object.Name = "Antigo";
            m.Object.Status = status;
            m.Setup(x => x.HasCharges(It.IsAny<IProductDomainFactory>())).Returns(() => _hasCharges);
            m.Setup(x => x.ExistsCode(It.IsAny<long>(), It.IsAny<string>(), It.IsAny<long>(), It.IsAny<IProductDomainFactory>()))
                .Returns(() => _codeExists);
            m.Setup(x => x.Update(It.IsAny<IProductDomainFactory>())).Returns(m.Object);
            _stored = m.Object;
            _existingMock = m;
        }

        private Mock<IProductModel>? _existingMock;

        // ----- defaults e normalização -----

        [Fact]
        public void InsertInfo_Defaults_AreFixedPricePurchaseActive()
        {
            var info = new ProductInsertInfo();
            Assert.Equal(ProductPriceTypeEnum.Fixed, info.PriceType);
            Assert.Equal(ProductTypeEnum.Purchase, info.ProductType);
            Assert.Equal(ProductStatusEnum.Active, info.Status);
            Assert.Equal(0, info.Frequency);
            Assert.False(info.IsDonation);
            Assert.Equal(0m, info.DeliveryPrice);
            Assert.Null(info.CommissionType);
        }

        [Fact]
        public async Task Insert_Manager_TrimsFieldsAndPersistsInTheInformedNetwork()
        {
            var result = await _sut.InsertAsync(NewInfo(), Manager);

            Assert.Equal("CURSO-01", result.Code);
            Assert.Equal("Curso", result.Name);
            Assert.Equal(NetworkId, result.NetworkId);
            Assert.Equal(100m, result.Price);
            Assert.Equal(ProductStatusEnum.Active, result.Status);
            _newModel.Verify(m => m.Insert(It.IsAny<IProductDomainFactory>()), Times.Once);
        }

        [Fact]
        public async Task Insert_Purchase_ForcesFrequencyZero()
        {
            var info = NewInfo();
            info.ProductType = ProductTypeEnum.Purchase;
            info.Frequency = 6;

            var result = await _sut.InsertAsync(info, Manager);

            Assert.Equal(0, result.Frequency);
        }

        [Theory]
        [InlineData(1)]
        [InlineData(2)]
        [InlineData(3)]
        [InlineData(6)]
        [InlineData(12)]
        public async Task Insert_Subscription_KeepsInformedFrequency(int frequency)
        {
            var info = NewInfo();
            info.ProductType = ProductTypeEnum.Subscription;
            info.Frequency = frequency;

            var result = await _sut.InsertAsync(info, Manager);

            Assert.Equal(frequency, result.Frequency);
        }

        [Fact]
        public async Task Insert_FreePrice_DropsAnyInformedPrice()
        {
            var info = NewInfo();
            info.PriceType = ProductPriceTypeEnum.Free;
            info.Price = 99m;

            var result = await _sut.InsertAsync(info, Manager);

            Assert.Null(result.Price);
        }

        [Fact]
        public async Task Insert_CommissionTypeNull_DropsCommissionValue()
        {
            var info = NewInfo();
            info.CommissionType = null;
            info.CommissionValue = 10m;

            var result = await _sut.InsertAsync(info, Manager);

            Assert.Null(result.CommissionType);
            Assert.Null(result.CommissionValue);
        }

        [Fact]
        public async Task Insert_BlankDescription_IsStoredAsNull_AndCategoryZeroAsNull()
        {
            var info = NewInfo();
            info.Description = "   ";
            info.CategoryId = 0;

            var result = await _sut.InsertAsync(info, Manager);

            Assert.Null(result.Description);
            Assert.Null(result.CategoryId);
        }

        // ----- código único -----

        [Fact]
        public async Task Insert_DuplicateCode_ThrowsConflict_AndDoesNotInsert()
        {
            _codeExists = true;

            var ex = await Assert.ThrowsAsync<ConflictException>(() => _sut.InsertAsync(NewInfo(), Manager));

            Assert.Equal(409, ex.StatusCode);
            Assert.Equal(ProductService.DUPLICATE_CODE, ex.Message);
            _newModel.Verify(m => m.Insert(It.IsAny<IProductDomainFactory>()), Times.Never);
        }

        [Fact]
        public async Task Insert_ChecksCodeUsingTrimmedCodeAndNetwork()
        {
            await _sut.InsertAsync(NewInfo(), Manager);

            _newModel.Verify(m => m.ExistsCode(NetworkId, "CURSO-01", 0, It.IsAny<IProductDomainFactory>()), Times.Once);
        }

        [Fact]
        public async Task Update_DuplicateCodeOfAnotherProduct_ThrowsConflict()
        {
            ExistingProduct();
            _codeExists = true;
            var info = new ProductUpdateInfo { ProductId = 3, NetworkId = NetworkId, Code = "OUTRO", Name = "X", Price = 10m };

            await Assert.ThrowsAsync<ConflictException>(() => _sut.UpdateAsync(info, Manager));
            _existingMock!.Verify(m => m.ExistsCode(NetworkId, "OUTRO", 3, It.IsAny<IProductDomainFactory>()), Times.Once);
            _existingMock.Verify(m => m.Update(It.IsAny<IProductDomainFactory>()), Times.Never);
        }

        // ----- permissões -----

        [Fact]
        public async Task Insert_Admin_IsAllowed()
        {
            var result = await _sut.InsertAsync(NewInfo(), Admin);
            Assert.Equal("CURSO-01", result.Code);
        }

        [Theory]
        [InlineData(Member)]
        [InlineData(InactiveMember)]
        [InlineData(Outsider)]
        public async Task Insert_NonManager_IsForbidden(long userId)
        {
            var ex = await Assert.ThrowsAsync<MonexUpException>(() => _sut.InsertAsync(NewInfo(), userId));

            Assert.Equal(403, ex.StatusCode);
            Assert.Equal(ProductService.FORBIDDEN_WRITE, ex.Message);
            _newModel.Verify(m => m.Insert(It.IsAny<IProductDomainFactory>()), Times.Never);
        }

        [Fact]
        public async Task Insert_UnknownNetwork_Returns404()
        {
            var info = NewInfo();
            info.NetworkId = 999;
            var network = new Mock<INetworkModel>();
            var factory = new Mock<INetworkDomainFactory>();
            factory.Setup(f => f.BuildNetworkModel()).Returns(network.Object);
            network.Setup(m => m.GetById(999, It.IsAny<INetworkDomainFactory>())).Returns((INetworkModel)null!);
            var sut = new ProductService(Mock.Of<IProductDomainFactory>(), Mock.Of<IProductCategoryDomainFactory>(),
                Mock.Of<IProductImageDomainFactory>(), factory.Object, UserNetworkFactory().Object, UserService().Object,
                _s3.Object, NullLogger<ProductService>.Instance);

            var ex = await Assert.ThrowsAsync<MonexUpException>(() => sut.InsertAsync(info, Manager));
            Assert.Equal(404, ex.StatusCode);
        }

        [Fact]
        public async Task Update_PlainMember_IsForbidden()
        {
            ExistingProduct();
            var info = new ProductUpdateInfo { ProductId = 3, NetworkId = NetworkId, Code = "X", Name = "X", Price = 10m };

            var ex = await Assert.ThrowsAsync<MonexUpException>(() => _sut.UpdateAsync(info, Member));

            Assert.Equal(403, ex.StatusCode);
            _existingMock!.Verify(m => m.Update(It.IsAny<IProductDomainFactory>()), Times.Never);
        }

        [Fact]
        public async Task Update_IgnoresNetworkInBody_KeepingTheProductNetwork()
        {
            ExistingProduct();
            var info = new ProductUpdateInfo { ProductId = 3, NetworkId = 999, Code = "NOVO", Name = "Novo", Price = 10m };

            var result = await _sut.UpdateAsync(info, Manager);

            Assert.Equal(NetworkId, result.NetworkId);
            Assert.Equal("NOVO", result.Code);
        }

        [Fact]
        public async Task Update_ProductFromAnotherNetwork_UsesThatNetworkForPermission()
        {
            ExistingProduct(networkId: 2); // o gestor 10 só tem vínculo na rede 1
            var info = new ProductUpdateInfo { ProductId = 3, NetworkId = NetworkId, Code = "X", Name = "X", Price = 10m };

            var ex = await Assert.ThrowsAsync<MonexUpException>(() => _sut.UpdateAsync(info, Manager));
            Assert.Equal(403, ex.StatusCode);
        }

        [Fact]
        public async Task Update_UnknownProduct_Returns404()
        {
            _stored = null;
            // BuildProductModel devolve o modelo novo quando não há produto; o GetById dele devolve null.
            _newModel.Setup(m => m.GetById(It.IsAny<long>(), It.IsAny<IProductDomainFactory>())).Returns((IProductModel)null!);

            var ex = await Assert.ThrowsAsync<MonexUpException>(() =>
                _sut.UpdateAsync(new ProductUpdateInfo { ProductId = 77, NetworkId = NetworkId, Code = "X", Name = "X" }, Manager));
            Assert.Equal(404, ex.StatusCode);
        }

        // ----- categoria -----

        [Fact]
        public async Task Insert_CategoryFromOtherNetwork_IsRejectedWith400()
        {
            var category = new Mock<IProductCategoryModel>();
            category.SetupGet(c => c.NetworkId).Returns(2);
            _categoryPrototype.Setup(m => m.GetById(5, It.IsAny<IProductCategoryDomainFactory>())).Returns(category.Object);
            var info = NewInfo();
            info.CategoryId = 5;

            var ex = await Assert.ThrowsAsync<ValidationException>(() => _sut.InsertAsync(info, Manager));

            Assert.Equal(400, ex.StatusCode);
            _newModel.Verify(m => m.Insert(It.IsAny<IProductDomainFactory>()), Times.Never);
        }

        [Fact]
        public async Task Insert_UnknownCategory_IsRejectedWith400()
        {
            var info = NewInfo();
            info.CategoryId = 404;

            await Assert.ThrowsAsync<ValidationException>(() => _sut.InsertAsync(info, Manager));
        }

        [Fact]
        public async Task Insert_CategoryFromSameNetwork_IsAcceptedAndNameReturned()
        {
            var category = new Mock<IProductCategoryModel>();
            category.SetupGet(c => c.NetworkId).Returns(NetworkId);
            category.SetupGet(c => c.Name).Returns("Cursos");
            _categoryPrototype.Setup(m => m.GetById(5, It.IsAny<IProductCategoryDomainFactory>())).Returns(category.Object);
            var info = NewInfo();
            info.CategoryId = 5;

            var result = await _sut.InsertAsync(info, Manager);

            Assert.Equal(5, result.CategoryId);
            Assert.Equal("Cursos", result.CategoryName);
        }

        // ----- exclusão -----

        [Fact]
        public async Task Delete_ProductWithCharges_ThrowsConflict_AndKeepsProduct()
        {
            ExistingProduct();
            _hasCharges = true;

            var ex = await Assert.ThrowsAsync<ConflictException>(() => _sut.DeleteAsync(3, Manager));

            Assert.Equal(ProductService.HAS_CHARGES, ex.Message);
            _existingMock!.Verify(m => m.Delete(It.IsAny<IProductDomainFactory>()), Times.Never);
            _s3.Verify(s => s.DeleteAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task Delete_WithoutCharges_DeletesProductAndItsPhotos()
        {
            ExistingProduct();
            _images = new List<IProductImageModel> { Image(1, "products/a.png"), Image(2, "products/b.png") };

            await _sut.DeleteAsync(3, Manager);

            _existingMock!.Verify(m => m.Delete(It.IsAny<IProductDomainFactory>()), Times.Once);
            _s3.Verify(s => s.DeleteAsync("products/a.png", It.IsAny<CancellationToken>()), Times.Once);
            _s3.Verify(s => s.DeleteAsync("products/b.png", It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task Delete_PhotoRemovalFailure_IsLoggedAndDoesNotFail()
        {
            ExistingProduct();
            _images = new List<IProductImageModel> { Image(1, "products/a.png") };
            _s3.Setup(s => s.DeleteAsync("products/a.png", It.IsAny<CancellationToken>())).ThrowsAsync(new S3StorageException("falhou"));

            await _sut.DeleteAsync(3, Manager);

            _existingMock!.Verify(m => m.Delete(It.IsAny<IProductDomainFactory>()), Times.Once);
            Assert.Contains("Warning", _logger.AllText);
        }

        [Fact]
        public async Task Delete_PlainMember_IsForbidden()
        {
            ExistingProduct();

            var ex = await Assert.ThrowsAsync<MonexUpException>(() => _sut.DeleteAsync(3, Member));

            Assert.Equal(403, ex.StatusCode);
            _existingMock!.Verify(m => m.Delete(It.IsAny<IProductDomainFactory>()), Times.Never);
        }

        // ----- leitura -----

        [Fact]
        public async Task Get_PlainMember_CannotSeeInactiveProduct()
        {
            ExistingProduct(ProductStatusEnum.Inactive);

            var ex = await Assert.ThrowsAsync<MonexUpException>(() => _sut.GetAsync(3, Member));

            Assert.Equal(404, ex.StatusCode);
        }

        [Fact]
        public async Task Get_PlainMember_SeesActiveProduct_WithoutHasChargesFlag()
        {
            ExistingProduct();
            _hasCharges = true;

            var result = await _sut.GetAsync(3, Member);

            Assert.Equal(3, result.ProductId);
            Assert.False(result.HasCharges);
        }

        [Fact]
        public async Task Get_Manager_SeesInactiveProduct_WithHasChargesFlag()
        {
            ExistingProduct(ProductStatusEnum.Inactive);
            _hasCharges = true;

            var result = await _sut.GetAsync(3, Manager);

            Assert.True(result.HasCharges);
        }

        [Fact]
        public async Task Get_Outsider_IsForbidden()
        {
            ExistingProduct();

            var ex = await Assert.ThrowsAsync<MonexUpException>(() => _sut.GetAsync(3, Outsider));

            Assert.Equal(403, ex.StatusCode);
            Assert.Equal(ProductService.FORBIDDEN_READ, ex.Message);
        }

        [Fact]
        public async Task Get_InactiveMember_IsForbidden()
        {
            ExistingProduct();
            await Assert.ThrowsAsync<MonexUpException>(() => _sut.GetAsync(3, InactiveMember));
        }

        [Fact]
        public async Task Get_Admin_ReadsEvenWithoutMembership()
        {
            ExistingProduct(ProductStatusEnum.Inactive);
            var result = await _sut.GetAsync(3, Admin);
            Assert.Equal(3, result.ProductId);
        }

        [Fact]
        public async Task Search_PlainMember_AlwaysFiltersByActive_IgnoringRequestedStatus()
        {
            ExistingProduct();

            await _sut.SearchAsync(NetworkId, "", null, ProductStatusEnum.Inactive, 1, Member);

            Assert.Equal(ProductStatusEnum.Active, _searchedStatus);
        }

        [Fact]
        public async Task Search_Manager_UsesRequestedStatus()
        {
            ExistingProduct();

            await _sut.SearchAsync(NetworkId, "", null, ProductStatusEnum.Inactive, 1, Manager);
            Assert.Equal(ProductStatusEnum.Inactive, _searchedStatus);

            await _sut.SearchAsync(NetworkId, "", null, null, 1, Manager);
            Assert.Null(_searchedStatus);
        }

        [Fact]
        public async Task Search_Outsider_IsForbidden()
        {
            var ex = await Assert.ThrowsAsync<MonexUpException>(() => _sut.SearchAsync(NetworkId, "", null, null, 1, Outsider));
            Assert.Equal(403, ex.StatusCode);
        }

        [Fact]
        public async Task Search_PageBelowOne_IsNormalizedToOne_AndPageCountIsReturned()
        {
            ExistingProduct();
            _searchedPageCount = 4;

            var result = await _sut.SearchAsync(NetworkId, "", null, null, 0, Manager);

            Assert.Equal(1, result.PageNum);
            Assert.Equal(4, result.PageCount);
            Assert.Single(result.Items);
        }

        // ----- fotos / apresentação -----

        [Fact]
        public async Task Get_ReturnsPhotoUrls_AndMainImageUrl()
        {
            ExistingProduct();
            _images = new List<IProductImageModel> { Image(1, "products/a.png", main: false, sort: 2), Image(2, "products/b.png", main: true, sort: 1) };

            var result = await _sut.GetAsync(3, Manager);

            Assert.Equal(2, result.Images.Count);
            Assert.Equal("http://s3.test/products/b.png", result.MainImageUrl);
        }

        [Fact]
        public async Task Get_WhenStorageFailsToBuildUrl_StillReturnsProductAndLogsWarning()
        {
            ExistingProduct();
            _images = new List<IProductImageModel> { Image(1, "products/a.png", main: true) };
            _s3.Setup(s => s.GetUrlAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ThrowsAsync(new S3StorageException("x"));

            var result = await _sut.GetAsync(3, Manager);

            Assert.Null(result.MainImageUrl);
            Assert.Contains("Warning", _logger.AllText);
        }

        [Fact]
        public async Task GetPresentation_UnknownProduct_ReturnsNull()
        {
            _stored = null;
            _newModel.Setup(m => m.GetById(It.IsAny<long>(), It.IsAny<IProductDomainFactory>())).Returns((IProductModel)null!);
            Assert.Null(await _sut.GetPresentationAsync(99));
        }

        [Fact]
        public async Task GetPresentation_ReturnsDescriptionAndMainImage_FallingBackToFirstImage()
        {
            ExistingProduct();
            _existingMock!.Object.Description = "Descrição";
            _images = new List<IProductImageModel> { Image(1, "products/a.png", main: false) };

            var result = await _sut.GetPresentationAsync(3);

            Assert.Equal("Descrição", result!.Description);
            Assert.Equal("http://s3.test/products/a.png", result.MainImageUrl);
        }

        private static IProductImageModel Image(long id, string key, bool main = false, int sort = 1)
        {
            var m = new Mock<IProductImageModel>();
            m.SetupAllProperties();
            m.Object.ImageId = id;
            m.Object.ImageKey = key;
            m.Object.IsMain = main;
            m.Object.SortOrder = sort;
            return m.Object;
        }
    }
}
