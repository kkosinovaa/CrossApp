namespace Core.Reports;

public sealed record CustomerOrderSummary(
    string CustomerId,
    string CustomerName,
    int OrderCount,
    decimal TotalAmount);
