using Api.Contracts;
using Api.Validation;
using Core.Abstractions;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Api.Endpoints;

public static class OrderEndpoints
{
    public static void MapOrders(this WebApplication app)
    {
        var group = app.MapGroup("/api/orders").WithTags("Orders");
        group.MapGet("/", ListOrders).WithName("ListOrders")
            .WithDescription("Без параметрів повертає масив замовлень. З page, pageSize або search повертає об'єкт { items, total }. Нумерація сторінок з 1, pageSize від 1 до 100; total — кількість записів після пошуку, до пагінації.");
        group.MapGet("/{id}", GetOrder).WithName("GetOrder");
        group.MapPost("/", CreateOrder).WithName("CreateOrder")
            .AddEndpointFilter<OrderValidationFilter>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);
        group.MapPut("/{id}", ReplaceOrder).WithName("ReplaceOrder")
            .AddEndpointFilter<OrderValidationFilter>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);
        group.MapDelete("/{id}", DeleteOrder).WithName("DeleteOrder");
        group.MapGet("/{id}/total", GetTotal).WithName("GetOrderTotal");
    }

    private static async Task<Results<Ok<List<OrderDto>>, Ok<PagedOrdersDto>, ValidationProblem>> ListOrders(
        int? page, int? pageSize, string? search, IOrderStore store, CancellationToken ct)
    {
        int currentPage = page ?? 1;
        int size = pageSize ?? 20;
        var errors = new Dictionary<string, string[]>();
        if (currentPage < 1) errors["page"] = ["Номер сторінки має бути не меншим за 1."];
        if (size is < 1 or > 100) errors["pageSize"] = ["Розмір сторінки має бути від 1 до 100."];
        if (search is { Length: > 200 }) errors["search"] = ["Пошук — до 200 символів."];
        if (errors.Count > 0) return TypedResults.ValidationProblem(errors);

        var orders = await store.ListAsync(ct);
        var sorted = orders.OrderBy(o => o.Id, StringComparer.Ordinal);
        // Preserve the Lab 10 contract for clients that do not request pagination.
        if (page is null && pageSize is null && search is null)
            return TypedResults.Ok(sorted.Select(OrderDto.FromDomain).ToList());

        var term = search?.Trim();
        var matching = sorted.Where(o => string.IsNullOrEmpty(term)
            || o.Id.Contains(term, StringComparison.OrdinalIgnoreCase)
            || o.CustomerId.Contains(term, StringComparison.OrdinalIgnoreCase)
            || o.Lines.Any(line => line.ProductId.Contains(term, StringComparison.OrdinalIgnoreCase)
                || line.Name.Contains(term, StringComparison.OrdinalIgnoreCase))).ToList();
        long offset = ((long)currentPage - 1) * size;
        List<OrderDto> items = offset >= matching.Count ? [] : matching
            .Skip((int)offset).Take(size).Select(OrderDto.FromDomain).ToList();
        return TypedResults.Ok(new PagedOrdersDto(items, matching.Count));
    }

    private static async Task<Results<Ok<OrderDto>, NotFound>> GetOrder(
        string id, IOrderStore store, CancellationToken ct)
    {
        var order = await store.GetByIdAsync(id, ct);
        if (order is null) return TypedResults.NotFound();
        return TypedResults.Ok(OrderDto.FromDomain(order));
    }

    private static async Task<Created<OrderDto>> CreateOrder(
        SaveOrderRequest? request, IOrderStore store, CancellationToken ct)
    {
        // The endpoint filter has already checked the body and its fields.
        var order = request!.ToDomain(Guid.NewGuid().ToString("N"));
        await store.AddAsync(order, ct);
        return TypedResults.Created($"/api/orders/{order.Id}", OrderDto.FromDomain(order));
    }

    private static async Task<Results<Ok<OrderDto>, NotFound>> ReplaceOrder(
        string id, SaveOrderRequest? request, IOrderStore store, CancellationToken ct)
    {
        var existing = await store.GetByIdAsync(id, ct);
        if (existing is null) return TypedResults.NotFound();
        var replacement = request!.ToDomain(existing.Id);
        // DomainException propagates to the registered global exception handler.
        if (!await store.ReplaceDraftAsync(replacement, ct)) return TypedResults.NotFound();
        return TypedResults.Ok(OrderDto.FromDomain(replacement));
    }

    private static async Task<Results<NoContent, NotFound>> DeleteOrder(
        string id, IOrderStore store, CancellationToken ct)
    {
        if (!await store.RemoveAsync(id, ct)) return TypedResults.NotFound();
        return TypedResults.NoContent();
    }

    private static async Task<Results<Ok<OrderTotalDto>, NotFound>> GetTotal(
        string id, IOrderStore store, IConfiguration config, CancellationToken ct)
    {
        var order = await store.GetByIdAsync(id, ct);
        if (order is null) return TypedResults.NotFound();
        return TypedResults.Ok(new OrderTotalDto(order.Id, order.Total,
            config["Orders:Currency"] ?? "UAH"));
    }
}
