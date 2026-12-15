using Core.Domain.Repository;
using DB.Infra.Context;
using MonexUp.Domain.Interfaces.Factory;
using MonexUp.Domain.Interfaces.Models;
using System.Collections.Generic;
using System.Linq;

namespace DB.Infra.Repository
{
    public class ProductImageRepository : IProductImageRepository<IProductImageModel, IProductImageDomainFactory>
    {
        private readonly MonexUpContext _context;

        public ProductImageRepository(MonexUpContext context)
        {
            _context = context;
        }

        private static IProductImageModel DbToModel(IProductImageDomainFactory factory, ProductImage row)
        {
            var md = factory.BuildProductImageModel();
            md.ImageId = row.ImageId;
            md.ProductId = row.ProductId;
            md.ImageKey = row.ImageKey;
            md.SortOrder = row.SortOrder;
            md.IsMain = row.IsMain;
            md.CreatedAt = row.CreatedAt;
            return md;
        }

        public IEnumerable<IProductImageModel> ListByProduct(long productId, IProductImageDomainFactory factory)
        {
            return _context.ProductImages.Where(x => x.ProductId == productId)
                .OrderBy(x => x.SortOrder).ThenBy(x => x.ImageId).ToList()
                .Select(x => DbToModel(factory, x)).ToList();
        }

        public IProductImageModel GetById(long id, IProductImageDomainFactory factory)
        {
            var row = _context.ProductImages.Find(id);
            return row == null ? null : DbToModel(factory, row);
        }

        public int CountByProduct(long productId) => _context.ProductImages.Count(x => x.ProductId == productId);

        public IProductImageModel Insert(IProductImageModel model, IProductImageDomainFactory factory)
        {
            var row = new ProductImage
            {
                ProductId = model.ProductId,
                ImageKey = model.ImageKey,
                SortOrder = model.SortOrder,
                IsMain = model.IsMain,
                CreatedAt = OrderRepository.DbNow()
            };
            _context.Add(row);
            _context.SaveChanges();
            model.ImageId = row.ImageId;
            model.CreatedAt = row.CreatedAt;
            return model;
        }

        public IProductImageModel Update(IProductImageModel model, IProductImageDomainFactory factory)
        {
            var row = _context.ProductImages.Find(model.ImageId);
            if (row == null)
                return null;
            row.SortOrder = model.SortOrder;
            row.IsMain = model.IsMain;
            _context.SaveChanges();
            return model;
        }

        public void Delete(long imageId)
        {
            var row = _context.ProductImages.Find(imageId);
            if (row == null)
                return;
            _context.ProductImages.Remove(row);
            _context.SaveChanges();
        }
    }
}
