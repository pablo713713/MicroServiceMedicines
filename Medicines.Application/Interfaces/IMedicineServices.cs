using Medicines.Domain.Entities;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Medicines.Application.Interfaces
{
    public interface IMedicineService
    {
        Task<Medicine> RegisterAsync(Medicine entity, int actorId);
        Task<Medicine?> GetByIdAsync(int id);
        Task<IEnumerable<Medicine>> ListAsync();
        Task UpdateAsync(Medicine entity, int actorId);
        Task SoftDeleteAsync(int id, int actorId);
    }
}