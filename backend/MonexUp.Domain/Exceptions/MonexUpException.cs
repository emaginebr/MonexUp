using System;
using System.Collections.Generic;

namespace MonexUp.Domain.Exceptions
{
    /// <summary>
    /// Erro de regra de negócio com o status HTTP que a API deve devolver.
    /// O middleware da API converte em <c>{ sucesso: false, mensagem, erros }</c>.
    /// </summary>
    public class MonexUpException : Exception
    {
        public int StatusCode { get; }
        public IReadOnlyList<string> Errors { get; }

        public MonexUpException(int statusCode, string message, IReadOnlyList<string> errors = null)
            : base(message)
        {
            StatusCode = statusCode;
            Errors = errors ?? Array.Empty<string>();
        }
    }

    public class UnauthorizedException : MonexUpException
    {
        public UnauthorizedException(string message = "Não autenticado.") : base(401, message) { }
    }

    public class ConflictException : MonexUpException
    {
        public ConflictException(string message) : base(409, message) { }
    }

    public class ValidationException : MonexUpException
    {
        public ValidationException(string message, IReadOnlyList<string> errors = null) : base(400, message, errors) { }
    }

    /// <summary>
    /// Lofn/ProxyPay ainda validam o token do NAuth; operações que repassam o token do usuário
    /// ficam indisponíveis até a spec de integração (FR-015).
    /// </summary>
    public class ExternalAuthUnavailableException : MonexUpException
    {
        public const string MESSAGE = "Integração temporariamente indisponível.";

        public ExternalAuthUnavailableException(Exception inner = null) : base(503, MESSAGE)
        {
            if (inner != null) Data["inner"] = inner.Message;
        }
    }
}
