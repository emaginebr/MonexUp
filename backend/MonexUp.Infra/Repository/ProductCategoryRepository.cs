using Core.Domain.Repository;
using DB.Infra.Context;
using Microsoft.EntityFrameworkCore;
using MonexUp.Domain.Exceptions;
using MonexUp.Domain.Interfaces.Factory;
using MonexUp.Domain.Interfaces.Models;
using Npgsql;
using System.Collections.Generic;
using System.Linq;

namespace DB.Infra.Repository
{
    public class ProductCategoryRepository : IProductCategoryRepository<IProductCategoryModel, IProductCategoryDomainFactory>
    {
        public const string DUPLICATE_NAME_MESSAGE = "Já existe uma categoria com este nome nesta rede";

        private readonly MonexUpContext _context;

        public ProductCategoryRepository(MonexUpContext context)
        {
            _context = context;
        }

        private static IProductCategoryModel DbToModel(IProductCategoryDomainFactory factory, ProductCategory row)
        {
            var md = factory.BuildProductCategoryModel();
            md.CategoryId = row.CategoryId;
            md.NetworkId = row.NetworkId;
            md.Name = row.Name;
            md.CreatedAt = row.CreatedAt;
            return md;
        }

        public IEnumerable<IProductCategoryModel> ListByNetwork(long networkId, IProductCategoryDomainFactory factory)
        {
            return _context.ProductCategories.Where(x => x.NetworkId == networkId)
                .OrderBy(x => x.Name).ToList()
                .Select(x => DbToModel(factory, x)).ToList();
        }

        public IProductCategoryModel GetById(long id, IProductCategoryDomainFactory factory)
        {
            var row = _context.ProductCategories.Find(id);
            return row == null ? null : DbToModel(factory, row);
        }

        public bool ExistsName(long networkId, string name, long excludeCategoryId)
        {
            var lower = (name ?? string.Empty).Trim().ToLowerInvariant();
            return _context.ProductCategories.Any(x => x.NetworkId == networkId
                && x.Name.ToLower() == lower && x.CategoryId != excludeCategoryId);
        }

        public IProductCategoryModel Insert(IProductCategoryModel model, IProductCategoryDomainFactory factory)
        {
            var row = new ProductCategory
            {
                NetworkId = model.NetworkId,
                Name = model.Name,
                CreatedAt = OrderRepository.DbNow()
            };
            _context.Add(row);
            Save(row);
            model.CategoryId = row.CategoryId;
            model.CreatedAt = row.CreatedAt;
            return model;
        }

        public IProductCategoryModel Update(IProductCategoryModel model, IProductCategoryDomainFactory factory)
        {
            var row = _context.ProductCategories.Find(model.CategoryId);
            if (row == null)
                return null;
            row.Name = model.Name;
            Save(row);
            return model;
        }

        public void Delete(long categoryId)
        {
            var row = _context.ProductCategories.Find(categoryId);
            if (row == null)
                return;
            _context.ProductCategories.Remove(row);
            _context.SaveChanges();
        }

        private void Save(ProductCategory row)
        {
            try
            {
                _context.SaveChanges();
            }
            catch (DbUpdateException ex) when (ex.InnerException is PostgresException pg && pg.SqlState == PostgresErrorCodes.UniqueViolation)
            {
                _context.Entry(row).State = EntityState.Detached;
                throw new ConflictException(DUPLICATE_NAME_MESSAGE);
            }
        }
    }
}
