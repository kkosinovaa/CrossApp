using Core.Abstractions;
using Core.Domain;

namespace Core.Storage;

public sealed class InMemoryOrderStore : IOrderStore
{
    private readonly Dictionary<string, Order> _items;

    public InMemoryOrderStore(IEnumerable<Order>? seed = null)
    {
        _items = (seed ?? []).ToDictionary(
            order => order.Id,
            StringComparer.OrdinalIgnoreCase);
    }

    public IReadOnlyList<Order> List()
    {
        return _items.Values.ToList();
    }

    public Order? GetById(string id)
    {
        return _items.GetValueOrDefault(id);
    }

    public void Add(Order item)
    {
        ArgumentNullException.ThrowIfNull(item);

        if (_items.ContainsKey(item.Id))
            throw new InvalidOperationException(
                $"Замовлення з id={item.Id} уже існує.");

        _items.Add(item.Id, item);
    }

    public void Update(Order item)
    {
        ArgumentNullException.ThrowIfNull(item);

        if (!_items.ContainsKey(item.Id))
            throw new InvalidOperationException(
                $"Замовлення з id={item.Id} не знайдено.");

        _items[item.Id] = item;
    }

    public bool Remove(string id)
    {
        return _items.Remove(id);
    }
}
