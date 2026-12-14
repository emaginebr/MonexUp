using System;

namespace MonexUp.API.Extensions
{
    /// <summary>
    /// Marca uma action cujo corpo traz dado sensível (cartão, CVV, CPF/CNPJ). Qualquer log de requisição,
    /// auditoria ou tratamento de erro deve omitir o corpo e a query string dessas actions.
    /// </summary>
    [AttributeUsage(AttributeTargets.Method | AttributeTargets.Class, AllowMultiple = false, Inherited = true)]
    public sealed class SensitivePayloadAttribute : Attribute
    {
    }
}
