using System.IO;
using System.Threading;
using System.Threading.Tasks;
using MonexUp.DTO.Storage;

namespace MonexUp.Infra.Interfaces.AppServices
{
    /// <summary>Toda key recebida/devolvida é relativa à pasta do projeto (S3:Folder).</summary>
    public interface IS3AppService
    {
        /// <summary>Grava com nome único ({guid}.{ext}) em {Folder}/{subFolder}/. Devolve a chave relativa.</summary>
        Task<S3UploadResult> UploadAsync(Stream content, string fileName, string contentType,
            string subFolder = null, CancellationToken cancellationToken = default);

        Task<bool> ExistsAsync(string key, CancellationToken cancellationToken = default);

        /// <summary>Idempotente: apagar chave inexistente não é erro.</summary>
        Task DeleteAsync(string key, CancellationToken cancellationToken = default);

        /// <summary>PublicUrl/{pasta}/{chave} se configurada (sem rede); senão URL pré-assinada (GET, local).</summary>
        Task<string> GetUrlAsync(string key, CancellationToken cancellationToken = default);
    }
}
