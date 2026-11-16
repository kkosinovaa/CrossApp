
using Cli.Notifications;
using Core;
using Core.Abstractions;
using Core.Domain;
using Core.Dto;
using Core.Events;
using Core.Import;
using Core.Services;
using Core.Storage;

if (args.Contains("--lab06"))
{
    RunLab06(args);
    return;
}

if (args.Length > 0 && args[0] == "--lab04")
{
    RunLab04();
    return;
}

if (args.Length == 0 || args.Contains("--lab05") ||
    args.Contains("--file") || args.Contains("--cache"))
{
    RunLab05(args);
    return;
}

string path = args.Length > 0
    ? args[0]
    : Path.Combine("data", "sample.csv");

if (!File.Exists(path))
{
    Console.WriteLine($"Файл не знайдено: {Path.GetFullPath(path)}");
    return;
}

ImportResult<OrderDomainDto> result =
    Path.GetExtension(path).ToLowerInvariant() switch
    {
        ".csv" => OrderCsvImporter.Load(path),
        ".json" => OrderJsonImporter.Load(path),
        var ext => new ImportResult<OrderDomainDto>(
            [], [$"Непідтримуваний формат: {ext}"])
    };

int accepted = result.Items.Count;
int skipped = result.Errors.Count;
int total = accepted + skipped;
double errorRate = total > 0 ? (double)skipped / total * 100 : 0;

Console.WriteLine(
    $"Статистика імпорту: усього {total} | прийнято {accepted} | пропущено {skipped} | помилок {errorRate:F1}%");

foreach (OrderDomainDto item in result.Items.Take(5))
{
    switch (item)
    {
        case CustomerDto c:
            Console.WriteLine($"[Клієнт] {c.Id} {c.Name} {c.Phone}");
            break;

        case ProductDto p:
            Console.WriteLine($"[Товар] {p.Id} {p.Name} {p.Price:F2} грн");
            break;

        case OrderDto o:
            Console.WriteLine(
                $"[Замовлення] {o.Id} Клієнт: {o.CustomerId} Дата: {o.Date}");
            break;

        case OrderLineDto l:
            Console.WriteLine(
                $"[Рядок] Зам: {l.OrderId} Товар: {l.ProductId} К-ть: {l.Quantity}");
            break;
    }
}

foreach (string error in result.Errors)
    Console.WriteLine($"Помилка: {error}");

static void RunLab06(string[] args)
{
    Console.WriteLine("=== Лабораторна робота 6 ===");

    IOrderStore baseStore = StoreFactory.Create(args);

    IOrderStore store = args.Contains("--cache")
        ? new CachingOrderStore(baseStore)
        : baseStore;

    OrderService service = new(store);

    Console.WriteLine($"Сховище: {baseStore.GetType().Name}");
    Console.WriteLine(
        $"Кеш: {(args.Contains("--cache") ? "увімкнено" : "вимкнено")}");

    string logPath = Path.Combine(
        AppContext.BaseDirectory, "logs", "app.log");

    Directory.CreateDirectory(Path.GetDirectoryName(logPath)!);
    File.WriteAllText(logPath, string.Empty);

    void OnOrderChanged(object? sender, OrderChangedEventArgs e)
    {
        string line =
            $"{e.At:HH:mm:ss} {e.Kind,-15} {e.OrderId} " +
            $"| позицій: {e.LinesCount} | сума: {e.Total:F2} грн";

        Console.WriteLine(line);
        File.AppendAllText(logPath, line + Environment.NewLine);
    }

    service.Changed += OnOrderChanged;

    int changes = 0;
    service.Changed += (_, _) => changes++;

    Console.WriteLine();
    Console.WriteLine("=== Успішні операції ===");

    Order order = service.CreateOrder("C-001", "2026-11-16");

    service.AddLine(
        order.Id, "P-001", "Ноутбук", 25000m, 1);

    service.AddLine(
        order.Id, "P-002", "Мишка", 750m, 2);

    service.Confirm(order.Id);

    Console.WriteLine($"Подій отримано: {changes}");

    Console.WriteLine();
    Console.WriteLine("=== Відписка від події ===");

    service.Changed -= OnOrderChanged;

    Console.WriteLine("Обробник логування відписано.");

    Order anotherOrder = service.CreateOrder(
        "C-002", "2026-11-16");

    Console.WriteLine(
        $"Нове замовлення створено: {anotherOrder.Id}");

    Console.WriteLine($"Подій отримано: {changes}");

    Console.WriteLine();
    Console.WriteLine("=== Сценарії відмови ===");

    TryDo("Неіснуюче замовлення", () =>
        service.Confirm("UNKNOWN-999"));

    TryDo("Додавання після підтвердження", () =>
        service.AddLine(
            order.Id, "P-003", "Клавіатура", 1200m, 1));

    Console.WriteLine($"Подій після помилок: {changes}");

    Console.WriteLine();
    Console.WriteLine("=== Пошук через Func ===");

    IReadOnlyList<Order> expensiveOrders = service.Search(
        current => current.Total >= 1000m);

    Console.WriteLine(
        $"Замовлень на суму від 1000 грн: {expensiveOrders.Count}");

    Console.WriteLine();
    Console.WriteLine("=== Підсумок основного завдання ===");

    Console.WriteLine($"Усього замовлень: {service.All().Count}");
    Console.WriteLine($"Подій отримано: {changes}");
    Console.WriteLine($"Лог-файл: {logPath}");

    Console.WriteLine();
    Console.WriteLine("=== Додаткове завдання 1: NotificationSink та DI ===");

    string sinkLogPath = Path.Combine(
        AppContext.BaseDirectory, "logs", "sink.log");

    File.WriteAllText(sinkLogPath, string.Empty);

    INotificationSink notificationSink =
        new CompositeNotificationSink(
            new ConsoleSink(),
            new FileSink(sinkLogPath));

    IOrderStore extraStore =
        new InMemoryOrderStore(SampleData.Orders());

    OrderService serviceWithSink = new(
        extraStore,
        notificationSink);

    Order extraOrder = serviceWithSink.CreateOrder(
        "C-003", "2026-11-16");

    serviceWithSink.AddLine(
        extraOrder.Id, "P-004", "Монітор", 8500m, 1);

    serviceWithSink.Confirm(extraOrder.Id);

    Console.WriteLine(
        $"DI-сповіщення збережено у: {sinkLogPath}");

    Console.WriteLine();
    Console.WriteLine("=== Додаткове завдання 2: Action<string> ===");

    string csvPath = Path.Combine("data", "sample.csv");

    if (File.Exists(csvPath))
    {
        int skippedRows = 0;

        Action<string> reportSkipped = message =>
        {
            skippedRows++;

            Console.WriteLine(
                $"[Імпорт] Пропущено: {message}");
        };

        ImportResult<OrderDomainDto> importResult =
            OrderCsvImporter.Load(csvPath, reportSkipped);

        Console.WriteLine(
            $"Успішно імпортовано: {importResult.Items.Count}");

        Console.WriteLine(
            $"Пропущено рядків: {skippedRows}");

        Console.WriteLine(
            $"Помилок у результаті: {importResult.Errors.Count}");
    }
    else
    {
        Console.WriteLine(
            $"Тестовий CSV-файл не знайдено: {Path.GetFullPath(csvPath)}");
    }

    Console.WriteLine();
    Console.WriteLine("=== Лабораторна робота 6 завершена ===");
}

static void RunLab05(string[] args)
{
    Console.WriteLine("=== Лабораторна робота 5 ===");

    IOrderStore baseStore = StoreFactory.Create(args);

    IOrderStore store = args.Contains("--cache")
        ? new CachingOrderStore(baseStore)
        : baseStore;

    OrderService service = new(store);

    Console.WriteLine($"Сховище: {baseStore.GetType().Name}");
    Console.WriteLine(
        $"Кеш: {(args.Contains("--cache") ? "увімкнено" : "вимкнено")}");
    Console.WriteLine($"Було замовлень: {service.All().Count}");

    Console.WriteLine();
    Console.WriteLine("=== Створення замовлення ===");

    Order order = service.CreateOrder("C-001", "2026-11-08");

    Console.WriteLine($"Створено замовлення: {order.Id}");

    service.AddLine(order.Id, "P-001", "Ноутбук", 25000m, 1);
    service.AddLine(order.Id, "P-002", "Мишка", 750m, 2);

    Console.WriteLine("Товари додано");

    service.Confirm(order.Id);

    Console.WriteLine("Замовлення підтверджено");

    Console.WriteLine();
    Console.WriteLine("=== Пошук за ID ===");

    Order? found = service.Find(order.Id);

    if (found is not null)
    {
        Console.WriteLine(found);

        foreach (OrderLine line in found.Lines)
        {
            Console.WriteLine(
                $"{line.Name}: {line.Quantity} шт. x {line.Price:F2} = {line.Total:F2} грн");
        }
    }

    Console.WriteLine();
    Console.WriteLine("=== Список замовлень ===");

    Console.WriteLine($"Усього замовлень: {service.All().Count}");

    foreach (Order current in service.All().TakeLast(5))
        Console.WriteLine(current);

    Console.WriteLine();
    Console.WriteLine("=== Сценарії відмови ===");

    TryDo("Дублікат ID", () => store.Add(order));

    TryDo("Неіснуючий ID", () =>
        service.Confirm("UNKNOWN-999"));

    Console.WriteLine();
    Console.WriteLine("=== Додаткове завдання 2: пошук ===");

    IReadOnlyList<Order> confirmed = service.Search(
        current => current.Status == OrderStatus.Confirmed);

    Console.WriteLine($"Підтверджених замовлень: {confirmed.Count}");

    Console.WriteLine();
    Console.WriteLine("=== Підсумок ===");

    Console.WriteLine($"Залишилося замовлень: {service.All().Count}");

    if (args.Contains("--file"))
    {
        string dataPath = Path.Combine(
            AppContext.BaseDirectory, "data", "orders.json");

        Console.WriteLine($"JSON-файл: {dataPath}");
    }
}

static void RunLab04()
{
    Console.WriteLine("=== Лабораторна робота 4 ===");
    Console.WriteLine("=== Сценарій 1: успішні операції ===");

    Order order = Order.Create("O-101", "C-001", "2026-11-01");

    order.AddLine("P-001", "Ноутбук", 25000m, 1);
    order.AddLine("P-002", "Мишка", 750m, 2);

    Console.WriteLine(order);

    foreach (OrderLine line in order.Lines)
    {
        Console.WriteLine(
            $"{line.Name}: {line.Quantity} шт. x {line.Price:F2} = {line.Total:F2} грн");
    }

    order.Confirm();

    Console.WriteLine("Замовлення підтверджено");
    Console.WriteLine(order);

    OrderDto dto = order.ToDto();
    Order restored = Order.FromDto(dto);

    Console.WriteLine("Відновлено з DTO:");
    Console.WriteLine(restored);

    Console.WriteLine();
    Console.WriteLine("=== Сценарій 2: порушення інваріантів ===");

    TryDo("Порожній ID", () =>
        Order.Create("", "C-001", "2026-11-01"));

    TryDo("Некоректна дата", () =>
        Order.Create("O-102", "C-001", "bad-date"));

    TryDo("Від'ємна ціна", () =>
        OrderLine.Create("P-003", "Телефон", -100m, 1));

    TryDo("Нульова кількість", () =>
        OrderLine.Create("P-003", "Телефон", 100m, 0));

    TryDo("Зміна підтвердженого замовлення", () =>
        order.AddLine("P-003", "Телефон", 100m, 1));

    TryDo("Повторне підтвердження", () =>
        order.Confirm());

    Order emptyOrder = Order.Create(
        "O-103", "C-002", "2026-11-01");

    TryDo("Підтвердження порожнього замовлення", () =>
        emptyOrder.Confirm());

    Console.WriteLine("Стан після помилок:");
    Console.WriteLine(order);
    Console.WriteLine($"Кількість рядків: {order.Lines.Count}");

    Console.WriteLine();
    Console.WriteLine("=== Додаткове завдання 1 ===");

    var imported = OrderCsvImporter.Load("data/sample.csv");
    var items = imported.Items.ToList();

    items.Add(new OrderDto("O-BAD", "C-001", "wrong-date"));
    items.Add(new OrderLineDto("O-001", "P-001", 0));

    var converted = OrderImportConverter.Convert(
        new ImportResult<OrderDomainDto>(items, imported.Errors));

    Console.WriteLine($"Коректних замовлень: {converted.Items.Count}");
    Console.WriteLine($"Помилок: {converted.Errors.Count}");

    foreach (string error in converted.Errors)
        Console.WriteLine(error);

    Console.WriteLine();
    Console.WriteLine("=== Додаткове завдання 2 ===");

    Customer customer = Customer.Create("C-777", "Марія");
    List<Order> orders = [];

    for (int i = 1; i <= 5; i++)
    {
        Order newOrder = OrderPolicy.CreateForCustomer(
            customer, orders, $"O-{i}", "2026-11-01");

        orders.Add(newOrder);
    }

    Console.WriteLine($"Створено замовлень: {orders.Count}");

    TryDo("Шосте замовлення", () =>
        OrderPolicy.CreateForCustomer(
            customer, orders, "O-6", "2026-11-01"));

    orders[0].Cancel();

    Order sixthOrder = OrderPolicy.CreateForCustomer(
        customer, orders, "O-6", "2026-11-01");

    Console.WriteLine($"Після скасування створено: {sixthOrder.Id}");

    Console.WriteLine();
    Console.WriteLine("=== Додаткове завдання 3 ===");

    Order testOrder = Order.Create("O-200", "C-001", "2026-11-01");

    Console.WriteLine($"Початковий статус: {testOrder.Status}");

    testOrder.AddLine("P-001", "Ноутбук", 25000m, 1);
    testOrder.Confirm();

    Console.WriteLine($"Після підтвердження: {testOrder.Status}");

    testOrder.Cancel();

    Console.WriteLine($"Після скасування: {testOrder.Status}");

    TryDo("Повернення до Draft", () =>
        testOrder.ChangeStatus(OrderStatus.Draft));

    Order restoredOrder = Order.FromDto(testOrder.ToDto());

    Console.WriteLine(
        $"Статус після відновлення: {restoredOrder.Status}");
}

static void TryDo(string title, Action action)
{
    try
    {
        action();

        Console.WriteLine(
            $"{title}: помилка НЕ спрацювала");
    }
    catch (Exception ex)
    {
        Console.WriteLine(
            $"{title}: {ex.GetType().Name} - {ex.Message}");
    }
}

static class StoreFactory
{
    public static IOrderStore Create(string[] args)
    {
        bool useFile = args.Contains("--file");

        string dataPath = Path.Combine(
            AppContext.BaseDirectory, "data", "orders.json");

        return useFile
            ? new FileOrderStore(dataPath)
            : new InMemoryOrderStore(SampleData.Orders());
    }
}
