using System.Text.Json;
using Core;
using Core.Abstractions;
using Core.Domain;
using Core.Events;
using Core.Reports;
using Core.Services;
using Core.Storage;
using Xunit;

namespace Core.Tests;

public sealed class Lab08Tests
{
    private static Order Make(string id, string customer, decimal price)
    {
        var order = Order.Create(id, customer, "2026-12-08");
        order.AddLine("P-001", "Кава", price, 1);
        return order;
    }

    [Fact]
    public void InvalidQuantity_KeepsTotal()
    {
        var store = new InMemoryOrderStore();
        var service = new OrderService(store);
        var order = service.CreateOrder("C-001", "2026-12-08");
        service.AddLine(order.Id, "P-001", "Кава", 100m, 2);
        Assert.ThrowsAny<ArgumentException>(() => service.AddLine(order.Id, "P-002", "Чай", 50m, 0));
        Assert.Equal(200m, store.GetById(order.Id)!.Total);
        Assert.Single(order.Lines);
    }

    [Fact]
    public void ConfirmedOrder_CannotBeChanged()
    {
        var order = Make("O-001", "C-001", 100m);
        order.Confirm();
        Assert.Throws<DomainException>(() => order.AddLine("P-002", "Чай", 50m, 1));
        Assert.Equal(100m, order.Total);
    }

    [Fact]
    public void Create_RaisesExactlyOneEvent()
    {
        var service = new OrderService(new InMemoryOrderStore());
        var events = new List<OrderChangedEventArgs>();
        service.Changed += (_, e) => events.Add(e);
        service.CreateOrder("C-001", "2026-12-08");
        Assert.Equal(OrderChangeKind.OrderCreated, Assert.Single(events).Kind);
    }

    [Theory]
    [InlineData(150, 1)]
    [InlineData(250, 0)]
    public void Report_FiltersByTotal(int threshold, int expected)
    {
        Order[] orders = [Make("O-001", "C-001", 100m), Make("O-002", "C-002", 200m)];
        Assert.Equal(expected, ReportService.HighValueOrders(orders, threshold).Count);
    }

    [Fact]
    public void TopCustomers_IsDeterministic()
    {
        Order[] orders = [Make("O-002", "C-002", 100m), Make("O-001", "C-001", 100m)];
        Assert.Equal(new[] { "C-001", "C-002" }, ReportService.TopCustomers(orders, 2).Select(x => x.CustomerId));
    }

    [Fact]
    public async Task CancelledImport_ThrowsAndKeepsStoreEmpty()
    {
        using var cts = new CancellationTokenSource();
        cts.Cancel();
        var service = new OrderService(new InMemoryOrderStore());
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => service.ImportAsync(new JsonOrderImporter(), "unused.json", cts.Token));
        Assert.Empty(service.All());
    }

    [Fact]
    public async Task Import_IsIdempotentAndRaisesEventsOnce()
    {
        var service = new OrderService(new InMemoryOrderStore());
        int events = 0;
        service.Changed += (_, _) => events++;
        var importer = new MemoryImporter(Make("O-001", "C-001", 100m));
        Assert.Equal(1, await service.ImportAsync(importer, "unused.json"));
        Assert.Equal(0, await service.ImportAsync(importer, "unused.json"));
        Assert.Equal(1, events);
        Assert.Single(service.All());
    }

    [Fact]
    public async Task JsonImporter_ReadsAndRejectsInvalidRecord()
    {
        string path = Path.GetTempFileName();
        try
        {
            var importer = new JsonOrderImporter();
            await File.WriteAllTextAsync(path, JsonSerializer.Serialize(new[] { Make("O-001", "C-001", 100m).ToDto() }));
            Assert.Equal(100m, Assert.Single(await importer.LoadAsync(path)).Total);
            await File.WriteAllTextAsync(path, "[{\"id\":\"\"}]");
            var ex = await Assert.ThrowsAsync<DomainException>(() => importer.LoadAsync(path));
            Assert.Contains("1", ex.Message);
        }
        finally { File.Delete(path); }
    }

    private sealed class MemoryImporter(Order order) : IOrderImporter
    {
        public Task<IReadOnlyList<Order>> LoadAsync(string path, CancellationToken ct = default)
        {
            ct.ThrowIfCancellationRequested();
            return Task.FromResult<IReadOnlyList<Order>>(new[] { order });
        }
    }
}
