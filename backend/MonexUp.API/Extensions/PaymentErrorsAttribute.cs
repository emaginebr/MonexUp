using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using MonexUp.Domain.Exceptions;
using MonexUp.DTO.Payment;
using System;

namespace MonexUp.API.Extensions
{
    /// <summary>
    /// Respostas de erro das rotas de pagamento no formato <c>{ code, message }</c> com mensagens fixas
    /// (contracts/api.md). Nunca devolve texto do provedor nem eco do que o usuário enviou.
    /// </summary>
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = false)]
    public sealed class PaymentErrorsAttribute : ExceptionFilterAttribute
    {
        /// <summary>
        /// true: erro de validação devolve a primeira mensagem fixa do validador (rotas autenticadas, ex.: Charge/create).
        /// false: mensagem única da tabela (rotas públicas, que recebem cartão e CPF).
        /// </summary>
        public bool ExposeValidationMessage { get; set; }

        public override void OnException(ExceptionContext context)
        {
            switch (context.Exception)
            {
                case PaymentFlowException flow:
                    context.Result = Build(flow.StatusCode, flow.Code, flow.Message);
                    context.ExceptionHandled = true;
                    break;
                case MonexUp.Domain.Exceptions.ValidationException validation:
                    var invalid = PaymentFlowException.InvalidRequest();
                    context.Result = Build(400, PaymentFlowException.INVALID_REQUEST,
                        ExposeValidationMessage ? validation.Message : invalid.Message);
                    context.ExceptionHandled = true;
                    break;
            }
        }

        public static IActionResult Build(int status, string code, string message) =>
            new ObjectResult(new PaymentErrorInfo { Code = code, Message = message }) { StatusCode = status };
    }
}
