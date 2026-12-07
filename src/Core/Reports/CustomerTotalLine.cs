namespace Core.Reports;

public sealed record CustomerTotalLine(string CustomerId, int OrderCount, decimal Total);
