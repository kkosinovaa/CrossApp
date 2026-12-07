using Core.Abstractions;
using Core.Domain;

namespace Core.Storage;

public sealed class InMemoryOrderStore : IOrderStore
{
    private readonly Dictionary<string, Order> _items;
    private readonly object _gate = new();

    public InMemoryOrderStore(IEnumerable<Order>? seed = null)
    {
        _items = (seed ?? []).ToDictionary(order => order.Id,
            StringComparer.OrdinalIgnoreCase);
    }

    public IReadOnlyList<Order> List()
    {
        lock (_gate) return _items.Values.ToList();
    }

    public Order? GetById(string id)
    {
        lock (_gate) return _items.GetValueOrDefault(id);
    }

    public void Add(Order item)
    {
        ArgumentNullException.ThrowIfNull(item);
        lock (_gate)
        {
            if (!_items.TryAdd(item.Id, item))
                throw new DomainException($"Замовлення з id={item.Id} уже існує.");
        }
    }

    public void Update(Order item)
    {
        ArgumentNullException.ThrowIfNull(item);
        lock (_gate)
        {
            if (!_items.ContainsKey(item.Id))
                throw new DomainException($"Замовлення з id={item.Id} не знайдено.");
            _items[item.Id] = item;
        }
    }

    public bool Remove(string id)
    {
        lock (_gate) return _items.Remove(id);
    }

    public Task<bool> ReplaceDraftAsync(Order item, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(item);
        lock (_gate)
        {
            ct.ThrowIfCancellationRequested();
            if (!_items.TryGetValue(item.Id, out var existing))
                return Task.FromResult(false);
            if (existing.Status != OrderStatus.Draft)
                throw new DomainException("Змінювати можна лише чернетку замовлення.");
            _items[item.Id] = item;
            return Task.FromResult(true);
        }
    }
}
