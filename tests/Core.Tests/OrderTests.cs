using Core;
using Core.Abstractions;
using Core.Domain;
using Core.Events;
using Core.Reports;
using Core.Services;
using Core.Storage;
using Xunit;

namespace Core.Tests;

public sealed class OrderTests
{
    private static Order Make(string id = "O-1", string customer = "C-1", decimal price = 25m)
    {
        var order = Order.Create(id, customer, "2026-12-07");
        order.AddLine("P-1", "Товар", price, 2);
        return order;
    }

    [Fact]
    public void Total_SumsAllLines()
    {
        var order = Make();
        order.AddLine("P-2", "Другий товар", 10m, 3);
        Assert.Equal(80m, order.Total);
    }

    [Fact]
    public void ConfirmedOrder_RejectsAdditionalLine()
    {
        var order = Make();
        order.Confirm();
        Assert.Throws<DomainException>(() => order.AddLine("P-2", "Товар", 10m, 1));
        Assert.Single(order.Lines);
        Assert.Equal(50m, order.Total);
    }

    [Fact]
    public void CreateOrder_RaisesChangedOnce()
    {
        var service = new OrderService(new InMemoryOrderStore());
        var events = new List<OrderChangedEventArgs>();
        service.Changed += (_, e) => events.Add(e);
        var order = service.CreateOrder("C-1", "2026-12-07");
        var evt = Assert.Single(events);
        Assert.Equal(order.Id, evt.OrderId);
        Assert.Equal(OrderChangeKind.OrderCreated, evt.Kind);
    }

    [Fact]
    public void TopCustomers_TieUsesCustomerId()
    {
        var result = ReportService.TopCustomers([Make("O-2", "C-2"), Make("O-1", "C-1")]);
        Assert.Equal(new[] { "C-1", "C-2" }, result.Select(x => x.CustomerId).ToArray());
    }

    [Fact]
    public async Task ListAsync_CancelledToken_Throws()
    {
        IOrderStore store = new InMemoryOrderStore();
        using var cts = new CancellationTokenSource();
        cts.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () => { await store.ListAsync(cts.Token); });
    }

    [Fact]
    public async Task Store_CrudAndReplacement_Work()
    {
        IOrderStore store = new InMemoryOrderStore();
        await store.AddAsync(Make());
        Assert.Equal(50m, (await store.GetByIdAsync("O-1"))!.Total);
        Assert.True(await store.ReplaceDraftAsync(Make(price: 40m)));
        Assert.Equal(80m, (await store.GetByIdAsync("O-1"))!.Total);
        Assert.True(await store.RemoveAsync("O-1"));
        Assert.Null(await store.GetByIdAsync("O-1"));
        Assert.False(await store.ReplaceDraftAsync(Make()));
    }

    [Fact]
    public async Task ReplaceDraft_RejectsConfirmedOrder()
    {
        var order = Make();
        order.Confirm();
        IOrderStore store = new InMemoryOrderStore([order]);
        await Assert.ThrowsAsync<DomainException>(async () => { await store.ReplaceDraftAsync(Make(price: 40m)); });
        Assert.Equal(OrderStatus.Confirmed, (await store.GetByIdAsync("O-1"))!.Status);
        Assert.Equal(50m, (await store.GetByIdAsync("O-1"))!.Total);
    }
}
