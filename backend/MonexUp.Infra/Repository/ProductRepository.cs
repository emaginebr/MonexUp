using Core.Domain.Repository;
using DB.Infra.Context;
using Microsoft.EntityFrameworkCore;
using MonexUp.Domain.Exceptions;
using MonexUp.Domain.Interfaces.Factory;
using MonexUp.Domain.Interfaces.Models;
using MonexUp.DTO.Product;
using Npgsql;
using System;
using System.Collections.Generic;
using System.Linq;

namespace DB.Infra.Repository
{
    public class ProductRepository : IProductRepository<IProductModel, IProductDomainFactory>
    {
        public const int PAGE_SIZE = 20;
        public const string DUPLICATE_CODE_MESSAGE = "Já existe um produto com este código nesta rede";

        private readonly MonexUpContext _context;

        public ProductRepository(MonexUpContext context)
        {
            _context = context;
        }

        private static IProductModel DbToModel(IProductDomainFactory factory, Product row)
        {
            var md = factory.BuildProductModel();
            md.ProductId = row.ProductId;
            md.NetworkId = row.NetworkId;
            md.CategoryId = row.CategoryId;
            md.Code = row.Code;
            md.Name = row.Name;
            md.Description = row.Description;
            md.PriceType = (ProductPriceTypeEnum)row.PriceType;
            md.Price = row.Price;
            md.DeliveryPrice = row.DeliveryPrice;
            md.CommissionType = row.CommissionType.HasValue ? (ProductCommissionTypeEnum)row.CommissionType.Value : (ProductCommissionTypeEnum?)null;
            md.CommissionValue = row.CommissionValue;
            md.ProductType = (ProductTypeEnum)row.ProductType;
            md.Frequency = row.Frequency;
            md.IsDonation = row.IsDonation;
            md.Status = (ProductStatusEnum)row.Status;
            md.CreatedAt = row.CreatedAt;
            md.UpdatedAt = row.UpdatedAt;
            return md;
        }

        private static void ModelToDb(IProductModel md, Product row)
        {
            row.NetworkId = md.NetworkId;
            row.CategoryId = md.CategoryId;
            row.Code = md.Code;
            row.Name = md.Name;
            row.Description = md.Description;
            row.PriceType = (int)md.PriceType;
            row.Price = md.Price;
            row.DeliveryPrice = md.DeliveryPrice;
            row.CommissionType = md.CommissionType.HasValue ? (int)md.CommissionType.Value : (int?)null;
            row.CommissionValue = md.CommissionValue;
            row.ProductType = (int)md.ProductType;
            row.Frequency = md.Frequency;
            row.IsDonation = md.IsDonation;
            row.Status = (int)md.Status;
        }

        public IEnumerable<IProductModel> Search(long networkId, string keyword, long? categoryId, int status, int pageNum, out int pageCount, IProductDomainFactory factory)
        {
            var q = _context.Products.Where(x => x.NetworkId == networkId);
            if (!string.IsNullOrWhiteSpace(keyword))
            {
                var like = "%" + EscapeLike(keyword.Trim().ToLowerInvariant()) + "%";
                q = q.Where(x => EF.Functions.Like(x.Code.ToLower(), like) || EF.Functions.Like(x.Name.ToLower(), like));
            }
            if (categoryId.HasValue && categoryId.Value > 0)
                q = q.Where(x => x.CategoryId == categoryId.Value);
            if (status > 0)
                q = q.Where(x => x.Status == status);

            pageCount = (int)Math.Ceiling((double)q.Count() / PAGE_SIZE);
            if (pageNum < 1) pageNum = 1;
            var rows = q.OrderBy(x => x.Name).ThenBy(x => x.ProductId)
                .Skip((pageNum - 1) * PAGE_SIZE).Take(PAGE_SIZE).ToList();
            return rows.Select(x => DbToModel(factory, x)).ToList();
        }

        private static string EscapeLike(string value) =>
            value.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");

        public IProductModel GetById(long id, IProductDomainFactory factory)
        {
            var row = _context.Products.Find(id);
            return row == null ? null : DbToModel(factory, row);
        }

        public bool ExistsCode(long networkId, string code, long excludeProductId)
        {
            var lower = (code ?? string.Empty).Trim().ToLowerInvariant();
            return _context.Products.Any(x => x.NetworkId == networkId
                && x.Code.ToLower() == lower && x.ProductId != excludeProductId);
        }

        public bool HasCharges(long productId) => _context.Orders.Any(x => x.ProductId == productId);

        public int CountByCategory(long categoryId) => _context.Products.Count(x => x.CategoryId == categoryId);

        public IProductModel Insert(IProductModel model, IProductDomainFactory factory)
        {
            var row = new Product();
            ModelToDb(model, row);
            row.CreatedAt = OrderRepository.DbNow();
            row.UpdatedAt = row.CreatedAt;
            _context.Add(row);
            Save(row);
            model.ProductId = row.ProductId;
            model.CreatedAt = row.CreatedAt;
            model.UpdatedAt = row.UpdatedAt;
            return model;
        }

        public IProductModel Update(IProductModel model, IProductDomainFactory factory)
        {
            var row = _context.Products.Find(model.ProductId);
            if (row == null)
                return null;
            ModelToDb(model, row);
            row.UpdatedAt = OrderRepository.DbNow();
            Save(row);
            model.CreatedAt = row.CreatedAt;
            model.UpdatedAt = row.UpdatedAt;
            return model;
        }

        public void Delete(long productId)
        {
            var row = _context.Products.Find(productId);
            if (row == null)
                return;
            _context.Products.Remove(row);
            _context.SaveChanges();
        }

        private void Save(Product row)
        {
            try
            {
                _context.SaveChanges();
            }
            catch (DbUpdateException ex) when (ex.InnerException is PostgresException pg && pg.SqlState == PostgresErrorCodes.UniqueViolation)
            {
                _context.Entry(row).State = EntityState.Detached;
                throw new ConflictException(DUPLICATE_CODE_MESSAGE);
            }
        }
    }
}
