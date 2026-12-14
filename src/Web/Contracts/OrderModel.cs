using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Web.Contracts;

public sealed class OrderModel
{
    public string Id { get; set; } = "";

    [JsonPropertyName("customer")]
    [Required(ErrorMessage = "Введіть ID клієнта.")]
    public string CustomerId { get; set; } = "";

    [Required(ErrorMessage = "Вкажіть дату.")]
    public string Date { get; set; } = DateTime.Today.ToString("yyyy-MM-dd");

    public string Status { get; set; } = "";

    public decimal Total { get; set; }

    public List<OrderLineModel> Lines { get; set; } = [new()];
}

public sealed class OrderLineModel
{
    public string ProductId { get; set; } = "";

    [JsonPropertyName("productName")]
    public string Name { get; set; } = "";

    public decimal Price { get; set; }

    public int Quantity { get; set; } = 1;
}

public sealed record ApiResult(
    bool Ok,
    string? Message = null,
    Dictionary<string, string[]>? Errors = null
);

public sealed record ValidationProblemResponse(
    string? Title,
    string? Detail,
    Dictionary<string, string[]>? Errors
);