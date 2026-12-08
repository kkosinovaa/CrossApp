using System.Text.Json;
using Core;
using Core.Domain;
using Core.Services;
using Core.Storage;

namespace Cli;

internal static class Lab09Runner
{
    public static bool IsCommand(string[] args) => args.Length > 0 &&
        (args[0] is "--lab09" or "export" or "import" or "config");

    public static async Task RunAsync(string[] args)
    {
        string command = args[0] == "--lab09" ? args.Skip(1).FirstOrDefault() ?? "config" : args[0];
        using var cts = new CancellationTokenSource();
        ConsoleCancelEventHandler handler = (_, e) => { e.Cancel = true; cts.Cancel(); };
        Console.CancelKeyPress += handler;
        try
        {
            var settings = Lab09Configuration.Load(args);
            string path = settings.DataFile;
            Console.WriteLine($"Профіль: {settings.EnvironmentName}");
            Console.WriteLine($"Рівень логування: {settings.Options.Logging.MinimumLevel}");
            Console.WriteLine($"Валюта: {settings.Options.Orders.Currency}");
            Console.WriteLine($"Файл даних: {path}");
            Console.WriteLine(settings.HasApiKey ? "ApiKey: присутній" : "ApiKey: не заданий");
            if (command == "config") return;
            if (command == "export")
            {
                var store = new FileOrderStore(path);
                if (args.Contains("--seed") && store.List().Count == 0)
                {
                    for (int i = 1; i <= 3; i++)
                    {
                        var order = Order.Create($"LAB09-{i:D3}", $"C-{i:D3}", "2026-12-08");
                        order.AddLine($"P-{i:D3}", new[] { "Кава", "Чай", "Шоколад" }[i - 1], 100m * i, i);
                        store.Add(order);
                    }
                }
                store.Export();
                Console.WriteLine($"Експортовано {store.List().Count} записів.");
            }
            else if (command == "import")
            {
                var inputIndex = Array.IndexOf(args, "--input");
                if (inputIndex >= 0 && (inputIndex + 1 >= args.Length || args[inputIndex + 1].StartsWith("--")))
                    throw new ArgumentException("Після --input потрібен шлях до JSON.");
                // No explicit source: restore the exported collection into memory.
                // Explicit source: merge it into the configured persistent store.
                var input = inputIndex >= 0 ? args[inputIndex + 1] : path;
                var service = inputIndex >= 0 ? new OrderService(new FileOrderStore(path))
                    : new OrderService(new InMemoryOrderStore());
                int added = await service.ImportAsync(new JsonOrderImporter(), input, cts.Token);
                Console.WriteLine($"Імпортовано {added} записів.");
                Console.WriteLine($"Усього замовлень: {service.All().Count}");
                Console.WriteLine($"Повторний імпорт: {await service.ImportAsync(new JsonOrderImporter(), input, cts.Token)}");
            }
            else Console.WriteLine("Команди: config, export [--seed], import [--input path]");
        }
        catch (OperationCanceledException) { Console.WriteLine("Імпорт скасовано."); Environment.ExitCode = 1; }
        catch (DomainException ex) { Console.WriteLine($"Дані відхилено: {ex.Message}"); Environment.ExitCode = 1; }
        catch (JsonException ex) { Console.WriteLine($"Некоректний JSON: {ex.Message}"); Environment.ExitCode = 1; }
        catch (IOException ex) { Console.WriteLine($"Помилка файлу: {ex.Message}"); Environment.ExitCode = 1; }
        catch (UnauthorizedAccessException ex) { Console.WriteLine($"Доступ заборонено: {ex.Message}"); Environment.ExitCode = 1; }
        catch (ArgumentException ex) { Console.WriteLine($"Помилка параметрів: {ex.Message}"); Environment.ExitCode = 1; }
        finally { Console.CancelKeyPress -= handler; }
    }
}
