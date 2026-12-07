using Core.Domain;

namespace Core.Reports;

public static class ReportService
{
    public static IReadOnlyList<CustomerTotalLine> TopCustomers(
        IEnumerable<Order> source, int n = 5)
    {
        ArgumentNullException.ThrowIfNull(source);
        return source
            .GroupBy(o => o.CustomerId, StringComparer.Ordinal)
            .Select(g => new CustomerTotalLine(g.Key, g.Count(), g.Sum(o => o.Total)))
            .OrderByDescending(x => x.Total)
            .ThenBy(x => x.CustomerId, StringComparer.Ordinal)
            .Take(Math.Max(0, n))
            .ToList();
    }

    public static IReadOnlyList<OrderReportLine> HighValueOrders(
        IEnumerable<Order> source, decimal threshold)
    {
        ArgumentNullException.ThrowIfNull(source);
        return source
            .Where(o => o.Total > threshold)
            .OrderByDescending(o => o.Total)
            .ThenBy(o => o.Id, StringComparer.Ordinal)
            .Select(o => new OrderReportLine(
                o.Id, o.CustomerId, o.Total, o.Status.ToString()))
            .ToList();
    }

    public static IReadOnlyList<GroupSummary> ByStatus(IEnumerable<Order> source)
    {
        ArgumentNullException.ThrowIfNull(source);
        return source
            .GroupBy(o => o.Status)
            .Select(g => new GroupSummary(
                g.Key.ToString(), g.Count(), g.Sum(o => o.Total)))
            .OrderByDescending(x => x.TotalAmount)
            .ThenBy(x => x.Key, StringComparer.Ordinal)
            .ToList();
    }

    public static (int Items, decimal Total, decimal Average, decimal Max) Totals(
        IEnumerable<Order> source)
    {
        ArgumentNullException.ThrowIfNull(source);
        var list = source.ToList();
        if (list.Count == 0)
            return (0, 0m, 0m, 0m);

        return (
            list.Count,
            list.Sum(o => o.Total),
            list.Average(o => o.Total),
            list.Max(o => o.Total));
    }

    public static DeferredExecutionResult DeferredDemo(IEnumerable<Order> orders)
    {
        ArgumentNullException.ThrowIfNull(orders);
        var source = orders.ToList();
        var query = source.Where(o => o.Total > 250m);

        int before = query.Count();
        Order added = Order.Create("LAB07-TEMP", "C-999", "2026-11-23");
        added.AddLine("P-999", "Тестова позиція", 1000m, 1);
        source.Add(added);
        int after = query.Count();

        var snapshot = query.ToList();
        source.Clear();
        return new DeferredExecutionResult(before, after, snapshot.Count);
    }
}
