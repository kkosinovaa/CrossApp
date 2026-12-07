using System.Globalization;
using Core.Domain;

namespace Api.Contracts;

public sealed record SaveOrderLineRequest(string? ProductId, string? ProductName,
    int? Quantity, decimal? Price);

public sealed record SaveOrderRequest(string? Customer, string? CreatedAt,
    List<SaveOrderLineRequest?>? Lines)
{
    public bool TryValidate(out Dictionary<string, string[]> errors)
    {
        errors = new Dictionary<string, string[]>();
        if (string.IsNullOrWhiteSpace(Customer) || Customer.Length > 100)
            errors["customer"] = ["ID клієнта обов'язковий, до 100 символів."];
        if (!DateOnly.TryParseExact(CreatedAt, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out _))
            errors["createdAt"] = ["Вкажіть дату у форматі yyyy-MM-dd."];
        if (Lines is null || Lines.Count == 0 || Lines.Count > 1000)
        {
            errors["lines"] = ["Замовлення має містити від 1 до 1000 позицій."];
        }
        else
        {
            for (int i = 0; i < Lines.Count; i++)
            {
                var line = Lines[i];
                string key = $"lines[{i}]";
                if (line is null)
                {
                    errors[key] = ["Позиція не може бути порожньою."];
                    continue;
                }
                if (string.IsNullOrWhiteSpace(line.ProductId) || line.ProductId.Length > 100)
                    errors[$"{key}.productId"] = ["ID товару обов'язковий, до 100 символів."];
                if (string.IsNullOrWhiteSpace(line.ProductName) || line.ProductName.Length > 200)
                    errors[$"{key}.productName"] = ["Назва товару обов'язкова, до 200 символів."];
                if (line.Quantity is null or <= 0 or > 1000000)
                    errors[$"{key}.quantity"] = ["Кількість має бути від 1 до 1000000."];
                if (line.Price is null or <= 0 or > 1000000000m)
                    errors[$"{key}.price"] = ["Ціна має бути більшою за 0 і не перевищувати 1000000000."];
            }
        }
        return errors.Count == 0;
    }

    public Order ToDomain(string id)
    {
        var order = Order.Create(id, Customer!, CreatedAt!);
        foreach (var line in Lines!)
            order.AddLine(line!.ProductId!, line.ProductName!, line.Price!.Value, line.Quantity!.Value);
        return order;
    }
}
