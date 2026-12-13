using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using Amazon.Runtime;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Amazon.S3;
using Amazon.S3.Model;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MonexUp.DTO.Settings;
using MonexUp.DTO.Storage;
using MonexUp.Infra.Interfaces.AppServices;

namespace DB.Infra.AppServices
{
    public partial class S3AppService : IS3AppService
    {
        private readonly IAmazonS3 _s3;
        private readonly S3Settings _settings;
        private readonly ILogger<S3AppService> _logger;

        public S3AppService(IAmazonS3 s3, IOptions<S3Settings> settings, ILogger<S3AppService> logger)
        {
            _s3 = s3;
            _settings = settings.Value;
            _logger = logger;
        }

        public async Task<S3UploadResult> UploadAsync(Stream content, string fileName, string contentType,
            string subFolder = null, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(content);
            var key = NewKey(fileName, subFolder);
            var request = new PutObjectRequest
            {
                BucketName = _settings.BucketName,
                Key = ToFullKey(key),
                InputStream = content,
                AutoCloseStream = false,
                ContentType = string.IsNullOrWhiteSpace(contentType) ? "application/octet-stream" : contentType
            };
            if (_settings.PublicRead)
                request.CannedACL = S3CannedACL.PublicRead;

            var response = await ExecuteAsync(() => _s3.PutObjectAsync(request, cancellationToken), key);
            _logger.LogInformation("S3: arquivo {Key} gravado no bucket {Bucket}", request.Key, _settings.BucketName);

            return new S3UploadResult
            {
                Key = key,
                ContentType = request.ContentType,
                Size = content.CanSeek ? content.Length : 0,
                ETag = response.ETag
            };
        }

        public async Task<bool> ExistsAsync(string key, CancellationToken cancellationToken = default)
        {
            var fullKey = ToFullKey(NormalizeKey(key));
            try
            {
                await _s3.GetObjectMetadataAsync(_settings.BucketName, fullKey, cancellationToken);
                return true;
            }
            catch (AmazonS3Exception ex) when (ex.StatusCode == HttpStatusCode.NotFound)
            {
                return false;
            }
            catch (AmazonS3Exception ex)
            {
                throw Map(ex, key);
            }
        }

        public async Task DeleteAsync(string key, CancellationToken cancellationToken = default)
        {
            var fullKey = ToFullKey(NormalizeKey(key));
            await ExecuteAsync(() => _s3.DeleteObjectAsync(_settings.BucketName, fullKey, cancellationToken), key);
            _logger.LogInformation("S3: arquivo {Key} removido", fullKey);
        }

        public async Task<string> GetUrlAsync(string key, CancellationToken cancellationToken = default)
        {
            var fullKey = ToFullKey(NormalizeKey(key));
            if (!string.IsNullOrWhiteSpace(_settings.PublicUrl))
            {
                var escaped = string.Join('/', fullKey.Split('/').Select(Uri.EscapeDataString));
                return $"{_settings.PublicUrl.TrimEnd('/')}/{escaped}";
            }

            return await _s3.GetPreSignedURLAsync(new GetPreSignedUrlRequest
            {
                BucketName = _settings.BucketName,
                Key = fullKey,
                Verb = HttpVerb.GET,
                Protocol = _settings.ServiceUrl.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
                    ? Protocol.HTTP : Protocol.HTTPS,
                Expires = DateTime.UtcNow.AddMinutes(_settings.PresignedUrlExpirationMinutes)
            });
        }

        // ---------- chaves ----------

        /// <summary>Gera {subFolder}/{guid}.{ext}: o nome enviado pelo usuário nunca vira chave.</summary>
        private static string NewKey(string fileName, string subFolder)
        {
            var ext = Path.GetExtension(fileName ?? string.Empty).TrimStart('.').ToLowerInvariant();
            ext = SafeExtension().IsMatch(ext) ? "." + ext : string.Empty;
            var name = $"{Guid.NewGuid():N}{ext}";
            return string.IsNullOrWhiteSpace(subFolder) ? name : $"{NormalizeKey(subFolder)}/{name}";
        }

        /// <summary>Normaliza e rejeita qualquer tentativa de sair da pasta do projeto.</summary>
        private static string NormalizeKey(string key)
        {
            if (string.IsNullOrWhiteSpace(key))
                throw new ArgumentException("Chave do arquivo não informada.", nameof(key));

            var segments = key.Replace('\\', '/').Split('/', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (segments.Length == 0 || segments.Any(s => s is "." or ".." || s.Any(char.IsControl)))
                throw new ArgumentException($"Chave inválida: '{key}'.", nameof(key));
            return string.Join('/', segments);
        }

        private string ToFullKey(string relativeKey)
        {
            var folder = _settings.NormalizedFolder;
            return string.IsNullOrEmpty(folder) ? relativeKey : $"{folder}/{relativeKey}";
        }

        [GeneratedRegex("^[a-z0-9]{1,10}$")]
        private static partial Regex SafeExtension();

        // ---------- erros ----------

        private static async Task<T> ExecuteAsync<T>(Func<Task<T>> action, string key)
        {
            try
            {
                return await action();
            }
            catch (AmazonS3Exception ex)
            {
                throw Map(ex, key);
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or IOException or AmazonServiceException)
            {
                throw new S3StorageException($"S3 indisponível: {ex.Message}", inner: ex);
            }
        }

        private static S3StorageException Map(AmazonS3Exception ex, string key) => ex.ErrorCode switch
        {
            "NoSuchBucket" => new("S3: bucket não encontrado (verifique S3:BucketName e S3:ServiceUrl).", ex.StatusCode, ex.ErrorCode, ex),
            "InvalidAccessKeyId" or "SignatureDoesNotMatch" =>
                new("S3: credenciais inválidas (verifique MONEXUP_S3_ACCESS_KEY/MONEXUP_S3_SECRET_KEY no .env e S3:Region).", ex.StatusCode, ex.ErrorCode, ex),
            "AccessDenied" => new("S3: acesso negado ao bucket/pasta (permissões da chave).", ex.StatusCode, ex.ErrorCode, ex),
            "AccessControlListNotSupported" =>
                new("S3: o bucket não aceita ACL; defina S3:PublicRead = false.", ex.StatusCode, ex.ErrorCode, ex),
            _ => new($"S3: HTTP {(int)ex.StatusCode} {ex.ErrorCode} {ex.Message}".Trim(), ex.StatusCode, ex.ErrorCode, ex)
        };
    }
}
