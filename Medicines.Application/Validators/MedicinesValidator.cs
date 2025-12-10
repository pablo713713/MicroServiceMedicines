using FluentResults;
using Medicines.Domain.Entities;
using Medicines.Domain.Interfaces;
using System.Text.RegularExpressions;

namespace Medicines.Application.Validators
{
    public class MedicineValidator : IValidator<Medicine>
    {
        private static readonly Regex ValidName =
            new(@"^[A-Za-z0-9ÁÉÍÓÚÜÑáéíóúüñ\s\-\.]+$", RegexOptions.Compiled);

        public Result Validate(Medicine m)
        {
            var r = Result.Ok();

            // 1. Validar Nombre
            if (string.IsNullOrWhiteSpace(m.name))
            {
                r = r.WithFieldError("name", "El nombre del medicamento es obligatorio.");
            }
            else
            {
                var v = m.name.Trim();
                if (v.Length < 2 || v.Length > 100)
                    r = r.WithFieldError("name", "El nombre debe tener entre 2 y 100 caracteres.");

                if (!ValidName.IsMatch(v))
                    r = r.WithFieldError("name", "El nombre contiene caracteres inválidos.");
            }

            // 2. Validar Proveedor
            if (m.provider_id <= 0)
            {
                r = r.WithFieldError("provider_id", "Debe seleccionar un proveedor válido.");
            }

            // 3. Validar Presentación
            if (m.presentation <= 0)
            {
                r = r.WithFieldError("presentation", "Debe seleccionar una presentación válida.");
            }

            return r;
        }
    }
}