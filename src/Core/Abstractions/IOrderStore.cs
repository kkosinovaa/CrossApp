using Core.Domain;

namespace Core.Abstractions;

public interface IOrderStore
{
    IReadOnlyList<Order> List();
    Order? GetById(string id);
    void Add(Order item);
    void Update(Order item);
    bool Remove(string id);

    // In-memory operations complete immediately. A future EF Core store can
    // override these members with actual asynchronous database operations.
    Task<IReadOnlyList<Order>> ListAsync(CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        return Task.FromResult(List());
    }

    Task<Order?> GetByIdAsync(string id, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        return Task.FromResult(GetById(id));
    }

    Task AddAsync(Order item, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        Add(item);
        return Task.CompletedTask;
    }

    Task<bool> ReplaceDraftAsync(Order item, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        var existing = GetById(item.Id);
        if (existing is null) return Task.FromResult(false);
        if (existing.Status != OrderStatus.Draft)
            throw new DomainException("Змінювати можна лише чернетку замовлення.");
        Update(item);
        return Task.FromResult(true);
    }

    Task<bool> RemoveAsync(string id, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        return Task.FromResult(Remove(id));
    }
}
