using System.Linq;
using Microsoft.Extensions.Options;
using MonexUp.DTO.Settings;

namespace MonexUp.Application.Validators
{
    /// <summary>
    /// Falha na subida quando a chave do provedor não combina com o ambiente ou falta o token do webhook.
    /// Sem chave, o pagamento fica desligado e nada é validado. As mensagens nomeiam o item, nunca o valor.
    /// </summary>
    public sealed class AsaasSettingsValidator : IValidateOptions<AsaasSettings>
    {
        public ValidateOptionsResult Validate(string name, AsaasSettings options)
        {
            var errors = options.Validate().ToList();
            return errors.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(errors);
        }
    }
}
