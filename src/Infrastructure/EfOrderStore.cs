using Core;
using Core.Abstractions;
using Core.Domain;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.Sqlite;

namespace Infrastructure;

public sealed class EfOrderStore(AppDbContext db) : IOrderStore
{
    private static Order ToDomain(OrderRow row)
    {
        var order = Order.Create(
            row.Id,
            row.CustomerId,
            row.Date);

        foreach (var line in row.Lines.OrderBy(x => x.Id))
        {
            order.AddLine(
                line.ProductId,
                line.Name,
                line.Price,
                line.Quantity);
        }

        var status = Enum.Parse<OrderStatus>(row.Status);

        if (status != OrderStatus.Draft)
            order.ChangeStatus(status);

        return order;
    }

    private static OrderLineRow ToLineRow(
        OrderLine line, string orderId)
    {
        return new OrderLineRow
        {
            OrderId = orderId,
            ProductId = line.ProductId,
            Name = line.Name,
            Quantity = line.Quantity,
            Price = line.Price
        };
    }

    private static OrderRow ToRow(Order order)
    {
        return new OrderRow
        {
            Id = order.Id,
            CustomerId = order.CustomerId,
            Date = order.Date,
            Status = order.Status.ToString(),
            Lines = order.Lines
                .Select(x => ToLineRow(x, order.Id))
                .ToList()
        };
    }

    public IReadOnlyList<Order> List()
    {
        return db.Orders
            .AsNoTracking()
            .Include(x => x.Lines)
            .OrderBy(x => x.Id)
            .AsEnumerable()
            .Select(ToDomain)
            .ToList();
    }

    public Order? GetById(string id)
    {
        var row = db.Orders
            .AsNoTracking()
            .Include(x => x.Lines)
            .SingleOrDefault(x => x.Id == id);

        return row is null ? null : ToDomain(row);
    }

    public void Add(Order item)
    {
        ArgumentNullException.ThrowIfNull(item);

        if (db.Orders.Any(x => x.Id == item.Id))
            throw new DomainException(
                $"Замовлення з id={item.Id} уже існує.");

        db.Orders.Add(ToRow(item));

        try
        {
            db.SaveChanges();
        }
        catch (DbUpdateException ex) when
            (ex.InnerException is SqliteException sql &&
             sql.SqliteExtendedErrorCode is 1555 or 2067)
        {
            throw new DomainException(
                $"Замовлення з id={item.Id} уже існує.");
        }
    }

    private void ApplyChanges(OrderRow row, Order item)
    {
        row.CustomerId = item.CustomerId;
        row.Date = item.Date;
        row.Status = item.Status.ToString();

        db.Entry(row)
            .Property(x => x.Status)
            .IsModified = true;

        row.Lines.Clear();

        foreach (var line in item.Lines)
        {
            row.Lines.Add(ToLineRow(line, row.Id));
        }
    }

    public void Update(Order item)
    {
        ArgumentNullException.ThrowIfNull(item);

        var row = db.Orders
            .Include(x => x.Lines)
            .SingleOrDefault(x => x.Id == item.Id);

        if (row is null)
            throw new DomainException(
                $"Замовлення з id={item.Id} не знайдено.");

        ApplyChanges(row, item);

        db.SaveChanges();
    }

    public bool Remove(string id)
    {
        var row = db.Orders
            .SingleOrDefault(x => x.Id == id);

        if (row is null)
            return false;

        db.Orders.Remove(row);
        db.SaveChanges();

        return true;
    }

    public async Task<bool> ReplaceDraftAsync(
        Order item,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(item);

        var row = await db.Orders
            .Include(x => x.Lines)
            .SingleOrDefaultAsync(
                x => x.Id == item.Id, ct);

        if (row is null)
            return false;

        if (row.Status != nameof(OrderStatus.Draft))
            throw new DomainException(
                "Змінювати можна лише чернетку замовлення.");

        ApplyChanges(row, item);

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new DomainException(
                "Замовлення було змінене іншим запитом.");
        }

        return true;
    }
}