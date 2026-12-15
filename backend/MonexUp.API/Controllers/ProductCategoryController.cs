using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using MonexUp.API.Extensions;
using MonexUp.Domain.Interfaces.Services;
using MonexUp.DTO.Product;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace MonexUp.API.Controllers
{
    /// <summary>Categorias de produtos da rede. Leitura: membro ativo ou admin. Escrita: gestor da rede ou admin.</summary>
    [Route("[controller]")]
    [ApiController]
    [Authorize]
    public class ProductCategoryController : ControllerBase
    {
        private readonly IProductCategoryService _categoryService;
        private readonly IValidator<ProductCategoryInsertInfo> _insertValidator;
        private readonly IValidator<ProductCategoryUpdateInfo> _updateValidator;

        public ProductCategoryController(
            IProductCategoryService categoryService,
            IValidator<ProductCategoryInsertInfo> insertValidator,
            IValidator<ProductCategoryUpdateInfo> updateValidator)
        {
            _categoryService = categoryService;
            _insertValidator = insertValidator;
            _updateValidator = updateValidator;
        }

        [HttpGet("list")]
        [ProducesResponseType(typeof(IList<ProductCategoryInfo>), StatusCodes.Status200OK)]
        public async Task<IActionResult> List([FromQuery] long networkId)
        {
            var session = HttpContext.GetUserSession();
            if (session == null) return Unauthorized();
            return Ok(await _categoryService.ListAsync(networkId, session.UserId));
        }

        [HttpPost("insert")]
        [ProducesResponseType(typeof(ProductCategoryInfo), StatusCodes.Status201Created)]
        public async Task<IActionResult> Insert([FromBody] ProductCategoryInsertInfo info)
        {
            var session = HttpContext.GetUserSession();
            if (session == null) return Unauthorized();
            await _insertValidator.ValidateAndThrowMonexUpAsync(info);
            var created = await _categoryService.InsertAsync(info, session.UserId);
            return StatusCode(StatusCodes.Status201Created, created);
        }

        [HttpPut("update")]
        [ProducesResponseType(typeof(ProductCategoryInfo), StatusCodes.Status200OK)]
        public async Task<IActionResult> Update([FromBody] ProductCategoryUpdateInfo info)
        {
            var session = HttpContext.GetUserSession();
            if (session == null) return Unauthorized();
            await _updateValidator.ValidateAndThrowMonexUpAsync(info);
            return Ok(await _categoryService.UpdateAsync(info, session.UserId));
        }

        /// <summary>Exclui a categoria (409 se ainda tiver produtos).</summary>
        [HttpDelete("{categoryId:long}")]
        public async Task<IActionResult> Delete(long categoryId)
        {
            var session = HttpContext.GetUserSession();
            if (session == null) return Unauthorized();
            await _categoryService.DeleteAsync(categoryId, session.UserId);
            return NoContent();
        }
    }
}
