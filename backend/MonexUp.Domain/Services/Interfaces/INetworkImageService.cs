using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace MonexUp.Domain.Interfaces.Services
{
    public interface INetworkImageService
    {
        /// <summary>
        /// Valida e grava a imagem da rede (somente gestor da rede ou admin). Guarda a chave relativa
        /// em Network.Image e devolve a URL pública. Lança MonexUpException (400/403/503).
        /// </summary>
        Task<string> UploadAsync(long networkId, long userId, Stream content, string fileName,
            string contentType, long length, CancellationToken cancellationToken = default);
    }
}
