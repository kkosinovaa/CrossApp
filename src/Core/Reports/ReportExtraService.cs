using System.Diagnostics;
using Core.Domain;

namespace Core.Reports;

public static class ReportExtraService
{
    // Додаткове №1: клієнти без замовлень залишаються в результаті.
    public static IReadOnlyList<CustomerOrderSummary> CustomerOrders(
        IEnumerable<Customer> customers,
        IEnumerable<Order> orders)
    {
        ArgumentNullException.ThrowIfNull(customers);
        ArgumentNullException.ThrowIfNull(orders);

        return customers
            .GroupJoin(
                orders,
                customer => customer.Id,
                order => order.CustomerId,
                (customer, group) => new CustomerOrderSummary(
                    customer.Id,
                    customer.Name,
                    group.Count(),
                    group.Sum(o => o.Total)),
                StringComparer.Ordinal)
            .OrderByDescending(x => x.TotalAmount)
            .ThenBy(x => x.CustomerId, StringComparer.Ordinal)
            .ToList();
    }

    // Додаткове №2: власний TopBy<T,TKey> використовується у двох звітах.
    public static IReadOnlyList<CustomerTotalLine> TopCustomersViaExtension(
        IEnumerable<Order> orders, int n)
    {
        ArgumentNullException.ThrowIfNull(orders);
        return orders
            .GroupBy(o => o.CustomerId, StringComparer.Ordinal)
            .Select(g => new CustomerTotalLine(g.Key, g.Count(), g.Sum(o => o.Total)))
            .TopBy(x => x.Total, n, x => x.CustomerId);
    }

    public static IReadOnlyList<OrderReportLine> TopOrdersViaExtension(
        IEnumerable<Order> orders, int n)
    {
        ArgumentNullException.ThrowIfNull(orders);
        return orders
            .Select(o => new OrderReportLine(
                o.Id, o.CustomerId, o.Total, o.Status.ToString()))
            .TopBy(x => x.Total, n, x => x.OrderId);
    }

    // Додаткове №3: синтаксис запитів LINQ (from/group/into/orderby/select).
    public static IReadOnlyList<GroupSummary> ByStatusQuerySyntax(
        IEnumerable<Order> orders)
    {
        ArgumentNullException.ThrowIfNull(orders);
        return (
            from order in orders
            group order by order.Status into g
            orderby g.Sum(o => o.Total) descending, g.Key
            select new GroupSummary(
                g.Key.ToString(), g.Count(), g.Sum(o => o.Total))
        ).ToList();
    }

    // Додаткове №4: рівнозначні результати, різна вартість матеріалізації.
    public static BenchmarkResult Benchmark(int count = 100000)
    {
        if (count <= 0) throw new ArgumentOutOfRangeException(nameof(count));

        var source = new List<Order>(count);
        for (int i = 1; i <= count; i++)
        {
            Order order = Order.Create(
                $"BENCH-{i:000000}",
                $"C-{(i % 20) + 1:000}",
                "2026-11-23");
            order.AddLine("BENCH-P", "Тестовий товар", 100m + i % 500, 1);
            source.Add(order);
        }

        // Прогрів JIT, щоб знизити вплив першого виклику.
        decimal SumStreaming() => source
            .Where(o => o.Total > 250m)
            .Select(o => o.Total)
            .Sum();

        decimal SumMaterialized() => source
            .Where(o => o.Total > 250m)
            .ToList()
            .Select(o => o.Total)
            .Sum();

        _ = SumStreaming();
        _ = SumMaterialized();

        const int runs = 5;
        double streamingTime = 0;
        double materializedTime = 0;
        decimal streamingSum = 0;
        decimal materializedSum = 0;

        for (int i = 0; i < runs; i++)
        {
            var sw = Stopwatch.StartNew();
            streamingSum = SumStreaming();
            sw.Stop();
            streamingTime += sw.Elapsed.TotalMilliseconds;

            sw.Restart();
            materializedSum = SumMaterialized();
            sw.Stop();
            materializedTime += sw.Elapsed.TotalMilliseconds;
        }

        return new BenchmarkResult(
            count,
            streamingTime / runs,
            materializedTime / runs,
            streamingSum,
            materializedSum);
    }
}
