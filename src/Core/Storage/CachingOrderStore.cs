using Core.Abstractions;
using Core.Domain;

namespace Core.Storage;

public sealed class CachingOrderStore : IOrderStore
{
    private readonly IOrderStore _inner;

    private IReadOnlyList<Order>? _listCache;

    private readonly Dictionary<string, Order?> _byIdCache =
        new(StringComparer.OrdinalIgnoreCase);

    public CachingOrderStore(IOrderStore inner)
    {
        _inner = inner ?? throw new ArgumentNullException(nameof(inner));
    }

    public IReadOnlyList<Order> List()
    {
        return _listCache ??= _inner.List();
    }

    public Order? GetById(string id)
    {
        if (_byIdCache.TryGetValue(id, out Order? cached))
            return cached;

        Order? order = _inner.GetById(id);
        _byIdCache[id] = order;

        return order;
    }

    public void Add(Order item)
    {
        _inner.Add(item);
        ClearCache();
    }

    public void Update(Order item)
    {
        _inner.Update(item);
        ClearCache();
    }

    public bool Remove(string id)
    {
        bool removed = _inner.Remove(id);

        if (removed)
            ClearCache();

        return removed;
    }

    private void ClearCache()
    {
        _listCache = null;
        _byIdCache.Clear();
    }
}
