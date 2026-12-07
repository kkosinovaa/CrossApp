using Api.Contracts;
using Core;
using Core.Abstractions;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Api.Endpoints;

public static class OrderEndpoints
{
    public static void MapOrders(this WebApplication app)
    {
        var group = app.MapGroup("/api/orders").WithTags("Orders");
        group.MapGet("/", ListOrders).WithName("ListOrders");
        group.MapGet("/{id}", GetOrder).WithName("GetOrder");
        group.MapPost("/", CreateOrder).WithName("CreateOrder")
            .ProducesProblem(StatusCodes.Status409Conflict);
        group.MapPut("/{id}", ReplaceOrder).WithName("ReplaceOrder")
            .ProducesProblem(StatusCodes.Status409Conflict);
        group.MapDelete("/{id}", DeleteOrder).WithName("DeleteOrder");
        group.MapGet("/{id}/total", GetTotal).WithName("GetOrderTotal");
    }

    private static async Task<Ok<List<OrderDto>>> ListOrders(IOrderStore store, CancellationToken ct)
    {
        var orders = await store.ListAsync(ct);
        return TypedResults.Ok(orders.OrderBy(o => o.Id, StringComparer.Ordinal)
            .Select(OrderDto.FromDomain).ToList());
    }

    private static async Task<Results<Ok<OrderDto>, NotFound>> GetOrder(
        string id, IOrderStore store, CancellationToken ct)
    {
        var order = await store.GetByIdAsync(id, ct);
        if (order is null) return TypedResults.NotFound();
        return TypedResults.Ok(OrderDto.FromDomain(order));
    }

    private static async Task<Results<Created<OrderDto>, ValidationProblem, ProblemHttpResult>> CreateOrder(
        SaveOrderRequest? request, IOrderStore store, CancellationToken ct)
    {
        if (request is null) return MissingBody();
        if (!request.TryValidate(out var errors)) return TypedResults.ValidationProblem(errors);
        var order = request.ToDomain(Guid.NewGuid().ToString("N"));
        try { await store.AddAsync(order, ct); }
        catch (DomainException ex) { return Conflict(ex); }
        return TypedResults.Created($"/api/orders/{order.Id}", OrderDto.FromDomain(order));
    }

    private static async Task<Results<Ok<OrderDto>, NotFound, ValidationProblem, ProblemHttpResult>> ReplaceOrder(
        string id, SaveOrderRequest? request, IOrderStore store, CancellationToken ct)
    {
        if (request is null) return MissingBody();
        if (!request.TryValidate(out var errors)) return TypedResults.ValidationProblem(errors);
        // Keep the original identifier; only a Draft order may be changed.
        var existing = await store.GetByIdAsync(id, ct);
        if (existing is null) return TypedResults.NotFound();
        var replacement = request.ToDomain(existing.Id);
        try
        {
            if (!await store.ReplaceDraftAsync(replacement, ct)) return TypedResults.NotFound();
        }
        catch (DomainException ex) { return Conflict(ex); }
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

    private static ValidationProblem MissingBody() => TypedResults.ValidationProblem(
        new Dictionary<string, string[]> { ["body"] = ["Тіло запиту обов'язкове."] });

    private static ProblemHttpResult Conflict(DomainException ex) => TypedResults.Problem(
        title: "Порушення бізнес-правила", detail: ex.Message,
        statusCode: StatusCodes.Status409Conflict);
}
