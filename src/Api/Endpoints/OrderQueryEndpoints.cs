using Core.Abstractions;
using Core.Domain;
using CrossApp.Contracts;

namespace Api.Endpoints;

public static class OrderQueryEndpoints
{
    public static IEndpointRouteBuilder MapOrderQuery(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/orders/query", QueryAsync).WithName("QueryOrders");
        return endpoints;
    }

    private static async Task<IResult> QueryAsync(
        IOrderStore store, CancellationToken ct, string? search = null,
        string? sort = null, int page = 1, int pageSize = 20)
    {
        if (page < 1 || pageSize < 1 || pageSize > 100 || (long)(page - 1) * pageSize > int.MaxValue)
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["page"] = ["Некоректна пагінація."] });
        sort = string.IsNullOrWhiteSpace(sort) ? "date-desc" : sort;
        if (sort is not ("date-desc" or "date-asc" or "total-desc" or "total-asc" or "customer-asc"))
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["sort"] = ["Невідоме сортування."] });
        IEnumerable<Order> orders = await store.ListAsync(ct);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            orders = orders.Where(x => x.Id.Contains(term, StringComparison.OrdinalIgnoreCase)
                || x.CustomerId.Contains(term, StringComparison.OrdinalIgnoreCase)
                || x.Lines.Any(l => l.Name.Contains(term, StringComparison.OrdinalIgnoreCase)
                    || l.ProductId.Contains(term, StringComparison.OrdinalIgnoreCase)));
        }
        var filtered = orders.ToList();
        IOrderedEnumerable<Order> sorted = sort switch
        {
            "date-asc" => filtered.OrderBy(x => x.Date, StringComparer.Ordinal),
            "total-desc" => filtered.OrderByDescending(x => x.Total),
            "total-asc" => filtered.OrderBy(x => x.Total),
            "customer-asc" => filtered.OrderBy(x => x.CustomerId, StringComparer.OrdinalIgnoreCase),
            _ => filtered.OrderByDescending(x => x.Date, StringComparer.Ordinal)
        };
        ct.ThrowIfCancellationRequested();
        var items = sorted.ThenBy(x => x.Id, StringComparer.Ordinal)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(x => new OrderReadDto(x.Id, x.CustomerId, x.Date, x.Status.ToString(), x.Total,
                x.Lines.Select(l => new OrderLineReadDto(l.ProductId, l.Name, l.Price, l.Quantity)).ToList()))
            .ToList();
        return Results.Ok(new OrderQueryResult(items, filtered.Count, page, pageSize));
    }
}