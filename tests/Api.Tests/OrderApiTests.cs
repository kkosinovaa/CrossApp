using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace Api.Tests;

public sealed class OrderApiTests
{
    private static object Payload(
        string name = "Monitor", int quantity = 2) => new
        {
            customer = "C-TEST",
            createdAt = "2026-12-07",
            lines = new[]
        {
            new
            {
                productId = "P-TEST",
                productName = name,
                quantity,
                price = 8000
            }
        }
        };

    [Fact]
    public async Task Post_ReturnsCreated_AndLocationCanBeRead()
    {
        await using var factory = new TestApiFactory();
        using var client = factory.CreateSeededClient();

        using var post = await client.PostAsJsonAsync(
            "/api/orders", Payload());

        Assert.Equal(HttpStatusCode.Created, post.StatusCode);

        var created = await post.Content
            .ReadFromJsonAsync<JsonElement>();

        var location = post.Headers.Location;

        Assert.NotNull(location);

        Assert.Equal(
            "/api/orders/" + created.GetProperty("id").GetString(),
            location!.OriginalString);

        using var get = await client.GetAsync(location);

        Assert.Equal(HttpStatusCode.OK, get.StatusCode);

        var found = await get.Content
            .ReadFromJsonAsync<JsonElement>();

        Assert.Equal(
            created.GetProperty("id").GetString(),
            found.GetProperty("id").GetString());

        Assert.Equal(
            16000m,
            found.GetProperty("total").GetDecimal());
    }

    [Fact]
    public async Task Pagination_SearchesBeforePaging_AndPreservesOriginalList()
    {
        await using var factory = new TestApiFactory();
        using var client = factory.CreateSeededClient();

        var original = await client.GetFromJsonAsync<JsonElement>(
            "/api/orders");

        Assert.Equal(JsonValueKind.Array, original.ValueKind);

        var first = await client.GetFromJsonAsync<JsonElement>(
            "/api/orders?page=1&pageSize=2&search=C-002");

        var second = await client.GetFromJsonAsync<JsonElement>(
            "/api/orders?page=2&pageSize=2&search=C-002");

        Assert.Equal(3, first.GetProperty("total").GetInt32());
        Assert.Equal(3, second.GetProperty("total").GetInt32());

        var items1 = first.GetProperty("items");
        var items2 = second.GetProperty("items");

        Assert.Equal(2, items1.GetArrayLength());
        Assert.Equal(1, items2.GetArrayLength());

        Assert.Equal(
            "DEMO-001",
            items1[0].GetProperty("id").GetString());

        Assert.Equal(
            "DEMO-007",
            items1[1].GetProperty("id").GetString());

        Assert.Equal(
            "DEMO-013",
            items2[0].GetProperty("id").GetString());
    }

    [Fact]
    public async Task InvalidPagination_Returns400()
    {
        await using var factory = new TestApiFactory();
        using var client = factory.CreateSeededClient();

        using var response = await client.GetAsync(
            "/api/orders?page=0&pageSize=101");

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);

        var problem = await response.Content
            .ReadFromJsonAsync<JsonElement>();

        Assert.True(
            problem.GetProperty("errors")
                .TryGetProperty("page", out _));

        Assert.True(
            problem.GetProperty("errors")
                .TryGetProperty("pageSize", out _));
    }

    [Fact]
    public async Task ValidationFilter_RejectsInvalidPostAndPut_WithoutChangingOrder()
    {
        await using var factory = new TestApiFactory();
        using var client = factory.CreateSeededClient();

        using var post = await client.PostAsJsonAsync(
            "/api/orders", Payload(name: ""));

        Assert.Equal(
            HttpStatusCode.BadRequest,
            post.StatusCode);

        var problem = await post.Content
            .ReadFromJsonAsync<JsonElement>();

        Assert.True(
            problem.GetProperty("errors")
                .TryGetProperty("lines[0].productName", out _));

        var before = await client.GetFromJsonAsync<JsonElement>(
            "/api/orders/DEMO-001");

        using var put = await client.PutAsJsonAsync(
            "/api/orders/DEMO-001",
            Payload(quantity: 0));

        Assert.Equal(
            HttpStatusCode.BadRequest,
            put.StatusCode);

        var putProblem = await put.Content
            .ReadFromJsonAsync<JsonElement>();

        Assert.True(
            putProblem.GetProperty("errors")
                .TryGetProperty("lines[0].quantity", out _));

        var after = await client.GetFromJsonAsync<JsonElement>(
            "/api/orders/DEMO-001");

        Assert.Equal(
            before.GetRawText(),
            after.GetRawText());
    }

    [Fact]
    public async Task DomainExceptionHandler_Returns409_ForConfirmedOrder()
    {
        await using var factory = new TestApiFactory();
        using var client = factory.CreateSeededClient();

        using var response = await client.PutAsJsonAsync(
            "/api/orders/DEMO-003", Payload());

        Assert.Equal(
            HttpStatusCode.Conflict,
            response.StatusCode);

        Assert.Equal(
            "application/problem+json",
            response.Content.Headers.ContentType?.MediaType);

        var problem = await response.Content
            .ReadFromJsonAsync<JsonElement>();

        Assert.Equal(
            409,
            problem.GetProperty("status").GetInt32());

        Assert.Equal(
            "Порушення бізнес-правила",
            problem.GetProperty("title").GetString());

        Assert.False(
            problem.TryGetProperty("stackTrace", out _));

        var order = await client.GetFromJsonAsync<JsonElement>(
            "/api/orders/DEMO-003");

        Assert.Equal(
            "Confirmed",
            order.GetProperty("status").GetString());
    }
}