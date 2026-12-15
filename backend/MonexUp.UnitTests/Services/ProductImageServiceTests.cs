using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using MonexUp.Domain.Exceptions;
using MonexUp.Domain.Impl.Services;
using MonexUp.Domain.Interfaces.Factory;
using MonexUp.Domain.Interfaces.Models;
using MonexUp.DTO.Storage;
using MonexUp.Infra.Interfaces.AppServices;
using MonexUp.UnitTests.Helpers;
using static MonexUp.UnitTests.Helpers.NetworkAccessKit;

namespace MonexUp.UnitTests.Services
{
    /// <summary>ProductImageService (spec 022) com S3 falso: limite de 10, validação, foto principal e permissões.</summary>
    public class ProductImageServiceTests
    {
        private const long ProductId = 3;

        private readonly FakeS3 _s3 = new();
        private readonly CapturingLogger<ProductImageService> _logger = new();
        private readonly List<IProductImageModel> _store = new();
        private readonly Mock<IProductImageModel> _prototype = new();
        private readonly ProductImageService _sut;
        private long _nextId = 100;
        private long _productNetwork = NetworkId;
        private bool _productExists = true;
        private bool _failInsert;

        public ProductImageServiceTests()
        {
            var product = new Mock<IProductModel>();
            product.SetupAllProperties();
            product.Object.ProductId = ProductId;
            var productPrototype = new Mock<IProductModel>();
            productPrototype.Setup(m => m.GetById(ProductId, It.IsAny<IProductDomainFactory>())).Returns(() =>
            {
                if (!_productExists) return null!;
                product.Object.NetworkId = _productNetwork;
                return product.Object;
            });
            var productFactory = new Mock<IProductDomainFactory>();
            productFactory.Setup(f => f.BuildProductModel()).Returns(productPrototype.Object);

            _prototype.Setup(m => m.ListByProduct(ProductId, It.IsAny<IProductImageDomainFactory>()))
                .Returns(() => _store.Where(x => x.ProductId == ProductId).ToList());
            _prototype.Setup(m => m.GetById(It.IsAny<long>(), It.IsAny<IProductImageDomainFactory>()))
                .Returns((long id, IProductImageDomainFactory _) => _store.FirstOrDefault(x => x.ImageId == id)!);
            var imageFactory = new Mock<IProductImageDomainFactory>();
            imageFactory.Setup(f => f.BuildProductImageModel()).Returns(NewModel);

            _sut = new ProductImageService(productFactory.Object, imageFactory.Object, UserNetworkFactory().Object,
                UserService().Object, _s3, _logger);
        }

        /// <summary>Modelo de imagem que se grava/remove na lista viva, como o repositório faria.</summary>
        private IProductImageModel NewModel()
        {
            var m = new Mock<IProductImageModel>();
            m.SetupAllProperties();
            m.Setup(x => x.ListByProduct(It.IsAny<long>(), It.IsAny<IProductImageDomainFactory>()))
                .Returns((long id, IProductImageDomainFactory f) => _prototype.Object.ListByProduct(id, f));
            m.Setup(x => x.GetById(It.IsAny<long>(), It.IsAny<IProductImageDomainFactory>()))
                .Returns((long id, IProductImageDomainFactory f) => _prototype.Object.GetById(id, f));
            m.Setup(x => x.Insert(It.IsAny<IProductImageDomainFactory>())).Returns(() =>
            {
                if (_failInsert) throw new InvalidOperationException("db");
                m.Object.ImageId = _nextId++;
                _store.Add(m.Object);
                return m.Object;
            });
            m.Setup(x => x.Update(It.IsAny<IProductImageDomainFactory>())).Returns(m.Object);
            m.Setup(x => x.Delete(It.IsAny<IProductImageDomainFactory>())).Callback(() => _store.Remove(m.Object));
            return m.Object;
        }

        private IProductImageModel Seed(long id, bool main, int sort, string? key = null)
        {
            var m = NewModel();
            m.ImageId = id;
            m.ProductId = ProductId;
            m.IsMain = main;
            m.SortOrder = sort;
            m.ImageKey = key ?? $"products/{id}.png";
            _store.Add(m);
            return m;
        }

        private Task<MonexUp.DTO.Product.ProductImageInfo> Upload(long user = Manager, string type = "image/png",
            string name = "a.png", long length = 10)
            => _sut.UploadAsync(ProductId, user, new MemoryStream(new byte[10]), name, type, length);

        // ----- upload -----

        [Fact]
        public async Task Upload_FirstImage_BecomesMain_WithSortOrderOne()
        {
            var result = await Upload();

            Assert.True(result.IsMain);
            Assert.Equal(1, result.SortOrder);
            Assert.Equal("http://s3.test/" + _s3.LastUploadedKey, result.Url);
            Assert.Equal("products", _s3.LastSubFolder);
            Assert.Equal("image/png", _s3.LastContentType);
            Assert.Single(_store);
        }

        [Fact]
        public async Task Upload_Next_IsNotMain_AndGetsNextSortOrder()
        {
            Seed(1, main: true, sort: 1);
            Seed(2, main: false, sort: 5);

            var result = await Upload();

            Assert.False(result.IsMain);
            Assert.Equal(6, result.SortOrder);
            Assert.Equal(1, _store.Count(x => x.IsMain));
        }

        [Fact]
        public async Task Upload_NormalizesContentTypeToLowerCase()
        {
            await Upload(type: "IMAGE/WEBP", name: "a.WEBP");
            Assert.Equal("image/webp", _s3.LastContentType);
        }

        [Fact]
        public async Task Upload_TenthImage_IsAccepted_EleventhIsRejected()
        {
            for (var i = 1; i <= 9; i++) Seed(i, main: i == 1, sort: i);

            await Upload();
            Assert.Equal(10, _store.Count);

            var ex = await Assert.ThrowsAsync<ValidationException>(() => Upload());
            Assert.Equal(400, ex.StatusCode);
            Assert.Equal(ProductImageService.TOO_MANY, ex.Message);
            Assert.Equal(10, _store.Count);
            Assert.Equal(1, _s3.UploadCount); // só a décima foto subiu; a 11ª foi barrada antes do S3
        }

        [Theory]
        [InlineData("application/pdf", "a.pdf", 10)]
        [InlineData("image/gif", "a.gif", 10)]
        [InlineData("image/png", "a.exe", 10)]
        [InlineData("image/png", "a.png", 5 * 1024 * 1024 + 1)]
        [InlineData("image/png", "a.png", 0)]
        public async Task Upload_InvalidTypeOrSize_Returns400_WithoutTouchingStorage(string type, string name, long length)
        {
            var ex = await Assert.ThrowsAsync<ValidationException>(() => Upload(type: type, name: name, length: length));

            Assert.Equal(400, ex.StatusCode);
            Assert.Equal(0, _s3.UploadCount);
            Assert.Empty(_store);
        }

        [Theory]
        [InlineData("image/jpeg", "a.jpg")]
        [InlineData("image/jpeg", "a.jpeg")]
        [InlineData("image/png", "a.png")]
        [InlineData("image/webp", "a.webp")]
        public async Task Upload_AllowedTypes_AreAccepted(string type, string name)
        {
            var result = await Upload(type: type, name: name);
            Assert.True(result.ImageId > 0);
        }

        [Fact]
        public async Task Upload_ExactlyFiveMegabytes_IsAccepted()
        {
            var result = await Upload(length: 5 * 1024 * 1024);
            Assert.True(result.ImageId > 0);
        }

        [Theory]
        [InlineData(Member)]
        [InlineData(Outsider)]
        public async Task Upload_NonManager_IsForbidden(long userId)
        {
            var ex = await Assert.ThrowsAsync<MonexUpException>(() => Upload(user: userId));

            Assert.Equal(403, ex.StatusCode);
            Assert.Equal(0, _s3.UploadCount);
        }

        [Fact]
        public async Task Upload_Admin_IsAllowed()
        {
            var result = await Upload(user: Admin);
            Assert.True(result.IsMain);
        }

        [Fact]
        public async Task Upload_UnknownProduct_Returns404()
        {
            _productExists = false;
            var ex = await Assert.ThrowsAsync<MonexUpException>(() => Upload());
            Assert.Equal(404, ex.StatusCode);
        }

        [Fact]
        public async Task Upload_StorageFailure_Returns503_AndSavesNothing()
        {
            _s3.FailUpload = true;

            var ex = await Assert.ThrowsAsync<MonexUpException>(() => Upload());

            Assert.Equal(503, ex.StatusCode);
            Assert.Empty(_store);
            Assert.Contains("Error", _logger.AllText);
        }

        [Fact]
        public async Task Upload_DatabaseFailure_RemovesTheUploadedFileAndRethrows()
        {
            _failInsert = true;

            await Assert.ThrowsAsync<InvalidOperationException>(() => Upload());

            Assert.Contains(_s3.LastUploadedKey!, _s3.Deleted);
        }

        // ----- foto principal -----

        [Fact]
        public async Task SetMain_MovesTheMainFlagToTheTarget_KeepingExactlyOneMain()
        {
            Seed(1, main: true, sort: 1);
            var second = Seed(2, main: false, sort: 2);
            Seed(3, main: false, sort: 3);

            await _sut.SetMainAsync(ProductId, 2, Manager);

            Assert.Single(_store.Where(x => x.IsMain));
            Assert.True(second.IsMain);
            Assert.False(_store.Single(x => x.ImageId == 1).IsMain);
        }

        [Fact]
        public async Task SetMain_AlreadyMain_ChangesNothing()
        {
            var main = Seed(1, main: true, sort: 1);
            Seed(2, main: false, sort: 2);

            await _sut.SetMainAsync(ProductId, 1, Manager);

            Assert.True(main.IsMain);
            Mock.Get(main).Verify(m => m.Update(It.IsAny<IProductImageDomainFactory>()), Times.Never);
        }

        [Fact]
        public async Task SetMain_ImageOfAnotherProduct_Returns404()
        {
            var other = Seed(9, main: false, sort: 1);
            other.ProductId = 77;

            var ex = await Assert.ThrowsAsync<MonexUpException>(() => _sut.SetMainAsync(ProductId, 9, Manager));
            Assert.Equal(404, ex.StatusCode);
        }

        [Fact]
        public async Task SetMain_PlainMember_IsForbidden()
        {
            Seed(1, main: true, sort: 1);
            Seed(2, main: false, sort: 2);

            var ex = await Assert.ThrowsAsync<MonexUpException>(() => _sut.SetMainAsync(ProductId, 2, Member));

            Assert.Equal(403, ex.StatusCode);
            Assert.True(_store.Single(x => x.ImageId == 1).IsMain);
        }

        // ----- remoção -----

        [Fact]
        public async Task Delete_MainImage_PromotesTheNextBySortOrder()
        {
            Seed(1, main: true, sort: 1);
            Seed(2, main: false, sort: 7);
            var next = Seed(3, main: false, sort: 2);

            await _sut.DeleteAsync(ProductId, 1, Manager);

            Assert.Equal(2, _store.Count);
            Assert.True(next.IsMain);
            Assert.Single(_store.Where(x => x.IsMain));
            Assert.Contains("products/1.png", _s3.Deleted);
        }

        [Fact]
        public async Task Delete_MainImage_TieOnSortOrder_PromotesLowestImageId()
        {
            Seed(1, main: true, sort: 1);
            Seed(5, main: false, sort: 2);
            var lower = Seed(4, main: false, sort: 2);

            await _sut.DeleteAsync(ProductId, 1, Manager);

            Assert.True(lower.IsMain);
        }

        [Fact]
        public async Task Delete_NonMainImage_KeepsTheMain()
        {
            var main = Seed(1, main: true, sort: 1);
            Seed(2, main: false, sort: 2);

            await _sut.DeleteAsync(ProductId, 2, Manager);

            Assert.True(main.IsMain);
            Assert.Single(_store);
        }

        [Fact]
        public async Task Delete_LastImage_LeavesProductWithoutPhotos()
        {
            Seed(1, main: true, sort: 1);

            await _sut.DeleteAsync(ProductId, 1, Manager);

            Assert.Empty(_store);
            Assert.Contains("products/1.png", _s3.Deleted);
        }

        [Fact]
        public async Task Delete_FileRemovalFailure_IsLoggedAndDoesNotFail()
        {
            Seed(1, main: true, sort: 1);
            _s3.FailDelete = true;

            await _sut.DeleteAsync(ProductId, 1, Manager);

            Assert.Empty(_store);
            Assert.Contains("Warning", _logger.AllText);
        }

        [Fact]
        public async Task Delete_PlainMember_IsForbidden()
        {
            Seed(1, main: true, sort: 1);
            var ex = await Assert.ThrowsAsync<MonexUpException>(() => _sut.DeleteAsync(ProductId, 1, Member));
            Assert.Equal(403, ex.StatusCode);
            Assert.Single(_store);
        }

        [Fact]
        public async Task Delete_ImageOfAnotherProduct_Returns404()
        {
            var other = Seed(9, main: false, sort: 1);
            other.ProductId = 77;
            var ex = await Assert.ThrowsAsync<MonexUpException>(() => _sut.DeleteAsync(ProductId, 9, Manager));
            Assert.Equal(404, ex.StatusCode);
        }

        [Fact]
        public async Task Delete_ProductFromAnotherNetwork_IsForbiddenForTheManager()
        {
            _productNetwork = 2;
            Seed(1, main: true, sort: 1);
            var ex = await Assert.ThrowsAsync<MonexUpException>(() => _sut.DeleteAsync(ProductId, 1, Manager));
            Assert.Equal(403, ex.StatusCode);
        }

        /// <summary>S3 em memória: guarda chaves enviadas e removidas.</summary>
        private sealed class FakeS3 : IS3AppService
        {
            public int UploadCount { get; private set; }
            public string? LastUploadedKey { get; private set; }
            public string? LastSubFolder { get; private set; }
            public string? LastContentType { get; private set; }
            public List<string> Deleted { get; } = new();
            public bool FailUpload { get; set; }
            public bool FailDelete { get; set; }

            public Task<S3UploadResult> UploadAsync(Stream content, string fileName, string contentType,
                string? subFolder = null, CancellationToken cancellationToken = default)
            {
                if (FailUpload) throw new S3StorageException("indisponível");
                UploadCount++;
                LastSubFolder = subFolder;
                LastContentType = contentType;
                LastUploadedKey = $"{subFolder}/{Guid.NewGuid():N}{Path.GetExtension(fileName)}";
                return Task.FromResult(new S3UploadResult { Key = LastUploadedKey });
            }

            public Task<bool> ExistsAsync(string key, CancellationToken cancellationToken = default) => Task.FromResult(true);

            public Task DeleteAsync(string key, CancellationToken cancellationToken = default)
            {
                if (FailDelete) throw new S3StorageException("falhou");
                Deleted.Add(key);
                return Task.CompletedTask;
            }

            public Task<string> GetUrlAsync(string key, CancellationToken cancellationToken = default)
                => Task.FromResult("http://s3.test/" + key);
        }
    }
}
