using FluentResults;

namespace Medicines.Application.Validators
{
    public static class ResultExtensions
    {
        public static Result WithFieldError(this Result result, string field, string message)
        {
            // La clave de metadatos debe ser minúscula "field" para coincidir con ErrorMapping
            var error = new Error(message)
                .WithMetadata("field", field);

            return result.WithError(error);
        }
    }
}