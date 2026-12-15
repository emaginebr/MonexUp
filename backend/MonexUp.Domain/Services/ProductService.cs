using Microsoft.Extensions.Logging;
using MonexUp.Domain.Exceptions;
using MonexUp.Domain.Interfaces.Factory;
using MonexUp.Domain.Interfaces.Models;
using MonexUp.Domain.Interfaces.Services;
using MonexUp.DTO.Product;
using MonexUp.DTO.Storage;
using MonexUp.Infra.Interfaces.AppServices;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace MonexUp.Domain.Impl.Services
{
    public class ProductService : IProductService
    {
        public const string FORBIDDEN_WRITE = "Você não tem permissão para gerenciar os produtos desta rede.";
        public const string FORBIDDEN_READ = "Você não tem acesso aos produtos desta rede.";
        public const string NOT_FOUND = "Produto não encontrado.";
        public const string DUPLICATE_CODE = "Já existe um produto com este código nesta rede";
        public const string HAS_CHARGES = "Produto com cobranças não pode ser excluído; desative-o.";

        private readonly IProductDomainFactory _productFactory;
        private readonly IProductCategoryDomainFactory _categoryFactory;
        private readonly IProductImageDomainFactory _imageFactory;
        private readonly INetworkDomainFactory _networkFactory;
        private readonly IUserNetworkDomainFactory _userNetworkFactory;
        private readonly IUserService _userService;
        private readonly IS3AppService _s3;
        private readonly ILogger<ProductService> _logger;

        public ProductService(
            IProductDomainFactory productFactory,
            IProductCategoryDomainFactory categoryFactory,
            IProductImageDomainFactory imageFactory,
            INetworkDomainFactory networkFactory,
            IUserNetworkDomainFactory userNetworkFactory,
            IUserService userService,
            IS3AppService s3,
            ILogger<ProductService> logger)
        {
            _productFactory = productFactory;
            _categoryFactory = categoryFactory;
            _imageFactory = imageFactory;
            _networkFactory = networkFactory;
            _userNetworkFactory = userNetworkFactory;
            _userService = userService;
            _s3 = s3;
            _logger = logger;
        }

        public async Task<ProductSearchResult> SearchAsync(long networkId, string keyword, long? categoryId, ProductStatusEnum? status, int pageNum, long userId, CancellationToken cancellationToken = default)
        {
            await NetworkAccess.EnsureReaderAsync(_userNetworkFactory, _userService, networkId, userId, FORBIDDEN_READ);
            var manager = await NetworkAccess.IsManagerAsync(_userNetworkFactory, _userService, networkId, userId);
            // Membro comum só vê produtos ativos; o filtro de situação só vale para o gestor.
            var effectiveStatus = manager ? status : ProductStatusEnum.Active;
            if (pageNum < 1) pageNum = 1;

            var models = _productFactory.BuildProductModel()
                .Search(networkId, keyword, categoryId, effectiveStatus, pageNum, out var pageCount, _productFactory).ToList();
            var result = new ProductSearchResult { PageNum = pageNum, PageCount = pageCount };
            foreach (var model in models)
                result.Items.Add(await ToInfoAsync(model, manager, cancellationToken));
            return result;
        }

        public async Task<ProductInfo> GetAsync(long productId, long userId, CancellationToken cancellationToken = default)
        {
            var product = Load(productId);
            await NetworkAccess.EnsureReaderAsync(_userNetworkFactory, _userService, product.NetworkId, userId, FORBIDDEN_READ);
            var manager = await NetworkAccess.IsManagerAsync(_userNetworkFactory, _userService, product.NetworkId, userId);
            if (!manager && product.Status != ProductStatusEnum.Active)
                throw new MonexUpException(404, NOT_FOUND);
            return await ToInfoAsync(product, manager, cancellationToken);
        }

        public async Task<ProductInfo> InsertAsync(ProductInsertInfo info, long userId, CancellationToken cancellationToken = default)
        {
            if (info == null)
                throw new ValidationException("Requisição inválida.");
            if (_networkFactory.BuildNetworkModel().GetById(info.NetworkId, _networkFactory) == null)
                throw new MonexUpException(404, "Rede não encontrada.");
            await NetworkAccess.EnsureManagerAsync(_userNetworkFactory, _userService, info.NetworkId, userId, FORBIDDEN_WRITE);

            var model = _productFactory.BuildProductModel();
            model.NetworkId = info.NetworkId;
            Apply(model, info);
            EnsureCategory(model);
            if (model.ExistsCode(model.NetworkId, model.Code, 0, _productFactory))
                throw new ConflictException(DUPLICATE_CODE);

            var saved = model.Insert(_productFactory);
            return await ToInfoAsync(saved, true, cancellationToken);
        }

        public async Task<ProductInfo> UpdateAsync(ProductUpdateInfo info, long userId, CancellationToken cancellationToken = default)
        {
            if (info == null)
                throw new ValidationException("Requisição inválida.");
            var model = Load(info.ProductId);
            await NetworkAccess.EnsureManagerAsync(_userNetworkFactory, _userService, model.NetworkId, userId, FORBIDDEN_WRITE);

            // A rede do produto não muda: vale a do cadastro, nunca a do corpo.
            Apply(model, info);
            EnsureCategory(model);
            if (model.ExistsCode(model.NetworkId, model.Code, model.ProductId, _productFactory))
                throw new ConflictException(DUPLICATE_CODE);

            var saved = model.Update(_productFactory);
            return await ToInfoAsync(saved, true, cancellationToken);
        }

        public async Task DeleteAsync(long productId, long userId, CancellationToken cancellationToken = default)
        {
            var product = Load(productId);
            await NetworkAccess.EnsureManagerAsync(_userNetworkFactory, _userService, product.NetworkId, userId, FORBIDDEN_WRITE);
            if (product.HasCharges(_productFactory))
                throw new ConflictException(HAS_CHARGES);

            var images = _imageFactory.BuildProductImageModel().ListByProduct(productId, _imageFactory);
            product.Delete(_productFactory);

            foreach (var image in images)
            {
                try
                {
                    await _s3.DeleteAsync(image.ImageKey, cancellationToken);
                }
                catch (Exception ex) when (ex is S3StorageException or ArgumentException)
                {
                    _logger.LogWarning(ex, "Não foi possível apagar a foto {ImageId} do produto {ProductId} ({Key})", image.ImageId, productId, image.ImageKey);
                }
            }
        }

        public async Task<ProductPresentationInfo> GetPresentationAsync(long productId, CancellationToken cancellationToken = default)
        {
            var product = _productFactory.BuildProductModel().GetById(productId, _productFactory);
            if (product == null)
                return null;
            var images = _imageFactory.BuildProductImageModel().ListByProduct(productId, _imageFactory);
            var main = images.FirstOrDefault(x => x.IsMain) ?? images.FirstOrDefault();
            return new ProductPresentationInfo
            {
                Description = product.Description,
                MainImageUrl = main == null ? null : await TryUrlAsync(main.ImageKey, productId, cancellationToken)
            };
        }

        private IProductModel Load(long productId)
        {
            var product = _productFactory.BuildProductModel().GetById(productId, _productFactory);
            if (product == null)
                throw new MonexUpException(404, NOT_FOUND);
            return product;
        }

        private static void Apply(IProductModel model, ProductInsertInfo info)
        {
            model.CategoryId = info.CategoryId.HasValue && info.CategoryId.Value > 0 ? info.CategoryId : null;
            model.Code = info.Code.Trim();
            model.Name = info.Name.Trim();
            model.Description = string.IsNullOrWhiteSpace(info.Description) ? null : info.Description.Trim();
            model.PriceType = info.PriceType;
            model.Price = info.PriceType == ProductPriceTypeEnum.Fixed && info.Price.HasValue ? decimal.Round(info.Price.Value, 2) : (decimal?)null;
            model.DeliveryPrice = decimal.Round(info.DeliveryPrice, 2);
            model.CommissionType = info.CommissionType;
            model.CommissionValue = info.CommissionType.HasValue && info.CommissionValue.HasValue ? decimal.Round(info.CommissionValue.Value, 2) : (decimal?)null;
            model.ProductType = info.ProductType;
            model.Frequency = info.ProductType == ProductTypeEnum.Purchase ? 0 : info.Frequency;
            model.IsDonation = info.IsDonation;
            model.Status = info.Status;
        }

        private void EnsureCategory(IProductModel model)
        {
            if (!model.CategoryId.HasValue)
                return;
            var category = _categoryFactory.BuildProductCategoryModel().GetById(model.CategoryId.Value, _categoryFactory);
            if (category == null || category.NetworkId != model.NetworkId)
                throw new ValidationException("Categoria inválida para esta rede.");
        }

        private async Task<ProductInfo> ToInfoAsync(IProductModel model, bool includeHasCharges, CancellationToken cancellationToken)
        {
            var info = new ProductInfo
            {
                ProductId = model.ProductId,
                NetworkId = model.NetworkId,
                CategoryId = model.CategoryId,
                Code = model.Code,
                Name = model.Name,
                Description = model.Description,
                PriceType = model.PriceType,
                Price = model.Price,
                DeliveryPrice = model.DeliveryPrice,
                CommissionType = model.CommissionType,
                CommissionValue = model.CommissionValue,
                ProductType = model.ProductType,
                Frequency = model.Frequency,
                IsDonation = model.IsDonation,
                Status = model.Status,
                HasCharges = includeHasCharges && model.HasCharges(_productFactory)
            };
            if (model.CategoryId.HasValue)
                info.CategoryName = _categoryFactory.BuildProductCategoryModel().GetById(model.CategoryId.Value, _categoryFactory)?.Name;

            var images = _imageFactory.BuildProductImageModel().ListByProduct(model.ProductId, _imageFactory);
            foreach (var image in images)
            {
                var url = await TryUrlAsync(image.ImageKey, model.ProductId, cancellationToken);
                info.Images.Add(new ProductImageInfo { ImageId = image.ImageId, Url = url, IsMain = image.IsMain, SortOrder = image.SortOrder });
                if (image.IsMain)
                    info.MainImageUrl = url;
            }
            return info;
        }

        private async Task<string> TryUrlAsync(string key, long productId, CancellationToken cancellationToken)
        {
            try
            {
                return await _s3.GetUrlAsync(key, cancellationToken);
            }
            catch (Exception ex) when (ex is S3StorageException or ArgumentException)
            {
                _logger.LogWarning(ex, "Não foi possível montar a URL da foto do produto {ProductId} ({Key})", productId, key);
                return null;
            }
        }
    }
}
