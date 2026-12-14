using System.Text.Json.Serialization;
namespace CrossApp.Contracts;

public sealed record OrderReadDto(
    string Id,
    [property: JsonPropertyName("customer")] string Customer,
    string Date,
    string Status,
    decimal Total,
    List<OrderLineReadDto> Lines);

public sealed record OrderLineReadDto(
    string ProductId,
    [property: JsonPropertyName("productName")] string ProductName,
    decimal Price,
    int Quantity);

public sealed record OrderQueryResult(List<OrderReadDto> Items, int TotalCount, int Page, int PageSize);