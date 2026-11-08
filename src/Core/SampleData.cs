using Core.Domain;

namespace Core;

public static class SampleData
{
    public static IEnumerable<Order> Orders()
    {
        for (int i = 1; i <= 18; i++)
        {
            Order order = Order.Create(
                $"DEMO-{i:000}",
                $"C-{(i % 6) + 1:000}",
                "2026-11-08");

            order.AddLine(
                $"P-{i:000}",
                $"Товар {i}",
                100m + i,
                1 + i % 3);

            if (i % 3 == 0)
                order.Confirm();

            yield return order;
        }
    }
}
