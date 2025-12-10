using Medicines.Domain.Entities;
using Medicines.Domain.Enums; // <--- AGREGAR ESTA REFERENCIA
using System;
using System.Collections.Generic;

namespace Medicines.Domain.Entities
{
    public class Medicine
    {
        public int id { get; set; }
        public string name { get; set; } = string.Empty;

        // CAMBIO AQUÍ: Ahora es del tipo Enum, no int
        public MedicinePresentation presentation { get; set; }

        // ID del proveedor (Microservicio Providers)
        public int provider_id { get; set; }

        // Auditoría
        public bool is_deleted { get; set; }
        public DateTime created_at { get; set; }

        // --- CAMPOS FALTANTES AGREGADOS ---
        public DateTime? updated_at { get; set; }
        public int? created_by { get; set; }
        public int? updated_by { get; set; }
        // ----------------------------------

        // RELACIÓN: Lista de referencias a los lotes
        public List<MedicineLotLink> LinkedLots { get; set; } = new();
    }
}