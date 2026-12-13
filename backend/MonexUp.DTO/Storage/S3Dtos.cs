using System;
using System.Net;

namespace MonexUp.DTO.Storage
{
    /// <summary>Resultado do upload. Grave Key no banco (relativa à pasta do projeto).</summary>
    public class S3UploadResult
    {
        public string Key { get; set; } = string.Empty;
        public string ContentType { get; set; } = string.Empty;
        public long Size { get; set; }
        public string ETag { get; set; }
    }

    /// <summary>Falha de infraestrutura no armazenamento (credenciais, bucket, rede, 5xx).</summary>
    public class S3StorageException : Exception
    {
        public HttpStatusCode? StatusCode { get; }
        public string ErrorCode { get; }

        public S3StorageException(string message, HttpStatusCode? statusCode = null, string errorCode = null, Exception inner = null)
            : base(message, inner)
        {
            StatusCode = statusCode;
            ErrorCode = errorCode;
        }

        public bool IsTransient => StatusCode is null || (int)StatusCode >= 500 || (int)StatusCode == 429;
    }
}
