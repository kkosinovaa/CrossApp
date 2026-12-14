using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Web.Contracts;
namespace Web.Services;

public sealed class OrdersApiClient(HttpClient http)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    public async Task<List<OrderModel>> ListAsync()
    {
        using var response = await http.GetAsync("api/orders?page=1&pageSize=100");
        response.EnsureSuccessStatusCode();
        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var root = doc.RootElement;
        if (root.ValueKind == JsonValueKind.Object)
        {
            if (root.TryGetProperty("items", out var items)) root = items;
            else if (root.TryGetProperty("data", out var data)) root = data;
        }
        return root.Deserialize<List<OrderModel>>(Json) ?? [];
    }
    public async Task<OrderModel?> FindAsync(string id)
    {
        using var response = await http.GetAsync($"api/orders/{Uri.EscapeDataString(id)}");
        if (response.StatusCode == HttpStatusCode.NotFound) return null;
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<OrderModel>();
    }
    public Task<ApiResult> CreateAsync(OrderModel model) => SendAsync(HttpMethod.Post, "api/orders", model);
    public Task<ApiResult> UpdateAsync(string id, OrderModel model) => SendAsync(HttpMethod.Put, $"api/orders/{Uri.EscapeDataString(id)}", model);
    private async Task<ApiResult> SendAsync(HttpMethod method, string url, OrderModel model)
    {
        try
        {
            using var request = new HttpRequestMessage(method, url)
            {
                Content = JsonContent.Create(new
                {
                    customer = model.CustomerId,
                    createdAt = model.Date,
                    lines = model.Lines.Select(line => new
                    {
                        productId = line.ProductId,
                        productName = line.Name,
                        price = line.Price,
                        quantity = line.Quantity
                    })
                })
            };
            using var response = await http.SendAsync(request);
            if (response.IsSuccessStatusCode) return new(true);
            if (response.StatusCode == HttpStatusCode.NotFound) return new(false, "404: Замовлення не знайдено.");
            ValidationProblemResponse? problem = null;
            try { problem = await response.Content.ReadFromJsonAsync<ValidationProblemResponse>(); }
            catch (JsonException) { }
            catch (NotSupportedException) { }
            return new(false, $"{(int)response.StatusCode}: {problem?.Detail ?? problem?.Title ?? "Помилка API"}", problem?.Errors);
        }
        catch (HttpRequestException) { return new(false, "API недоступний. Перевірте, чи запущено src/Api."); }
        catch (TaskCanceledException) { return new(false, "API не відповідає."); }
    }
}