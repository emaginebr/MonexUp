using Microsoft.Extensions.Logging;
using MonexUp.Domain.Exceptions;
using MonexUp.Domain.Interfaces.Factory;
using MonexUp.Domain.Interfaces.Models;
using MonexUp.Domain.Interfaces.Services;
using MonexUp.DTO.Product;
using MonexUp.DTO.Storage;
using MonexUp.Infra.Interfaces.AppServices;
using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace MonexUp.Domain.Impl.Services
{
    public class ProductImageService : IProductImageService
    {
        public const string SUB_FOLDER = "products";
        public const int MAX_IMAGES = 10;
        public const string TOO_MANY = "O produto já tem 10 fotos.";

        private readonly IProductDomainFactory _productFactory;
        private readonly IProductImageDomainFactory _imageFactory;
        private readonly IUserNetworkDomainFactory _userNetworkFactory;
        private readonly IUserService _userService;
        private readonly IS3AppService _s3;
        private readonly ILogger<ProductImageService> _logger;

        public ProductImageService(
            IProductDomainFactory productFactory,
            IProductImageDomainFactory imageFactory,
            IUserNetworkDomainFactory userNetworkFactory,
            IUserService userService,
            IS3AppService s3,
            ILogger<ProductImageService> logger)
        {
            _productFactory = productFactory;
            _imageFactory = imageFactory;
            _userNetworkFactory = userNetworkFactory;
            _userService = userService;
            _s3 = s3;
            _logger = logger;
        }

        public async Task<ProductImageInfo> UploadAsync(long productId, long userId, Stream content, string fileName,
            string contentType, long length, CancellationToken cancellationToken = default)
        {
            var type = ImageUploadRules.Validate(content, fileName, contentType, length);
            var product = await LoadForWriteAsync(productId, userId);

            var existing = _imageFactory.BuildProductImageModel().ListByProduct(productId, _imageFactory);
            if (existing.Count >= MAX_IMAGES)
                throw new ValidationException(TOO_MANY);

            S3UploadResult upload;
            try
            {
                upload = await _s3.UploadAsync(content, fileName, type, SUB_FOLDER, cancellationToken);
            }
            catch (S3StorageException ex)
            {
                _logger.LogError(ex, "Falha ao gravar a foto do produto {ProductId} no armazenamento", productId);
                throw ImageUploadRules.StorageUnavailable();
            }

            var model = _imageFactory.BuildProductImageModel();
            model.ProductId = product.ProductId;
            model.ImageKey = upload.Key;
            model.SortOrder = existing.Count == 0 ? 1 : existing.Max(x => x.SortOrder) + 1;
            model.IsMain = existing.Count == 0;
            IProductImageModel saved;
            try
            {
                saved = model.Insert(_imageFactory);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Falha ao gravar a foto do produto {ProductId}; removendo o arquivo enviado ({Key})", productId, upload.Key);
                await TryDeleteFileAsync(upload.Key, productId, cancellationToken);
                throw;
            }

            string url;
            try
            {
                url = await _s3.GetUrlAsync(saved.ImageKey, cancellationToken);
            }
            catch (S3StorageException ex)
            {
                _logger.LogError(ex, "Falha ao montar a URL da foto do produto {ProductId}", productId);
                throw ImageUploadRules.StorageUnavailable();
            }

            return new ProductImageInfo { ImageId = saved.ImageId, Url = url, IsMain = saved.IsMain, SortOrder = saved.SortOrder };
        }

        public async Task DeleteAsync(long productId, long imageId, long userId, CancellationToken cancellationToken = default)
        {
            await LoadForWriteAsync(productId, userId);
            var image = LoadImage(productId, imageId);
            image.Delete(_imageFactory);

            if (image.IsMain)
            {
                var next = _imageFactory.BuildProductImageModel().ListByProduct(productId, _imageFactory)
                    .OrderBy(x => x.SortOrder).ThenBy(x => x.ImageId).FirstOrDefault();
                if (next != null)
                {
                    next.IsMain = true;
                    next.Update(_imageFactory);
                }
            }

            await TryDeleteFileAsync(image.ImageKey, productId, cancellationToken);
        }

        public async Task SetMainAsync(long productId, long imageId, long userId, CancellationToken cancellationToken = default)
        {
            await LoadForWriteAsync(productId, userId);
            var target = LoadImage(productId, imageId);
            foreach (var image in _imageFactory.BuildProductImageModel().ListByProduct(productId, _imageFactory))
            {
                var shouldBeMain = image.ImageId == target.ImageId;
                if (image.IsMain == shouldBeMain)
                    continue;
                image.IsMain = shouldBeMain;
                image.Update(_imageFactory);
            }
        }

        private async Task<IProductModel> LoadForWriteAsync(long productId, long userId)
        {
            var product = _productFactory.BuildProductModel().GetById(productId, _productFactory);
            if (product == null)
                throw new MonexUpException(404, ProductService.NOT_FOUND);
            await NetworkAccess.EnsureManagerAsync(_userNetworkFactory, _userService, product.NetworkId, userId,
                "Você não tem permissão para alterar as fotos deste produto.");
            return product;
        }

        private IProductImageModel LoadImage(long productId, long imageId)
        {
            var image = _imageFactory.BuildProductImageModel().GetById(imageId, _imageFactory);
            if (image == null || image.ProductId != productId)
                throw new MonexUpException(404, "Foto não encontrada.");
            return image;
        }

        private async Task TryDeleteFileAsync(string key, long productId, CancellationToken cancellationToken)
        {
            try
            {
                await _s3.DeleteAsync(key, cancellationToken);
            }
            catch (Exception ex) when (ex is S3StorageException or ArgumentException)
            {
                _logger.LogWarning(ex, "Não foi possível apagar a foto do produto {ProductId} ({Key})", productId, key);
            }
        }
    }
}
