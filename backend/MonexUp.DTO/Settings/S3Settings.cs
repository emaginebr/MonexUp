using System;
using System.Collections.Generic;
using System.Linq;

namespace MonexUp.DTO.Settings
{
    /// <summary>
    /// Configuração do armazenamento S3/compatível (skill dotnet-s3).
    /// AccessKey/SecretKey são secrets: vêm só de variáveis de ambiente (.env), nunca do Git.
    /// </summary>
    public class S3Settings
    {
        public const string SECTION = "S3";

        /// <summary>Endpoint do serviço S3/compatível (Spaces, MinIO...).</summary>
        public string ServiceUrl { get; set; } = string.Empty;
        /// <summary>Região de assinatura (us-east-1, nyc3...).</summary>
        public string Region { get; set; } = "us-east-1";
        public string BucketName { get; set; } = string.Empty;
        /// <summary>Pasta (prefixo) do projeto dentro do bucket. Todo objeto fica abaixo dela.</summary>
        public string Folder { get; set; } = string.Empty;
        /// <summary>true para MinIO (http://host/bucket/chave).</summary>
        public bool ForcePathStyle { get; set; }
        /// <summary>Base pública (CDN/domínio/bucket público). Vazio = URLs pré-assinadas.</summary>
        public string PublicUrl { get; set; } = string.Empty;
        /// <summary>Grava com ACL public-read (Spaces). No MinIO a leitura anônima vem de policy.</summary>
        public bool PublicRead { get; set; }
        public int PresignedUrlExpirationMinutes { get; set; } = 60;
        public int TimeoutSeconds { get; set; } = 100;

        /// <summary>SECRET (MONEXUP_S3_ACCESS_KEY).</summary>
        public string AccessKey { get; set; } = string.Empty;
        /// <summary>SECRET (MONEXUP_S3_SECRET_KEY).</summary>
        public string SecretKey { get; set; } = string.Empty;

        public string NormalizedFolder => (Folder ?? string.Empty).Replace('\\', '/').Trim().Trim('/');

        public IEnumerable<string> Validate()
        {
            if (!Uri.TryCreate(ServiceUrl, UriKind.Absolute, out var uri) || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
                yield return "S3:ServiceUrl é obrigatório e deve ser uma URL http(s) absoluta.";
            if (string.IsNullOrWhiteSpace(BucketName))
                yield return "S3:BucketName é obrigatório.";
            if (NormalizedFolder.Split('/').Any(s => s is "." or ".."))
                yield return "S3:Folder não pode conter '.' ou '..'.";
            if (!string.IsNullOrWhiteSpace(PublicUrl) && !Uri.TryCreate(PublicUrl, UriKind.Absolute, out _))
                yield return "S3:PublicUrl deve ser uma URL absoluta.";
            if (string.IsNullOrWhiteSpace(AccessKey))
                yield return "S3:AccessKey é obrigatório (defina MONEXUP_S3_ACCESS_KEY no arquivo .env).";
            if (string.IsNullOrWhiteSpace(SecretKey))
                yield return "S3:SecretKey é obrigatório (defina MONEXUP_S3_SECRET_KEY no arquivo .env).";
            if (PresignedUrlExpirationMinutes is < 1 or > 10080)
                yield return "S3:PresignedUrlExpirationMinutes deve estar entre 1 e 10080 (7 dias).";
        }
    }
}
