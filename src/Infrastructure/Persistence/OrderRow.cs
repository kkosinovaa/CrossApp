namespace Infrastructure.Persistence;

public sealed class OrderRow
{
    public string Id { get; set; } = "";
    public string CustomerId { get; set; } = "";
    public string Date { get; set; } = "";
    public string Status { get; set; } = "Draft";

    public List<OrderLineRow> Lines { get; set; } = [];
}