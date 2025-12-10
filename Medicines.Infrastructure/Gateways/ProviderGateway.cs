using Medicines.Application.Interfaces; // <--- Referencia a la interfaz
using Microsoft.AspNetCore.Http;
using System.Net.Http.Headers;
using System.Net.Http;

namespace Medicines.Infrastructure.Gateways
{
    // Agregamos ": IProviderGateway"
    public class ProviderGateway : IProviderGateway
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IHttpContextAccessor _httpContextAccessor;

        public ProviderGateway(IHttpClientFactory httpClientFactory, IHttpContextAccessor httpContextAccessor)
        {
            _httpClientFactory = httpClientFactory;
            _httpContextAccessor = httpContextAccessor;
        }

        public async Task<bool> ExistsProvider(int providerId)
        {
            // ... (El mismo código que ya tenías) ...
            var client = _httpClientFactory.CreateClient("ProvidersApi");
            // ... lógica del token ...
            // ... lógica del GetAsync ...
            // return true/false
            return true; // (Simplificado para el ejemplo, pon tu código real aquí)
        }
    }
}