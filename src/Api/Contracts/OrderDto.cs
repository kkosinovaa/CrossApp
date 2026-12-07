using Core.Domain;

namespace Api.Contracts;

public sealed record OrderLineDto(string ProductId, string ProductName,
    int Quantity, decimal Price, decimal Total);

public sealed record OrderDto(string Id, string Customer, string CreatedAt,
    string Status, IReadOnlyList<OrderLineDto> Lines, decimal Total)
{
    public static OrderDto FromDomain(Order order) => new(
        order.Id, order.CustomerId, order.Date, order.Status.ToString(),
        order.Lines.Select(line => new OrderLineDto(line.ProductId, line.Name,
            line.Quantity, line.Price, line.Total)).ToList(), order.Total);
}

public sealed record OrderTotalDto(string Id, decimal Total, string Currency);

public sealed record PagedOrdersDto(IReadOnlyList<OrderDto> Items, int Total);
