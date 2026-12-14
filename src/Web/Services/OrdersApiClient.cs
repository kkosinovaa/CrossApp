using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using CrossApp.Contracts;
using Web.Contracts;

namespace Web.Services;

public sealed class OrdersApiClient(HttpClient http)
{
    public async Task<OrderQueryResult> ListAsync(string search, string sort, int page, CancellationToken ct = default)
    {
        var url = $"api/orders/query?search={Uri.EscapeDataString(search)}&sort={Uri.EscapeDataString(sort)}&page={page}&pageSize=20";
        return await http.GetFromJsonAsync<OrderQueryResult>(url, ct)
            ?? new OrderQueryResult([], 0, page, 20);
    }

    public async Task<OrderModel?> FindAsync(string id, CancellationToken ct = default)
    {
        using var response = await http.GetAsync($"api/orders/{Uri.EscapeDataString(id)}", ct);
        if (response.StatusCode == HttpStatusCode.NotFound) return null;
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<OrderModel>(cancellationToken: ct);
    }

    public Task<ApiResult> CreateAsync(OrderModel model) => SendAsync(HttpMethod.Post, "api/orders", model);
    public Task<ApiResult> UpdateAsync(string id, OrderModel model) => SendAsync(HttpMethod.Put, $"api/orders/{Uri.EscapeDataString(id)}", model);
    public Task<ApiResult> DeleteAsync(string id) => SendAsync(HttpMethod.Delete, $"api/orders/{Uri.EscapeDataString(id)}", null);

    private async Task<ApiResult> SendAsync(HttpMethod method, string url, OrderModel? model)
    {
        try
        {
            using var request = new HttpRequestMessage(method, url);
            if (model is not null)
                request.Content = JsonContent.Create(new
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
                });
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
        catch (OperationCanceledException) { return new(false, "API не відповідає."); }
    }
}