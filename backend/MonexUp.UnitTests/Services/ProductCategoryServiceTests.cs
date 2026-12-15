using Moq;
using MonexUp.Domain.Exceptions;
using MonexUp.Domain.Impl.Services;
using MonexUp.Domain.Interfaces.Factory;
using MonexUp.Domain.Interfaces.Models;
using MonexUp.DTO.Product;
using MonexUp.UnitTests.Helpers;
using static MonexUp.UnitTests.Helpers.NetworkAccessKit;

namespace MonexUp.UnitTests.Services
{
    /// <summary>ProductCategoryService (spec 022): nome único por rede, exclusão com produtos e permissões.</summary>
    public class ProductCategoryServiceTests
    {
        private readonly Mock<IProductCategoryModel> _model = new();
        private readonly Mock<IProductModel> _productModel = new();
        private readonly ProductCategoryService _sut;
        private IProductCategoryModel? _stored;
        private bool _nameExists;
        private int _productCount;
        private long _storedNetwork = NetworkId;

        public ProductCategoryServiceTests()
        {
            _model.SetupAllProperties();
            _model.Setup(m => m.ExistsName(It.IsAny<long>(), It.IsAny<string>(), It.IsAny<long>(), It.IsAny<IProductCategoryDomainFactory>()))
                .Returns(() => _nameExists);
            _model.Setup(m => m.Insert(It.IsAny<IProductCategoryDomainFactory>())).Returns(_model.Object);
            _model.Setup(m => m.Update(It.IsAny<IProductCategoryDomainFactory>())).Returns(_model.Object);
            _model.Setup(m => m.GetById(It.IsAny<long>(), It.IsAny<IProductCategoryDomainFactory>())).Returns(() => _stored!);
            _model.Setup(m => m.ListByNetwork(It.IsAny<long>(), It.IsAny<IProductCategoryDomainFactory>()))
                .Returns(() => new[] { _model.Object });

            var categoryFactory = new Mock<IProductCategoryDomainFactory>();
            categoryFactory.Setup(f => f.BuildProductCategoryModel()).Returns(_model.Object);

            _productModel.Setup(m => m.CountByCategory(It.IsAny<long>(), It.IsAny<IProductDomainFactory>())).Returns(() => _productCount);
            var productFactory = new Mock<IProductDomainFactory>();
            productFactory.Setup(f => f.BuildProductModel()).Returns(_productModel.Object);

            var network = new Mock<INetworkModel>();
            network.Setup(m => m.GetById(NetworkId, It.IsAny<INetworkDomainFactory>())).Returns(new Mock<INetworkModel>().Object);
            var networkFactory = new Mock<INetworkDomainFactory>();
            networkFactory.Setup(f => f.BuildNetworkModel()).Returns(network.Object);

            _sut = new ProductCategoryService(categoryFactory.Object, productFactory.Object, networkFactory.Object,
                UserNetworkFactory().Object, UserService().Object);
        }

        private void Existing()
        {
            _model.Object.CategoryId = 5;
            _model.Object.NetworkId = _storedNetwork;
            _model.Object.Name = "Cursos";
            _stored = _model.Object;
        }

        [Fact]
        public async Task Insert_Manager_TrimsNameAndPersists()
        {
            var result = await _sut.InsertAsync(new ProductCategoryInsertInfo { NetworkId = NetworkId, Name = "  Cursos  " }, Manager);

            Assert.Equal("Cursos", result.Name);
            Assert.Equal(NetworkId, result.NetworkId);
            _model.Verify(m => m.Insert(It.IsAny<IProductCategoryDomainFactory>()), Times.Once);
        }

        [Fact]
        public async Task Insert_DuplicateName_ThrowsConflict()
        {
            _nameExists = true;

            var ex = await Assert.ThrowsAsync<ConflictException>(() =>
                _sut.InsertAsync(new ProductCategoryInsertInfo { NetworkId = NetworkId, Name = "cursos" }, Manager));

            Assert.Equal(ProductCategoryService.DUPLICATE_NAME, ex.Message);
            _model.Verify(m => m.Insert(It.IsAny<IProductCategoryDomainFactory>()), Times.Never);
            _model.Verify(m => m.ExistsName(NetworkId, "cursos", 0, It.IsAny<IProductCategoryDomainFactory>()), Times.Once);
        }

        [Theory]
        [InlineData(Member)]
        [InlineData(Outsider)]
        public async Task Insert_NonManager_IsForbidden(long userId)
        {
            var ex = await Assert.ThrowsAsync<MonexUpException>(() =>
                _sut.InsertAsync(new ProductCategoryInsertInfo { NetworkId = NetworkId, Name = "X" }, userId));

            Assert.Equal(403, ex.StatusCode);
            _model.Verify(m => m.Insert(It.IsAny<IProductCategoryDomainFactory>()), Times.Never);
        }

        [Fact]
        public async Task Insert_Admin_IsAllowed()
        {
            var result = await _sut.InsertAsync(new ProductCategoryInsertInfo { NetworkId = NetworkId, Name = "X" }, Admin);
            Assert.Equal("X", result.Name);
        }

        [Fact]
        public async Task Update_RenamesWithinSameNetwork_ExcludingItselfFromDuplicateCheck()
        {
            Existing();

            var result = await _sut.UpdateAsync(new ProductCategoryUpdateInfo { CategoryId = 5, Name = " Livros " }, Manager);

            Assert.Equal("Livros", result.Name);
            _model.Verify(m => m.ExistsName(NetworkId, "Livros", 5, It.IsAny<IProductCategoryDomainFactory>()), Times.Once);
        }

        [Fact]
        public async Task Update_DuplicateName_ThrowsConflict()
        {
            Existing();
            _nameExists = true;

            await Assert.ThrowsAsync<ConflictException>(() =>
                _sut.UpdateAsync(new ProductCategoryUpdateInfo { CategoryId = 5, Name = "Outra" }, Manager));
            _model.Verify(m => m.Update(It.IsAny<IProductCategoryDomainFactory>()), Times.Never);
        }

        [Fact]
        public async Task Update_PlainMember_IsForbidden()
        {
            Existing();
            var ex = await Assert.ThrowsAsync<MonexUpException>(() =>
                _sut.UpdateAsync(new ProductCategoryUpdateInfo { CategoryId = 5, Name = "X" }, Member));
            Assert.Equal(403, ex.StatusCode);
        }

        [Fact]
        public async Task Update_UnknownCategory_Returns404()
        {
            var ex = await Assert.ThrowsAsync<MonexUpException>(() =>
                _sut.UpdateAsync(new ProductCategoryUpdateInfo { CategoryId = 5, Name = "X" }, Manager));
            Assert.Equal(404, ex.StatusCode);
        }

        [Fact]
        public async Task Delete_WithProducts_ThrowsConflict_AndKeepsCategory()
        {
            Existing();
            _productCount = 2;

            var ex = await Assert.ThrowsAsync<ConflictException>(() => _sut.DeleteAsync(5, Manager));

            Assert.Equal(ProductCategoryService.HAS_PRODUCTS, ex.Message);
            _model.Verify(m => m.Delete(It.IsAny<IProductCategoryDomainFactory>()), Times.Never);
        }

        [Fact]
        public async Task Delete_Empty_Deletes()
        {
            Existing();

            await _sut.DeleteAsync(5, Manager);

            _model.Verify(m => m.Delete(It.IsAny<IProductCategoryDomainFactory>()), Times.Once);
        }

        [Fact]
        public async Task Delete_PlainMember_IsForbidden()
        {
            Existing();
            var ex = await Assert.ThrowsAsync<MonexUpException>(() => _sut.DeleteAsync(5, Member));
            Assert.Equal(403, ex.StatusCode);
            _model.Verify(m => m.Delete(It.IsAny<IProductCategoryDomainFactory>()), Times.Never);
        }

        [Fact]
        public async Task Delete_CategoryOfAnotherNetwork_IsForbiddenForTheManagerOfNetworkOne()
        {
            _storedNetwork = 2;
            Existing();
            var ex = await Assert.ThrowsAsync<MonexUpException>(() => _sut.DeleteAsync(5, Manager));
            Assert.Equal(403, ex.StatusCode);
        }

        [Fact]
        public async Task List_PlainMember_CanReadAndSeesProductCount()
        {
            Existing();
            _productCount = 3;

            var result = await _sut.ListAsync(NetworkId, Member);

            Assert.Equal(3, Assert.Single(result).ProductCount);
        }

        [Theory]
        [InlineData(Outsider)]
        [InlineData(InactiveMember)]
        public async Task List_NonMember_IsForbidden(long userId)
        {
            var ex = await Assert.ThrowsAsync<MonexUpException>(() => _sut.ListAsync(NetworkId, userId));
            Assert.Equal(403, ex.StatusCode);
        }
    }
}
