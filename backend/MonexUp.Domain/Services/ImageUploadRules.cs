using System.IO;
using System.Linq;
using MonexUp.Domain.Exceptions;

namespace MonexUp.Domain.Impl.Services
{
    /// <summary>Regras de arquivo de imagem enviado (rede e produto): até 5 MB, JPG/PNG/WEBP.</summary>
    public static class ImageUploadRules
    {
        public const long MAX_SIZE = 5 * 1024 * 1024;
        public const string STORAGE_UNAVAILABLE = "Armazenamento de arquivos indisponível.";

        private static readonly string[] ALLOWED_TYPES = { "image/jpeg", "image/png", "image/webp" };
        private static readonly string[] ALLOWED_EXTENSIONS = { ".jpg", ".jpeg", ".png", ".webp" };

        /// <summary>Valida tamanho, tipo e extensão (ValidationException 400) e devolve o content-type normalizado.</summary>
        public static string Validate(Stream content, string fileName, string contentType, long length)
        {
            if (content == null || length <= 0)
                throw new ValidationException("Nenhum arquivo enviado.");
            if (length > MAX_SIZE)
                throw new ValidationException("A imagem deve ter até 5 MB.");

            var type = (contentType ?? string.Empty).Trim().ToLowerInvariant();
            var extension = Path.GetExtension(fileName ?? string.Empty).ToLowerInvariant();
            if (!ALLOWED_TYPES.Contains(type) || !ALLOWED_EXTENSIONS.Contains(extension))
                throw new ValidationException("Formato de imagem não permitido. Use JPG, PNG ou WEBP.");
            return type;
        }

        public static MonexUpException StorageUnavailable() => new MonexUpException(503, STORAGE_UNAVAILABLE);
    }
}
