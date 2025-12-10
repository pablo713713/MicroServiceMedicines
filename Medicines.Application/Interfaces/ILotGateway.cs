using System.Threading.Tasks;

namespace Medicines.Application.Interfaces
{
    public interface ILotGateway
    {
        Task<bool> ExistsLot(int lotId);
    }
}