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
        private readonly ILotGateway _lotGateway; // <--- 1. NUEVA DEPENDENCIA (Lotes)

        public MedicineService(
            IMedicineRepository medicineRepository,
            IValidator<Medicine> validator,
            IProviderGateway providerGateway,
            ILotGateway lotGateway) // <--- 2. INYECCIÓN EN CONSTRUCTOR
        {
            _medicineRepository = medicineRepository;
            _validator = validator;
            _providerGateway = providerGateway;
            _lotGateway = lotGateway;
        }

        private static readonly Regex MultiSpace = new(@"\s+", RegexOptions.Compiled);

        private static string NormalizeText(string? s)
            => string.IsNullOrWhiteSpace(s) ? string.Empty : MultiSpace.Replace(s.Trim(), " ");

        public async Task<Medicine> RegisterAsync(Medicine entity, int actorId)
        {
            if (entity is null) throw new ArgumentNullException(nameof(entity));

            // 1. Normalización
            entity.name = NormalizeText(entity.name);

            // 2. Validación de dominio (Validator)
            var validationResult = _validator.Validate(entity);
            if (validationResult.IsFailed)
            {
                var errorsDict = new Dictionary<string, string>();
                foreach (var err in validationResult.Errors)
                {
                    if (!errorsDict.ContainsKey(err.Message))
                        errorsDict.Add("General", err.Message);
                }
                throw new ValidationException("Error de validación en Medicamento.", errorsDict);
            }

            // 3. Validación de Integridad Referencial (PROVEEDORES)
            var providerExists = await _providerGateway.ExistsProvider(entity.provider_id);
            if (!providerExists)
            {
                throw new ValidationException("Error de integridad.",
                    new Dictionary<string, string> { { "provider_id", $"El proveedor con ID {entity.provider_id} no existe en el sistema." } });
            }

            // 4. Validación de Integridad Referencial (LOTES) - NUEVO BLOQUE
            if (entity.LinkedLots != null && entity.LinkedLots.Any())
            {
                foreach (var link in entity.LinkedLots)
                {
                    var lotExists = await _lotGateway.ExistsLot(link.lot_id);
                    if (!lotExists)
                    {
                        throw new ValidationException("Error de integridad.",
                            new Dictionary<string, string> { { "lot_id", $"El lote con ID {link.lot_id} no existe en el sistema." } });
                    }
                }
            }

            // 5. Reglas de unicidad
            var all = await _medicineRepository.GetAll();
            if (all.Any(m => !m.is_deleted &&
                             string.Equals(m.name, entity.name, StringComparison.OrdinalIgnoreCase) &&
                             m.presentation == entity.presentation))
            {
                throw new DomainException($"El medicamento '{entity.name}' con esa presentación ya existe.");
            }

            // 6. Auditoría y Guardado
            entity.created_by = actorId;
            entity.created_at = DateTime.Now;
            entity.updated_by = actorId;
            entity.updated_at = entity.created_at;

            return await _medicineRepository.Create(entity);
        }

        public async Task<Medicine?> GetByIdAsync(int id)
        {
            return await _medicineRepository.GetById(new Medicine { id = id });
        }

        public async Task<IEnumerable<Medicine>> ListAsync()
        {
            return await _medicineRepository.GetAll();
        }

        public async Task UpdateAsync(Medicine entity, int actorId)
        {
            if (entity is null) throw new ArgumentNullException(nameof(entity));

            var current = await _medicineRepository.GetById(new Medicine { id = entity.id })
                          ?? throw new NotFoundException($"Medicamento con ID {entity.id} no encontrado.");

            // Normalización
            var normalizedName = NormalizeText(entity.name);

            // Validar Proveedor (Solo si cambió)
            if (current.provider_id != entity.provider_id)
            {
                var providerExists = await _providerGateway.ExistsProvider(entity.provider_id);
                if (!providerExists)
                {
                    throw new ValidationException("Error de integridad.",
                       new Dictionary<string, string> { { "provider_id", $"El proveedor con ID {entity.provider_id} no existe." } });
                }
            }

            // Validar Lotes (Siempre revisamos los nuevos lotes que vienen en la petición)
            if (entity.LinkedLots != null && entity.LinkedLots.Any())
            {
                foreach (var link in entity.LinkedLots)
                {
                    // Nota: Si la lista es muy grande, sería mejor un método ExistsLots(ids[]) en el Gateway, 
                    // pero para uso normal el foreach está bien.
                    if (!await _lotGateway.ExistsLot(link.lot_id))
                    {
                        throw new ValidationException("Error de integridad.",
                            new Dictionary<string, string> { { "lot_id", $"El lote con ID {link.lot_id} no existe." } });
                    }
                }
            }

            current.name = normalizedName;
            current.presentation = entity.presentation;
            current.provider_id = entity.provider_id;

            // Actualizar la lista de lotes
            current.LinkedLots = entity.LinkedLots;

            // Validación de entidad
            var validationResult = _validator.Validate(current);
            if (validationResult.IsFailed)
                throw new ValidationException("Error de validación.", new Dictionary<string, string> { { "Error", validationResult.Errors.First().Message } });

            // Unicidad
            var all = await _medicineRepository.GetAll();
            if (all.Any(m => m.id != current.id && !m.is_deleted &&
                             string.Equals(m.name, current.name, StringComparison.OrdinalIgnoreCase) &&
                             m.presentation == current.presentation))
            {
                throw new DomainException($"Ya existe otro medicamento llamado '{current.name}' con esa presentación.");
            }

            // Auditoría
            current.updated_by = actorId;
            current.updated_at = DateTime.Now;

            await _medicineRepository.Update(current);
        }

        public async Task SoftDeleteAsync(int id, int actorId)
        {
            var current = await _medicineRepository.GetById(new Medicine { id = id })
                          ?? throw new NotFoundException($"Medicamento con ID {id} no encontrado.");

            current.is_deleted = true;
            current.updated_by = actorId;
            current.updated_at = DateTime.Now;

            await _medicineRepository.Delete(current);
        }
    }
}