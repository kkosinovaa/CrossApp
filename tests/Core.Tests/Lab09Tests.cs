using Core.Configuration;
using Core.Domain;
using Core.Storage;
using Xunit;

namespace Core.Tests;

public sealed class Lab09Tests
{
    [Fact]
    public async Task FileStore_RoundTripsCamelCaseAndUkrainian()
    {
        string root = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        try
        {
            var options = new StorageOptions { DataPath = "nested", FileName = "orders.json" };
            string path = options.ResolveFullPath(root);
            Assert.Equal(Path.Combine(root, "nested", "orders.json"), path);
            var store = new FileOrderStore(path);
            var order = Order.Create("O-1", "C-1", "2026-12-08");
            order.AddLine("P-1", "Кава", 10m, 2);
            store.Add(order);
            store.Export();
            string json = File.ReadAllText(path);
            Assert.Contains("Кава", json);
            Assert.Contains("\"id\"", json);
            Assert.False(File.Exists(path + ".tmp"));
            Assert.Equal(20m, Assert.Single(new FileOrderStore(path).List()).Total);
            Assert.Equal(20m, Assert.Single(await new JsonOrderImporter().LoadAsync(path)).Total);
        }
        finally { if (Directory.Exists(root)) Directory.Delete(root, true); }
    }

    [Fact]
    public void StorageOptions_AbsolutePathOverridesBase()
    {
        string root = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        try
        {
            var options = new StorageOptions { DataPath = root, FileName = "orders.json" };
            Assert.Equal(Path.Combine(root, "orders.json"), options.ResolveFullPath(AppContext.BaseDirectory));
        }
        finally { if (Directory.Exists(root)) Directory.Delete(root, true); }
    }
}
