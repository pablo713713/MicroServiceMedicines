namespace Medicines.Domain.Entities
{
    public class MedicineLotLink
    {
        public int id { get; set; }

        // FK Local (Hacia Medicine)
        public int medicine_id { get; set; }
        // public Medicine? Medicine { get; set; } // Opcional, lo comento para evitar ciclos de serialización si no usas EF Navigation

        // Referencia Remota (Hacia Microservicio Lots)
        public int lot_id { get; set; }
    }
}