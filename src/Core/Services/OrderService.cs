using Core.Abstractions;
using Core.Domain;

namespace Core.Services;

public sealed class OrderService
{
    private readonly IOrderStore _store;

    public OrderService(IOrderStore store)
    {
        _store = store ?? throw new ArgumentNullException(nameof(store));
    }

    public Order CreateOrder(string customerId, string date)
    {
        string id = Guid.NewGuid().ToString("N")[..8];

        Order order = Order.Create(id, customerId, date);
        _store.Add(order);

        return order;
    }

    public void AddLine(
        string orderId,
        string productId,
        string name,
        decimal price,
        int quantity)
    {
        Order order = _store.GetById(orderId)
            ?? throw new InvalidOperationException(
                $"Замовлення з id={orderId} не знайдено.");

        order.AddLine(productId, name, price, quantity);
        _store.Update(order);
    }

    public void Confirm(string orderId)
    {
        Order order = _store.GetById(orderId)
            ?? throw new InvalidOperationException(
                $"Замовлення з id={orderId} не знайдено.");

        order.Confirm();
        _store.Update(order);
    }

    public IReadOnlyList<Order> All()
    {
        return _store.List();
    }

    public Order? Find(string id)
    {
        return _store.GetById(id);
    }

    public IReadOnlyList<Order> Search(Func<Order, bool> predicate)
    {
        ArgumentNullException.ThrowIfNull(predicate);

        return _store.List()
            .Where(predicate)
            .ToList();
    }
}
