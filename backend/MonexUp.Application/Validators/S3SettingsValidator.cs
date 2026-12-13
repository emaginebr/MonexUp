using System.Linq;
using Microsoft.Extensions.Options;
using MonexUp.DTO.Settings;

namespace MonexUp.Application.Validators
{
    /// <summary>Falha na subida listando exatamente o que falta na configuração do S3.</summary>
    public sealed class S3SettingsValidator : IValidateOptions<S3Settings>
    {
        public ValidateOptionsResult Validate(string name, S3Settings options)
        {
            var errors = options.Validate().ToList();
            return errors.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(errors);
        }
    }
}
