using MonexUp.Domain.Exceptions;
using MonexUp.Domain.Interfaces.Factory;
using MonexUp.Domain.Interfaces.Models;
using MonexUp.Domain.Interfaces.Services;
using MonexUp.DTO.Product;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace MonexUp.Domain.Impl.Services
{
    public class ProductCategoryService : IProductCategoryService
    {
        public const string FORBIDDEN_WRITE = "Você não tem permissão para gerenciar as categorias desta rede.";
        public const string FORBIDDEN_READ = "Você não tem acesso às categorias desta rede.";
        public const string NOT_FOUND = "Categoria não encontrada.";
        public const string DUPLICATE_NAME = "Já existe uma categoria com este nome nesta rede";
        public const string HAS_PRODUCTS = "Mova ou remova os produtos desta categoria antes de excluí-la.";

        private readonly IProductCategoryDomainFactory _categoryFactory;
        private readonly IProductDomainFactory _productFactory;
        private readonly INetworkDomainFactory _networkFactory;
        private readonly IUserNetworkDomainFactory _userNetworkFactory;
        private readonly IUserService _userService;

        public ProductCategoryService(
            IProductCategoryDomainFactory categoryFactory,
            IProductDomainFactory productFactory,
            INetworkDomainFactory networkFactory,
            IUserNetworkDomainFactory userNetworkFactory,
            IUserService userService)
        {
            _categoryFactory = categoryFactory;
            _productFactory = productFactory;
            _networkFactory = networkFactory;
            _userNetworkFactory = userNetworkFactory;
            _userService = userService;
        }

        public async Task<IList<ProductCategoryInfo>> ListAsync(long networkId, long userId)
        {
            await NetworkAccess.EnsureReaderAsync(_userNetworkFactory, _userService, networkId, userId, FORBIDDEN_READ);
            return _categoryFactory.BuildProductCategoryModel().ListByNetwork(networkId, _categoryFactory)
                .Select(ToInfo).ToList();
        }

        public async Task<ProductCategoryInfo> InsertAsync(ProductCategoryInsertInfo info, long userId)
        {
            if (info == null)
                throw new ValidationException("Requisição inválida.");
            if (_networkFactory.BuildNetworkModel().GetById(info.NetworkId, _networkFactory) == null)
                throw new MonexUpException(404, "Rede não encontrada.");
            await NetworkAccess.EnsureManagerAsync(_userNetworkFactory, _userService, info.NetworkId, userId, FORBIDDEN_WRITE);

            var model = _categoryFactory.BuildProductCategoryModel();
            model.NetworkId = info.NetworkId;
            model.Name = info.Name.Trim();
            if (model.ExistsName(model.NetworkId, model.Name, 0, _categoryFactory))
                throw new ConflictException(DUPLICATE_NAME);
            return ToInfo(model.Insert(_categoryFactory));
        }

        public async Task<ProductCategoryInfo> UpdateAsync(ProductCategoryUpdateInfo info, long userId)
        {
            if (info == null)
                throw new ValidationException("Requisição inválida.");
            var model = Load(info.CategoryId);
            await NetworkAccess.EnsureManagerAsync(_userNetworkFactory, _userService, model.NetworkId, userId, FORBIDDEN_WRITE);

            model.Name = info.Name.Trim();
            if (model.ExistsName(model.NetworkId, model.Name, model.CategoryId, _categoryFactory))
                throw new ConflictException(DUPLICATE_NAME);
            return ToInfo(model.Update(_categoryFactory));
        }

        public async Task DeleteAsync(long categoryId, long userId)
        {
            var model = Load(categoryId);
            await NetworkAccess.EnsureManagerAsync(_userNetworkFactory, _userService, model.NetworkId, userId, FORBIDDEN_WRITE);
            if (CountProducts(categoryId) > 0)
                throw new ConflictException(HAS_PRODUCTS);
            model.Delete(_categoryFactory);
        }

        private IProductCategoryModel Load(long categoryId)
        {
            var model = _categoryFactory.BuildProductCategoryModel().GetById(categoryId, _categoryFactory);
            if (model == null)
                throw new MonexUpException(404, NOT_FOUND);
            return model;
        }

        private int CountProducts(long categoryId) => _productFactory.BuildProductModel().CountByCategory(categoryId, _productFactory);

        private ProductCategoryInfo ToInfo(IProductCategoryModel model) => new ProductCategoryInfo
        {
            CategoryId = model.CategoryId,
            NetworkId = model.NetworkId,
            Name = model.Name,
            ProductCount = CountProducts(model.CategoryId)
        };
    }
}
