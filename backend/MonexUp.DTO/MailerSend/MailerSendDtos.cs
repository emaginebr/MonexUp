using System;
using System.Collections.Generic;
using System.Net;
using System.Text.Json.Serialization;

namespace MonexUp.DTO.MailerSend
{
    public class MailerSendRecipientInfo
    {
        [JsonPropertyName("email")]
        public string Email { get; set; } = string.Empty;

        [JsonPropertyName("name")]
        public string Name { get; set; }
    }

    /// <summary>Envio simples HTML/texto (sem templates, anexos ou agendamento).</summary>
    public class MailerSendEmailInfo
    {
        [JsonPropertyName("from")]
        public MailerSendRecipientInfo From { get; set; }

        [JsonPropertyName("to")]
        public List<MailerSendRecipientInfo> To { get; set; } = new();

        [JsonPropertyName("subject")]
        public string Subject { get; set; }

        [JsonPropertyName("html")]
        public string Html { get; set; }

        [JsonPropertyName("text")]
        public string Text { get; set; }

        [JsonPropertyName("tags")]
        public List<string> Tags { get; set; }
    }

    /// <summary>Resultado de um envio aceito (202).</summary>
    public class MailerSendResult
    {
        public string MessageId { get; set; }
        public bool Paused { get; set; }
        public List<string> SuppressedRecipients { get; set; } = new();
        public bool AllSuppressed { get; set; }
        public int? QuotaRemaining { get; set; }
    }

    public class MailerSendErrorInfo
    {
        [JsonPropertyName("message")]
        public string Message { get; set; }

        [JsonPropertyName("errors")]
        public Dictionary<string, List<string>> Errors { get; set; }
    }

    public class MailerSendWarningResponse
    {
        [JsonPropertyName("message")]
        public string Message { get; set; }

        [JsonPropertyName("warnings")]
        public List<MailerSendWarningInfo> Warnings { get; set; }
    }

    public class MailerSendWarningInfo
    {
        [JsonPropertyName("type")]
        public string Type { get; set; }

        [JsonPropertyName("warning")]
        public string Warning { get; set; }

        [JsonPropertyName("recipients")]
        public List<MailerSendSuppressedRecipientInfo> Recipients { get; set; }
    }

    public class MailerSendSuppressedRecipientInfo
    {
        [JsonPropertyName("email")]
        public string Email { get; set; } = string.Empty;

        [JsonPropertyName("reasons")]
        public List<string> Reasons { get; set; }
    }

    public class MailerSendException : Exception
    {
        public HttpStatusCode? StatusCode { get; }
        public int? RetryAfterSeconds { get; }
        public IReadOnlyDictionary<string, List<string>> Errors { get; }

        public MailerSendException(string message, HttpStatusCode? statusCode = null, int? retryAfterSeconds = null,
            IReadOnlyDictionary<string, List<string>> errors = null, Exception inner = null)
            : base(message, inner)
        {
            StatusCode = statusCode;
            RetryAfterSeconds = retryAfterSeconds;
            Errors = errors ?? new Dictionary<string, List<string>>();
        }

        public bool IsTransient => StatusCode is null || StatusCode == (HttpStatusCode)429 || (int)StatusCode >= 500;
    }
}
