using System.Collections.Generic;
using System.Threading.Tasks;
using Medicines.Domain.Entities; // Necesario para reconocer 'Medicine'

namespace Medicines.Domain.Interfaces
{
    public interface IMedicineRepository
    {
        Task<Medicine> Create(Medicine entity);
        Task<Medicine?> GetById(Medicine entity);
        Task<IEnumerable<Medicine>> GetAll();
        Task Update(Medicine entity);
        Task Delete(Medicine entity);
    }
}