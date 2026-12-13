using FluentValidation;
using MonexUp.Domain.Exceptions;
using System.Linq;
using System.Threading.Tasks;

namespace MonexUp.API.Extensions
{
    public static class ValidatorExtensions
    {
        /// <summary>Valida e lança <see cref="Domain.Exceptions.ValidationException"/> (400) com todas as mensagens.</summary>
        public static async Task ValidateAndThrowMonexUpAsync<T>(this IValidator<T> validator, T instance)
        {
            if (instance == null)
                throw new Domain.Exceptions.ValidationException("Requisição inválida.");
            var result = await validator.ValidateAsync(instance);
            if (!result.IsValid)
            {
                var errors = result.Errors.Select(e => e.ErrorMessage).Distinct().ToList();
                throw new Domain.Exceptions.ValidationException(errors[0], errors);
            }
        }
    }
}
