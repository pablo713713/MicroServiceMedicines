using Medicines.Application.Interfaces;
using Microsoft.AspNetCore.Http;
using System.Net.Http.Headers;

namespace Medicines.Infrastructure.Gateways
{
    public class LotGateway : ILotGateway
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IHttpContextAccessor _httpContextAccessor;

        public LotGateway(IHttpClientFactory httpClientFactory, IHttpContextAccessor httpContextAccessor)
        {
            _httpClientFactory = httpClientFactory;
            _httpContextAccessor = httpContextAccessor;
        }

        public async Task<bool> ExistsLot(int lotId)
        {
            // Asumimos que registraste "LotsApi" en Program.cs
            var client = _httpClientFactory.CreateClient("LotsApi");

            // Propagación de Token (Seguridad)
            var token = _httpContextAccessor.HttpContext?.Request.Headers["Authorization"].ToString().Replace("Bearer ", "");
            if (!string.IsNullOrEmpty(token))
            {
                client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
            }

            // Llamada al Microservicio de Lotes
            var response = await client.GetAsync($"api/Lots/{lotId}");

            return response.IsSuccessStatusCode;
        }
    }
}