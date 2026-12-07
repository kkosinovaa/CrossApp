using Core.Domain;

namespace Api.Contracts;

public sealed record SaveOrderLineRequest(string? ProductId, string? ProductName,
    int? Quantity, decimal? Price);

public sealed record SaveOrderRequest(string? Customer, string? CreatedAt,
    List<SaveOrderLineRequest?>? Lines)
{
    public Order ToDomain(string id)
    {
        var order = Order.Create(id, Customer!, CreatedAt!);
        foreach (var line in Lines!)
            order.AddLine(line!.ProductId!, line.ProductName!, line.Price!.Value, line.Quantity!.Value);
        return order;
    }
}
