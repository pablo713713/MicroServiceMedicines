using FluentResults;
using Medicines.Application.Interfaces;
using Medicines.Application.Validators;
using Medicines.Domain.Entities;
using Medicines.Domain.Exceptions;
using Medicines.Domain.Interfaces;
using System.Text.RegularExpressions;

namespace Medicines.Application.Services
{
    public class MedicineService : IMedicineService
    {
        private readonly IMedicineRepository _medicineRepository;
        private readonly IValidator<Medicine> _validator;
        private readonly IProviderGateway _providerGateway;
        // ❌ BORRADO: private readonly ILotGateway _lotGateway; 

        public MedicineService(
            IMedicineRepository medicineRepository,
            IValidator<Medicine> validator,
            IProviderGateway providerGateway) // ❌ Quitamos lotGateway del constructor
        {
            _medicineRepository = medicineRepository;
            _validator = validator;
            _providerGateway = providerGateway;
        }

        private static readonly Regex MultiSpace = new(@"\s+", RegexOptions.Compiled);
        private static string NormalizeText(string? s) => string.IsNullOrWhiteSpace(s) ? string.Empty : MultiSpace.Replace(s.Trim(), " ");

        public async Task<Medicine> RegisterAsync(Medicine entity, int actorId)
        {
            if (entity is null) throw new ArgumentNullException(nameof(entity));
            entity.name = NormalizeText(entity.name);

            // Validación básica
            var validationResult = _validator.Validate(entity);
            if (validationResult.IsFailed)
                throw new ValidationException("Error de validación.", validationResult.Errors.ToDictionary(e => "General", e => e.Message));

            if (!await _providerGateway.ExistsProvider(entity.provider_id))
            {
                throw new ValidationException("Error de integridad.", new Dictionary<string, string> { { "provider_id", $"El proveedor {entity.provider_id} no existe." } });
            }


            // Unicidad
            var all = await _medicineRepository.GetAll();
            if (all.Any(m => !m.is_deleted &&
                             string.Equals(m.name, entity.name, StringComparison.OrdinalIgnoreCase) &&
                             m.presentation == entity.presentation))
            {
                throw new DomainException($"El medicamento '{entity.name}' ya existe.");
            }

            // Auditoría
            entity.created_by = actorId;
            entity.created_at = DateTime.Now;
            entity.updated_by = actorId;
            entity.updated_at = entity.created_at;

            return await _medicineRepository.Create(entity);
        }

        public async Task<Medicine?> GetByIdAsync(int id) => await _medicineRepository.GetById(new Medicine { id = id });

        public async Task<IEnumerable<Medicine>> ListAsync() => await _medicineRepository.GetAll();

        public async Task UpdateAsync(Medicine entity, int actorId)
        {
            var current = await _medicineRepository.GetById(new Medicine { id = entity.id })
                          ?? throw new NotFoundException($"Medicamento {entity.id} no encontrado.");

            current.name = NormalizeText(entity.name);

            if (current.provider_id != entity.provider_id)
            {
                if (!await _providerGateway.ExistsProvider(entity.provider_id))
                    throw new ValidationException("Error de integridad.", new Dictionary<string, string> { { "provider_id", "Proveedor no existe." } });
            }

            current.presentation = entity.presentation;
            current.provider_id = entity.provider_id;

            // ❌ BORRADO: Actualización de LinkedLots

            var validationResult = _validator.Validate(current);
            if (validationResult.IsFailed) throw new ValidationException("Error validación", new Dictionary<string, string> { { "Err", validationResult.Errors[0].Message } });

            var all = await _medicineRepository.GetAll();
            if (all.Any(m => m.id != current.id && !m.is_deleted &&
                             string.Equals(m.name, current.name, StringComparison.OrdinalIgnoreCase) &&
                             m.presentation == current.presentation))
            {
                throw new DomainException($"Ya existe un medicamento llamado '{current.name}'.");
            }

            current.updated_by = actorId;
            current.updated_at = DateTime.Now;

            await _medicineRepository.Update(current);
        }

        public async Task SoftDeleteAsync(int id, int actorId)
        {
            var current = await _medicineRepository.GetById(new Medicine { id = id })
                          ?? throw new NotFoundException($"No encontrado.");
            current.is_deleted = true;
            current.updated_by = actorId;
            current.updated_at = DateTime.Now;
            await _medicineRepository.Delete(current);
        }
    }
}