using MonexUp.API.Extensions;
using Core.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using MonexUp.Domain.Impl.Services;
using MonexUp.Domain.Interfaces.Factory;
using zTools.ACL.Interfaces;
using System.Threading.Tasks;

namespace MonexUp.API.Controllers
{
    [Route("[controller]")]
    [ApiController]
    public class ImageController : ControllerBase
    {
        private readonly INetworkDomainFactory _networkFactory;
        private readonly IFileClient _fileClient;

        private const string BucketName = "monexup";

        public ImageController(
            INetworkDomainFactory networkFactory,
            IFileClient fileClient
        )
        {
            _networkFactory = networkFactory;
            _fileClient = fileClient;
        }

        [Authorize]
        [HttpPost("uploadImageNetwork")]
        public async Task<IActionResult> UploadImageNetwork([FromForm] long networkId, IFormFile file)
        {
            if (file == null || file.Length == 0) return BadRequest("No file uploaded");

            var userSession = HttpContext.GetUserSession();
            if (userSession == null) return Unauthorized();

            var network = _networkFactory.BuildNetworkModel().GetById(networkId, _networkFactory);
            if (network == null) return BadRequest("Network not found");

            var fileName = $"network-{StringUtils.GenerateShortUniqueString()}.jpg";
            var formFile = new FormFileWrapper(file.OpenReadStream(), fileName, file.ContentType);
            await _fileClient.UploadFileAsync(BucketName, formFile);

            network.Image = fileName;
            network.Update(_networkFactory);

            return Ok(await _fileClient.GetFileUrlAsync(BucketName, fileName));
        }
    }
}
