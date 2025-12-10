using Medicines.Domain.Entities;
using Medicines.Domain.Enums;
using Medicines.Domain.Interfaces;
using Medicines.Infrastructure.Persistences;
using MySql.Data.MySqlClient;
using System.Data;
using System.Data.Common;

namespace Medicines.Infrastructure.Repository
{
    public class MedicineRepository : IMedicineRepository
    {
        private readonly DatabaseConnection _db;

        public MedicineRepository()
        {
            _db = DatabaseConnection.Instance;
        }

        // Mapeo manual de la base de datos a la Entidad
        private Medicine MapMedicine(DbDataReader reader)
        {
            return new Medicine
            {
                id = reader.GetInt32("id"),
                name = reader.GetString("name"),
                presentation = (MedicinePresentation)reader.GetInt32("presentation"),
                provider_id = reader.GetInt32("provider_id"),

                is_deleted = reader.GetBoolean("is_deleted"),
                created_at = reader.GetDateTime("created_at"),
                // Manejo de nulos para campos opcionales
                updated_at = reader["updated_at"] == DBNull.Value ? null : reader.GetDateTime("updated_at"),
                created_by = reader["created_by"] == DBNull.Value ? null : reader.GetInt32("created_by"),
                updated_by = reader["updated_by"] == DBNull.Value ? null : reader.GetInt32("updated_by")
            };
        }

        public async Task<Medicine> Create(Medicine entity)
        {
            // Query para insertar el medicamento
            const string queryMedicine = @"
                INSERT INTO medicines (name, presentation, provider_id, created_at, created_by, updated_at, updated_by, is_deleted)
                VALUES (@name, @presentation, @provider_id, @created_at, @created_by, @updated_at, @updated_by, 0);
                SELECT LAST_INSERT_ID();
            ";

            // Query para insertar en la tabla intermedia
            const string queryLink = @"
                INSERT INTO medicine_lots (medicine_id, lot_id) VALUES (@medicine_id, @lot_id);
            ";

            using var connection = _db.GetConnection();
            await connection.OpenAsync();

            // 1. INICIAR TRANSACCIÓN
            using var transaction = connection.BeginTransaction();

            try
            {
                // A. Insertar Medicina
                using var cmdMed = new MySqlCommand(queryMedicine, connection, transaction);
                cmdMed.Parameters.AddWithValue("@name", entity.name);
                cmdMed.Parameters.AddWithValue("@presentation", entity.presentation);
                cmdMed.Parameters.AddWithValue("@provider_id", entity.provider_id);
                cmdMed.Parameters.AddWithValue("@created_at", entity.created_at);
                cmdMed.Parameters.AddWithValue("@created_by", (object?)entity.created_by ?? DBNull.Value);
                cmdMed.Parameters.AddWithValue("@updated_at", (object?)entity.updated_at ?? DBNull.Value);
                cmdMed.Parameters.AddWithValue("@updated_by", (object?)entity.updated_by ?? DBNull.Value);

                // Ejecutar y obtener el ID generado
                var newIdObj = await cmdMed.ExecuteScalarAsync();
                int newMedicineId = Convert.ToInt32(newIdObj);
                entity.id = newMedicineId;

                // B. Insertar Lotes Vinculados (Si hay)
                if (entity.LinkedLots != null && entity.LinkedLots.Any())
                {
                    foreach (var link in entity.LinkedLots)
                    {
                        using var cmdLink = new MySqlCommand(queryLink, connection, transaction);
                        cmdLink.Parameters.AddWithValue("@medicine_id", newMedicineId);
                        cmdLink.Parameters.AddWithValue("@lot_id", link.lot_id);
                        await cmdLink.ExecuteNonQueryAsync();
                    }
                }

                // 2. CONFIRMAR TRANSACCIÓN
                transaction.Commit();
                return entity;
            }
            catch
            {
                transaction.Rollback();
                throw;
            }
        }

        public async Task<Medicine?> GetById(Medicine entity)
        {
            using var connection = _db.GetConnection();
            await connection.OpenAsync();

            // 1. Obtener datos del Medicamento
            const string query = "SELECT * FROM medicines WHERE id = @id AND is_deleted = 0";

            using var cmd = new MySqlCommand(query, connection);
            cmd.Parameters.AddWithValue("@id", entity.id);

            Medicine? foundMedicine = null;

            using (var reader = await cmd.ExecuteReaderAsync())
            {
                if (await reader.ReadAsync())
                {
                    foundMedicine = MapMedicine(reader);
                }
            }

            if (foundMedicine == null) return null;

            // 2. Obtener los IDs de los lotes vinculados
            // Cerramos el reader anterior para reutilizar la conexión o abrimos otro comando
            const string queryLinks = "SELECT lot_id FROM medicine_lots WHERE medicine_id = @med_id";
            using var cmdLinks = new MySqlCommand(queryLinks, connection);
            cmdLinks.Parameters.AddWithValue("@med_id", foundMedicine.id);

            using (var readerLinks = await cmdLinks.ExecuteReaderAsync())
            {
                while (await readerLinks.ReadAsync())
                {
                    foundMedicine.LinkedLots.Add(new MedicineLotLink
                    {
                        medicine_id = foundMedicine.id,
                        lot_id = readerLinks.GetInt32("lot_id")
                    });
                }
            }

            return foundMedicine;
        }

        public async Task<IEnumerable<Medicine>> GetAll()
        {
            var list = new List<Medicine>();

            const string queryMedicines = "SELECT * FROM medicines WHERE is_deleted = 0 ORDER BY name ASC";

            const string queryLinks = "SELECT medicine_id, lot_id FROM medicine_lots";

            using var connection = _db.GetConnection();
            await connection.OpenAsync();

            using (var cmd = new MySqlCommand(queryMedicines, connection))
            using (var reader = await cmd.ExecuteReaderAsync())
            {
                while (await reader.ReadAsync())
                {
                    list.Add(MapMedicine(reader));
                }
            }

            var allLinks = new List<MedicineLotLink>();
            using (var cmdLinks = new MySqlCommand(queryLinks, connection))
            using (var readerLinks = await cmdLinks.ExecuteReaderAsync())
            {
                while (await readerLinks.ReadAsync())
                {
                    allLinks.Add(new MedicineLotLink
                    {
                        medicine_id = readerLinks.GetInt32("medicine_id"),
                        lot_id = readerLinks.GetInt32("lot_id")
                    });
                }
            }


            foreach (var med in list)
            {
                var misLotes = allLinks.Where(l => l.medicine_id == med.id).ToList();
                med.LinkedLots = misLotes;
            }

            return list;
        }

        public async Task Update(Medicine entity)
        {
            const string queryUpdate = @"
                UPDATE medicines 
                SET name = @name, 
                    presentation = @presentation, 
                    provider_id = @provider_id, 
                    updated_at = @updated_at, 
                    updated_by = @updated_by
                WHERE id = @id";

            const string deleteLinks = "DELETE FROM medicine_lots WHERE medicine_id = @id";
            const string insertLink = "INSERT INTO medicine_lots (medicine_id, lot_id) VALUES (@medicine_id, @lot_id)";

            using var connection = _db.GetConnection();
            await connection.OpenAsync();
            using var transaction = connection.BeginTransaction();

            try
            {
                // A. Actualizar tabla principal
                using (var cmdUpd = new MySqlCommand(queryUpdate, connection, transaction))
                {
                    cmdUpd.Parameters.AddWithValue("@name", entity.name);
                    cmdUpd.Parameters.AddWithValue("@presentation", entity.presentation);
                    cmdUpd.Parameters.AddWithValue("@provider_id", entity.provider_id);
                    cmdUpd.Parameters.AddWithValue("@updated_at", DateTime.Now);
                    cmdUpd.Parameters.AddWithValue("@updated_by", (object?)entity.updated_by ?? DBNull.Value);
                    cmdUpd.Parameters.AddWithValue("@id", entity.id);
                    await cmdUpd.ExecuteNonQueryAsync();
                }

                // B. Actualizar Relaciones (Estrategia: Borrar todo y re-insertar)

                // 1. Borrar anteriores
                using (var cmdDel = new MySqlCommand(deleteLinks, connection, transaction))
                {
                    cmdDel.Parameters.AddWithValue("@id", entity.id);
                    await cmdDel.ExecuteNonQueryAsync();
                }

                // 2. Insertar nuevos
                if (entity.LinkedLots != null && entity.LinkedLots.Any())
                {
                    foreach (var link in entity.LinkedLots)
                    {
                        using var cmdIns = new MySqlCommand(insertLink, connection, transaction);
                        cmdIns.Parameters.AddWithValue("@medicine_id", entity.id);
                        cmdIns.Parameters.AddWithValue("@lot_id", link.lot_id);
                        await cmdIns.ExecuteNonQueryAsync();
                    }
                }

                transaction.Commit();
            }
            catch
            {
                transaction.Rollback();
                throw;
            }
        }

        public async Task Delete(Medicine entity)
        {
            // Soft Delete solo en la tabla padre. Los links siguen existiendo físicamente pero lógicamente están muertos
            // porque el padre está is_deleted=1.
            const string query = "UPDATE medicines SET is_deleted = 1, updated_by = @updated_by, updated_at = @updated_at WHERE id=@id";

            using var connection = _db.GetConnection();
            await connection.OpenAsync();

            using var cmd = new MySqlCommand(query, connection);
            cmd.Parameters.AddWithValue("@updated_by", (object?)entity.updated_by ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@updated_at", DateTime.Now);
            cmd.Parameters.AddWithValue("@id", entity.id);

            await cmd.ExecuteNonQueryAsync();
        }
    }
}