using Order.Application.DTOs;
using Order.Application.Interfaces;
using SharedLibrary.logs;
using System.Net.Http.Json;

namespace Order.Infrastructure.Clients
{
    public class FoodItemHttpClient(HttpClient httpClient) : IFoodItemClient
    {
        public async Task<FoodItemSummaryDTO?> GetFoodItemAsync(int foodItemId, CancellationToken cancellationToken = default)
        {
            try
            {
                using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/fooditems/{foodItemId}");
                request.Headers.Add("Api-Gateway-Guard", "true");

                using var response = await httpClient.SendAsync(request, cancellationToken);
                if (!response.IsSuccessStatusCode)
                    return null;

                return await response.Content.ReadFromJsonAsync<FoodItemSummaryDTO>(cancellationToken: cancellationToken);
            }
            catch (Exception ex)
            {
                LogExcepion.LogExceptions(ex);
                return null;
            }
        }
    }
}
