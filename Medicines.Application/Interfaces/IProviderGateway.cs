using System.Threading.Tasks;

namespace Medicines.Application.Interfaces
{
    public interface IProviderGateway
    {
        Task<bool> ExistsProvider(int providerId);
    }
}