using Core;
using Core.Abstractions;
using Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Api.Tests;

public sealed class TestApiFactory : WebApplicationFactory<Program>
{
    private readonly string _directory = Path.Combine(
        Path.GetTempPath(),
        $"CrossApp.Tests-{Guid.NewGuid():N}");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");

        Directory.CreateDirectory(_directory);

        var connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = Path.Combine(_directory, "test.db"),
            Pooling = false
        }.ToString();

        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<AppDbContext>();

            services.AddScoped<AppDbContext>(_ =>
                new AppDbContext(
                    new DbContextOptionsBuilder<AppDbContext>()
                        .UseSqlite(connectionString)
                        .Options));
        });
    }

    public HttpClient CreateSeededClient()
    {
        using var scope = Services.CreateScope();

        var store = scope.ServiceProvider
            .GetRequiredService<IOrderStore>();

        foreach (var order in SampleData.Orders())
        {
            store.Add(order);
        }

        return CreateClient();
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();

        if (Directory.Exists(_directory))
            Directory.Delete(_directory, recursive: true);
    }
}