using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using MonexUp.API.Extensions;
using MonexUp.Domain.Interfaces.Services;

namespace MonexUp.API.Controllers
{
    [Route("[controller]")]
    [ApiController]
    public class ImageController : ControllerBase
    {
        private readonly INetworkImageService _networkImageService;

        public ImageController(INetworkImageService networkImageService)
        {
            _networkImageService = networkImageService;
        }

        /// <summary>
        /// Envia a imagem da rede (JPG/PNG/WEBP, até 5 MB). Somente gestor da rede ou admin.
        /// Responde 200 com a URL pública, 400, 403 ou 503 (armazenamento indisponível).
        /// </summary>
        [Authorize]
        [HttpPost("uploadImageNetwork")]
        [RequestSizeLimit(6 * 1024 * 1024)]
        public async Task<IActionResult> UploadImageNetwork([FromForm] long networkId, IFormFile file, CancellationToken cancellationToken)
        {
            var userSession = HttpContext.GetUserSession();
            if (userSession == null) return Unauthorized();

            if (file == null || file.Length == 0)
                return BadRequest(new { sucesso = false, mensagem = "Nenhum arquivo enviado." });

            await using var stream = file.OpenReadStream();
            var url = await _networkImageService.UploadAsync(networkId, userSession.UserId, stream, file.FileName,
                file.ContentType, file.Length, cancellationToken);
            return Ok(url);
        }
    }
}
