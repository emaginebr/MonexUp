using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using MonexUp.API.Extensions;
using MonexUp.Domain.Interfaces.Services;
using MonexUp.DTO.Product;
using System.Threading;
using System.Threading.Tasks;

namespace MonexUp.API.Controllers
{
    /// <summary>
    /// Cadastro de produtos da rede. Leitura: membro ativo da rede ou admin. Escrita: gestor da rede (NetworkManager) ou admin.
    /// </summary>
    [Route("[controller]")]
    [ApiController]
    [Authorize]
    public class ProductController : ControllerBase
    {
        private readonly IProductService _productService;
        private readonly IProductImageService _imageService;
        private readonly IValidator<ProductInsertInfo> _insertValidator;
        private readonly IValidator<ProductUpdateInfo> _updateValidator;

        public ProductController(
            IProductService productService,
            IProductImageService imageService,
            IValidator<ProductInsertInfo> insertValidator,
            IValidator<ProductUpdateInfo> updateValidator)
        {
            _productService = productService;
            _imageService = imageService;
            _insertValidator = insertValidator;
            _updateValidator = updateValidator;
        }

        /// <summary>Lista paginada (20 por página). Membro comum só vê produtos ativos; o filtro de situação vale só para o gestor.</summary>
        [HttpGet("search")]
        [ProducesResponseType(typeof(ProductSearchResult), StatusCodes.Status200OK)]
        public async Task<IActionResult> Search([FromQuery] long networkId, [FromQuery] string keyword, [FromQuery] long? categoryId,
            [FromQuery] ProductStatusEnum? status, [FromQuery] int pageNum = 1, CancellationToken ct = default)
        {
            var session = HttpContext.GetUserSession();
            if (session == null) return Unauthorized();
            return Ok(await _productService.SearchAsync(networkId, keyword, categoryId, status, pageNum, session.UserId, ct));
        }

        [HttpGet("{productId:long}")]
        [ProducesResponseType(typeof(ProductInfo), StatusCodes.Status200OK)]
        public async Task<IActionResult> Get(long productId, CancellationToken ct)
        {
            var session = HttpContext.GetUserSession();
            if (session == null) return Unauthorized();
            return Ok(await _productService.GetAsync(productId, session.UserId, ct));
        }

        [HttpPost("insert")]
        [ProducesResponseType(typeof(ProductInfo), StatusCodes.Status201Created)]
        public async Task<IActionResult> Insert([FromBody] ProductInsertInfo info, CancellationToken ct)
        {
            var session = HttpContext.GetUserSession();
            if (session == null) return Unauthorized();
            await _insertValidator.ValidateAndThrowMonexUpAsync(info);
            var created = await _productService.InsertAsync(info, session.UserId, ct);
            return StatusCode(StatusCodes.Status201Created, created);
        }

        [HttpPut("update")]
        [ProducesResponseType(typeof(ProductInfo), StatusCodes.Status200OK)]
        public async Task<IActionResult> Update([FromBody] ProductUpdateInfo info, CancellationToken ct)
        {
            var session = HttpContext.GetUserSession();
            if (session == null) return Unauthorized();
            await _updateValidator.ValidateAndThrowMonexUpAsync(info);
            return Ok(await _productService.UpdateAsync(info, session.UserId, ct));
        }

        /// <summary>Exclui o produto sem cobranças (409 se tiver cobranças: desative-o).</summary>
        [HttpDelete("{productId:long}")]
        public async Task<IActionResult> Delete(long productId, CancellationToken ct)
        {
            var session = HttpContext.GetUserSession();
            if (session == null) return Unauthorized();
            await _productService.DeleteAsync(productId, session.UserId, ct);
            return NoContent();
        }

        /// <summary>Envia uma foto (multipart, campo <c>file</c>; JPG/PNG/WEBP até 5 MB; até 10 por produto).</summary>
        [HttpPost("{productId:long}/images")]
        [RequestSizeLimit(6 * 1024 * 1024)]
        [ProducesResponseType(typeof(ProductImageInfo), StatusCodes.Status201Created)]
        public async Task<IActionResult> UploadImage(long productId, IFormFile file, CancellationToken ct)
        {
            var session = HttpContext.GetUserSession();
            if (session == null) return Unauthorized();
            if (file == null || file.Length == 0)
                return BadRequest(new { sucesso = false, mensagem = "Nenhum arquivo enviado." });

            await using var stream = file.OpenReadStream();
            var image = await _imageService.UploadAsync(productId, session.UserId, stream, file.FileName,
                file.ContentType, file.Length, ct);
            return StatusCode(StatusCodes.Status201Created, image);
        }

        [HttpDelete("{productId:long}/images/{imageId:long}")]
        public async Task<IActionResult> DeleteImage(long productId, long imageId, CancellationToken ct)
        {
            var session = HttpContext.GetUserSession();
            if (session == null) return Unauthorized();
            await _imageService.DeleteAsync(productId, imageId, session.UserId, ct);
            return NoContent();
        }

        [HttpPost("{productId:long}/images/{imageId:long}/main")]
        public async Task<IActionResult> SetMainImage(long productId, long imageId, CancellationToken ct)
        {
            var session = HttpContext.GetUserSession();
            if (session == null) return Unauthorized();
            await _imageService.SetMainAsync(productId, imageId, session.UserId, ct);
            return NoContent();
        }
    }
}
