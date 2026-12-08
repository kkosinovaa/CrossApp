using Core.Abstractions;
using Core.Events;

namespace Core.Services;

public sealed partial class OrderService
{
    public async Task<int> ImportAsync(IOrderImporter importer, string path, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(importer);
        ct.ThrowIfCancellationRequested();
        var orders = await importer.LoadAsync(path, ct);
        int added = 0;
        foreach (var order in orders)
        {
            ct.ThrowIfCancellationRequested();
            if (_store.GetById(order.Id) is not null) continue;
            _store.Add(order);
            OnChanged(order, OrderChangeKind.OrderCreated);
            added++;
        }
        return added;
    }
}
