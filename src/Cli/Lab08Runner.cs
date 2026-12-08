using System.Text.Json;
using Core;
using Core.Abstractions;
using Core.Domain;
using Core.Services;
using Core.Storage;

namespace Cli;

internal static class Lab08Runner
{
    public static async Task RunAsync(string[] args)
    {
        using var cts = new CancellationTokenSource();
        ConsoleCancelEventHandler handler = (_, e) => { e.Cancel = true; cts.Cancel(); };
        Console.CancelKeyPress += handler;
        string? temporaryPath = null;
        try
        {
            int inputIndex = Array.IndexOf(args, "--input");
            string path;
            if (inputIndex >= 0)
            {
                if (inputIndex + 1 >= args.Length || args[inputIndex + 1].StartsWith("--"))
                    throw new ArgumentException("Після --input вкажіть шлях до JSON.");
                path = args[inputIndex + 1];
            }
            else
            {
                temporaryPath = Path.Combine(Path.GetTempPath(), $"crossapp-lab08-{Guid.NewGuid():N}.json");
                path = temporaryPath;
                var orders = Enumerable.Range(1, 17).Select(i =>
                {
                    var order = Order.Create($"LAB08-{i:D3}", $"C-{i:D3}", "2026-12-08");
                    order.AddLine("P-001", "Кава", 100m, i);
                    return order.ToDto();
                }).ToList();
                await File.WriteAllTextAsync(path, args.Contains("--bad") ? "[{\"id\":\"\"}]" :
                    JsonSerializer.Serialize(orders), cts.Token);
            }
            IOrderStore store = args.Contains("--file")
                ? new FileOrderStore(Cli.Lab09Configuration.Load(args).DataFile)
                : new InMemoryOrderStore();
            var service = new OrderService(store);
            int events = 0;
            service.Changed += (_, _) => events++;
            if (args.Contains("--cancel")) cts.Cancel();
            int added = await service.ImportAsync(new JsonOrderImporter(), path, cts.Token);
            Console.WriteLine($"Імпортовано записів: {added}");
            Console.WriteLine($"Подій: {events}");
            Console.WriteLine($"Повторний імпорт: {await service.ImportAsync(new JsonOrderImporter(), path, cts.Token)}");
            Console.WriteLine($"Усього замовлень: {service.All().Count}");
        }
        catch (OperationCanceledException) { Console.WriteLine("Імпорт скасовано."); }
        catch (DomainException ex) { Console.WriteLine($"Дані відхилено: {ex.Message}"); }
        catch (JsonException ex) { Console.WriteLine($"Некоректний JSON: {ex.Message}"); }
        catch (FileNotFoundException ex) { Console.WriteLine($"Файл не знайдено: {ex.FileName}"); }
        catch (IOException ex) { Console.WriteLine($"Помилка файлу: {ex.Message}"); }
        catch (UnauthorizedAccessException ex) { Console.WriteLine($"Доступ заборонено: {ex.Message}"); }
        catch (ArgumentException ex) { Console.WriteLine($"Помилка аргументу: {ex.Message}"); }
        finally
        {
            Console.CancelKeyPress -= handler;
            if (temporaryPath is not null && File.Exists(temporaryPath)) File.Delete(temporaryPath);
        }
    }
}
