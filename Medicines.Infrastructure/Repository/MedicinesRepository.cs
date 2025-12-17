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
                updated_at = reader["updated_at"] == DBNull.Value ? null : reader.GetDateTime("updated_at"),
                created_by = reader["created_by"] == DBNull.Value ? null : reader.GetInt32("created_by"),
                updated_by = reader["updated_by"] == DBNull.Value ? null : reader.GetInt32("updated_by")
            };
        }

        public async Task<Medicine> Create(Medicine entity)
        {
            // Solo insertamos en la tabla Medicines
            const string queryMedicine = @"
                INSERT INTO medicines (name, presentation, provider_id, created_at, created_by, updated_at, updated_by, is_deleted)
                VALUES (@name, @presentation, @provider_id, @created_at, @created_by, @updated_at, @updated_by, 0);
                SELECT LAST_INSERT_ID();
            ";

            using var connection = _db.GetConnection();
            await connection.OpenAsync();

            using var cmdMed = new MySqlCommand(queryMedicine, connection);
            cmdMed.Parameters.AddWithValue("@name", entity.name);
            cmdMed.Parameters.AddWithValue("@presentation", (int)entity.presentation);
            cmdMed.Parameters.AddWithValue("@provider_id", entity.provider_id);
            cmdMed.Parameters.AddWithValue("@created_at", entity.created_at);
            cmdMed.Parameters.AddWithValue("@created_by", (object?)entity.created_by ?? DBNull.Value);
            cmdMed.Parameters.AddWithValue("@updated_at", (object?)entity.updated_at ?? DBNull.Value);
            cmdMed.Parameters.AddWithValue("@updated_by", (object?)entity.updated_by ?? DBNull.Value);

            var newIdObj = await cmdMed.ExecuteScalarAsync();
            entity.id = Convert.ToInt32(newIdObj);

            return entity;
        }

        public async Task<Medicine?> GetById(Medicine entity)
        {
            using var connection = _db.GetConnection();
            await connection.OpenAsync();

            const string query = "SELECT * FROM medicines WHERE id = @id AND is_deleted = 0";
            using var cmd = new MySqlCommand(query, connection);
            cmd.Parameters.AddWithValue("@id", entity.id);

            using var reader = await cmd.ExecuteReaderAsync();
            if (await reader.ReadAsync())
            {
                return MapMedicine(reader);
            }
            return null;
        }

        public async Task<IEnumerable<Medicine>> GetAll()
        {
            var list = new List<Medicine>();
            const string query = "SELECT * FROM medicines WHERE is_deleted = 0 ORDER BY name ASC";

            using var connection = _db.GetConnection();
            await connection.OpenAsync();

            using var cmd = new MySqlCommand(query, connection);
            using var reader = await cmd.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                list.Add(MapMedicine(reader));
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

            using var connection = _db.GetConnection();
            await connection.OpenAsync();

            using (var cmdUpd = new MySqlCommand(queryUpdate, connection))
            {
                cmdUpd.Parameters.AddWithValue("@name", entity.name);
                cmdUpd.Parameters.AddWithValue("@presentation", (int)entity.presentation);
                cmdUpd.Parameters.AddWithValue("@provider_id", entity.provider_id);
                cmdUpd.Parameters.AddWithValue("@updated_at", DateTime.Now);
                cmdUpd.Parameters.AddWithValue("@updated_by", (object?)entity.updated_by ?? DBNull.Value);
                cmdUpd.Parameters.AddWithValue("@id", entity.id);
                await cmdUpd.ExecuteNonQueryAsync();
            }
        }

        public async Task Delete(Medicine entity)
        {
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