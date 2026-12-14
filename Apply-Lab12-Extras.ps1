$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
if (!(Test-Path 'CrossApp.slnx') -or !(Test-Path 'src/Web/Web.csproj') -or !(Test-Path 'src/Api/Program.cs')) { throw 'Place script in the CrossApp root after Lab12.' }
if (Test-Path 'src/Contracts') { throw 'src/Contracts already exists; stop to avoid overwriting.' }
function Run-Dotnet { & dotnet @args; if ($LASTEXITCODE -ne 0) { throw "dotnet failed: $args" } }
function Write-Text($Path, $Value) {
    $full = [IO.Path]::GetFullPath((Join-Path (Get-Location).Path $Path))
    [IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($full)) | Out-Null
    [IO.File]::WriteAllText($full, $Value, (New-Object System.Text.UTF8Encoding($false)))
}
$program = Get-Content 'src/Api/Program.cs' -Raw -Encoding UTF8
if (!$program.Contains('app.MapOrders();')) { throw 'Could not locate app.MapOrders();' }
$backup = Join-Path ([IO.Path]::GetTempPath()) ('CrossApp-Lab12-' + [Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $backup | Out-Null
$paths = @('src/Api/Program.cs','src/Api/Api.csproj','src/Web/Web.csproj','CrossApp.slnx','README.md','src/Web/Services/OrdersApiClient.cs','src/Web/Components/Pages/Orders.razor','src/Web/Components/Pages/OrderEdit.razor')
foreach ($path in $paths) {
    if (Test-Path $path) {
        $dest = Join-Path $backup $path
        New-Item -ItemType Directory -Path (Split-Path $dest) -Force | Out-Null
        Copy-Item $path $dest
    }
}
Write-Host "Backup: $backup"

Write-Text 'src/Contracts/Contracts.csproj' @'
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
  </PropertyGroup>
</Project>
'@

Write-Text 'src/Contracts/OrderContracts.cs' @'
using System.Text.Json.Serialization;
namespace CrossApp.Contracts;

public sealed record OrderReadDto(
    string Id,
    [property: JsonPropertyName("customer")] string Customer,
    string Date,
    string Status,
    decimal Total,
    List<OrderLineReadDto> Lines);

public sealed record OrderLineReadDto(
    string ProductId,
    [property: JsonPropertyName("productName")] string ProductName,
    decimal Price,
    int Quantity);

public sealed record OrderQueryResult(List<OrderReadDto> Items, int TotalCount, int Page, int PageSize);
'@

Write-Text 'src/Api/Endpoints/OrderQueryEndpoints.cs' @'
using Core.Abstractions;
using Core.Domain;
using CrossApp.Contracts;

namespace Api.Endpoints;

public static class OrderQueryEndpoints
{
    public static IEndpointRouteBuilder MapOrderQuery(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/orders/query", QueryAsync).WithName("QueryOrders");
        return endpoints;
    }

    private static async Task<IResult> QueryAsync(
        IOrderStore store, CancellationToken ct, string? search = null,
        string? sort = null, int page = 1, int pageSize = 20)
    {
        if (page < 1 || pageSize < 1 || pageSize > 100 || (long)(page - 1) * pageSize > int.MaxValue)
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["page"] = ["Некоректна пагінація."] });
        sort = string.IsNullOrWhiteSpace(sort) ? "date-desc" : sort;
        if (sort is not ("date-desc" or "date-asc" or "total-desc" or "total-asc" or "customer-asc"))
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["sort"] = ["Невідоме сортування."] });
        IEnumerable<Order> orders = await store.ListAsync(ct);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            orders = orders.Where(x => x.Id.Contains(term, StringComparison.OrdinalIgnoreCase)
                || x.CustomerId.Contains(term, StringComparison.OrdinalIgnoreCase)
                || x.Lines.Any(l => l.Name.Contains(term, StringComparison.OrdinalIgnoreCase)
                    || l.ProductId.Contains(term, StringComparison.OrdinalIgnoreCase)));
        }
        var filtered = orders.ToList();
        IOrderedEnumerable<Order> sorted = sort switch
        {
            "date-asc" => filtered.OrderBy(x => x.Date, StringComparer.Ordinal),
            "total-desc" => filtered.OrderByDescending(x => x.Total),
            "total-asc" => filtered.OrderBy(x => x.Total),
            "customer-asc" => filtered.OrderBy(x => x.CustomerId, StringComparer.OrdinalIgnoreCase),
            _ => filtered.OrderByDescending(x => x.Date, StringComparer.Ordinal)
        };
        ct.ThrowIfCancellationRequested();
        var items = sorted.ThenBy(x => x.Id, StringComparer.Ordinal)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(x => new OrderReadDto(x.Id, x.CustomerId, x.Date, x.Status.ToString(), x.Total,
                x.Lines.Select(l => new OrderLineReadDto(l.ProductId, l.Name, l.Price, l.Quantity)).ToList()))
            .ToList();
        return Results.Ok(new OrderQueryResult(items, filtered.Count, page, pageSize));
    }
}
'@

Write-Text 'src/Web/Services/OrdersApiClient.cs' @'
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using CrossApp.Contracts;
using Web.Contracts;

namespace Web.Services;

public sealed class OrdersApiClient(HttpClient http)
{
    public async Task<OrderQueryResult> ListAsync(string search, string sort, int page, CancellationToken ct = default)
    {
        var url = $"api/orders/query?search={Uri.EscapeDataString(search)}&sort={Uri.EscapeDataString(sort)}&page={page}&pageSize=20";
        return await http.GetFromJsonAsync<OrderQueryResult>(url, ct)
            ?? new OrderQueryResult([], 0, page, 20);
    }

    public async Task<OrderModel?> FindAsync(string id, CancellationToken ct = default)
    {
        using var response = await http.GetAsync($"api/orders/{Uri.EscapeDataString(id)}", ct);
        if (response.StatusCode == HttpStatusCode.NotFound) return null;
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<OrderModel>(cancellationToken: ct);
    }

    public Task<ApiResult> CreateAsync(OrderModel model) => SendAsync(HttpMethod.Post, "api/orders", model);
    public Task<ApiResult> UpdateAsync(string id, OrderModel model) => SendAsync(HttpMethod.Put, $"api/orders/{Uri.EscapeDataString(id)}", model);
    public Task<ApiResult> DeleteAsync(string id) => SendAsync(HttpMethod.Delete, $"api/orders/{Uri.EscapeDataString(id)}", null);

    private async Task<ApiResult> SendAsync(HttpMethod method, string url, OrderModel? model)
    {
        try
        {
            using var request = new HttpRequestMessage(method, url);
            if (model is not null)
                request.Content = JsonContent.Create(new
                {
                    customer = model.CustomerId,
                    createdAt = model.Date,
                    lines = model.Lines.Select(line => new
                    {
                        productId = line.ProductId,
                        productName = line.Name,
                        price = line.Price,
                        quantity = line.Quantity
                    })
                });
            using var response = await http.SendAsync(request);
            if (response.IsSuccessStatusCode) return new(true);
            if (response.StatusCode == HttpStatusCode.NotFound) return new(false, "404: Замовлення не знайдено.");
            ValidationProblemResponse? problem = null;
            try { problem = await response.Content.ReadFromJsonAsync<ValidationProblemResponse>(); }
            catch (JsonException) { }
            catch (NotSupportedException) { }
            return new(false, $"{(int)response.StatusCode}: {problem?.Detail ?? problem?.Title ?? "Помилка API"}", problem?.Errors);
        }
        catch (HttpRequestException) { return new(false, "API недоступний. Перевірте, чи запущено src/Api."); }
        catch (OperationCanceledException) { return new(false, "API не відповідає."); }
    }
}
'@

Write-Text 'src/Web/Components/Pages/Orders.razor' @'
@page "/orders"
@using CrossApp.Contracts
@using Web.Services
@using Microsoft.JSInterop
@implements IDisposable
@inject OrdersApiClient Api
@inject IJSRuntime JS
<PageTitle>Замовлення</PageTitle>
<h1>Замовлення</h1>
<a class="btn btn-primary mb-3" href="/orders/new">Створити замовлення</a>
<button class="btn btn-outline-secondary mb-3 ms-2" @onclick="LoadAsync">Оновити</button>
<div class="row g-2 mb-3">
    <div class="col-md-5"><input class="form-control" placeholder="Пошук за клієнтом, ID або товаром" value="@search" @oninput="SearchChanged" /></div>
    <div class="col-md-4">
        <select class="form-select" value="@sort" @onchange="SortChanged">
            <option value="date-desc">Дата: від нових</option>
            <option value="date-asc">Дата: від старих</option>
            <option value="total-desc">Сума: від більшої</option>
            <option value="total-asc">Сума: від меншої</option>
            <option value="customer-asc">Клієнт: А–Я</option>
        </select>
    </div>
</div>
@if (error is not null) { <div class="alert alert-danger">@error</div> }
@if (notice is not null) { <div class="alert alert-success">@notice</div> }
@if (items is null) { @if (error is null) { <p>Завантаження...</p> } }
else if (items.Count == 0) { <p>Замовлень не знайдено.</p> }
else
{
    <div class="table-responsive">
        <table class="table table-striped">
            <thead><tr><th>ID</th><th>Клієнт</th><th>Дата</th><th>Статус</th><th>Сума, грн</th><th>Дії</th></tr></thead>
            <tbody>
            @foreach (var item in items)
            {
                <tr @key="item.Id"><td>@item.Id</td><td>@item.Customer</td><td>@item.Date</td><td>@item.Status</td><td>@item.Total.ToString("F2")</td>
                    <td><a href="@($"/orders/{Uri.EscapeDataString(item.Id)}")">Редагувати</a>
                    <button class="btn btn-sm btn-outline-danger ms-2" disabled="@deleting" @onclick="() => DeleteAsync(item)">Видалити</button></td></tr>
            }
            </tbody>
        </table>
    </div>
    <p>Знайдено: @totalCount. Сторінка @page.</p>
    <button class="btn btn-outline-secondary" disabled="@(page <= 1)" @onclick="PreviousPage">Назад</button>
    <button class="btn btn-outline-secondary ms-2" disabled="@((long)page * pageSize >= totalCount)" @onclick="NextPage">Далі</button>
}
@code {
    private List<OrderReadDto>? items;
    private string? error, notice;
    private string search = "", sort = "date-desc";
    private int page = 1, pageSize = 20, totalCount;
    private bool deleting, disposed;
    private CancellationTokenSource? loadCts;
    protected override Task OnInitializedAsync() => LoadAsync();
    private Task SearchChanged(ChangeEventArgs e) { search = e.Value?.ToString() ?? ""; page = 1; return LoadAsync(); }
    private Task SortChanged(ChangeEventArgs e) { sort = e.Value?.ToString() ?? "date-desc"; page = 1; return LoadAsync(); }
    private Task PreviousPage() { if (page > 1) page--; return LoadAsync(); }
    private Task NextPage() { if ((long)page * pageSize < totalCount) page++; return LoadAsync(); }
    private async Task LoadAsync()
    {
        if (disposed) return;
        loadCts?.Cancel();
        loadCts?.Dispose();
        loadCts = new CancellationTokenSource();
        var ct = loadCts.Token;
        error = null;
        items = null;
        try
        {
            var result = await Api.ListAsync(search, sort, page, ct);
            if (ct.IsCancellationRequested || disposed) return;
            items = result.Items; totalCount = result.TotalCount; pageSize = result.PageSize;
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { }
        catch (OperationCanceledException) { if (!disposed && !ct.IsCancellationRequested) error = "API не відповідає."; }
        catch (HttpRequestException ex) { if (!disposed && !ct.IsCancellationRequested) error = ex.StatusCode is null ? "API недоступний. Перевірте, чи запущено src/Api." : $"Помилка API: {(int)ex.StatusCode.Value}"; }
        catch (System.Text.Json.JsonException) { if (!disposed && !ct.IsCancellationRequested) error = "Не вдалося прочитати відповідь API."; }
    }
    private async Task DeleteAsync(OrderReadDto item)
    {
        if (deleting || disposed) return;
        deleting = true;
        try
        {
            if (!await JS.InvokeAsync<bool>("confirm", $"Видалити замовлення клієнта {item.Customer}?")) return;
            if (disposed) return;
            var result = await Api.DeleteAsync(item.Id);
            if (disposed) return;
            if (!result.Ok) { error = result.Message; notice = null; return; }
            notice = "Замовлення видалено.";
            if (items?.Count == 1 && page > 1) page--;
            await LoadAsync();
        }
        catch (JSDisconnectedException) { }
        finally { deleting = false; }
    }
    public void Dispose() { disposed = true; loadCts?.Cancel(); loadCts?.Dispose(); }
}
'@

Write-Text 'src/Web/Components/Pages/OrderEdit.razor' @'
@page "/orders/{Id}"
@using Web.Contracts
@using Web.Services
@using System.Text.RegularExpressions
@implements IDisposable
@inject OrdersApiClient Api
@inject NavigationManager Navigation
<PageTitle>Редактор замовлення</PageTitle>
<h1>@(IsNew ? "Створення замовлення" : "Редагування замовлення")</h1>
@if (error is not null)
{
    <div class="alert alert-danger">@error</div>
}
@if (editContext is null)
{
    @if (error is null) { <p>Завантаження...</p> }
}
else
{
    <EditForm EditContext="editContext" OnSubmit="SaveAsync" FormName="order">
        <DataAnnotationsValidator />
        <ValidationSummary />
        <div class="mb-3">
            <label>Клієнт</label>
            <InputText class="form-control" @bind-Value="model.CustomerId" />
            <ValidationMessage For="@(() => model.CustomerId)" />
        </div>
        <div class="mb-3">
            <label>Дата (yyyy-MM-dd)</label>
            <InputText type="date" class="form-control" @bind-Value="model.Date" />
            <ValidationMessage For="@(() => model.Date)" />
        </div>
        <h4>Товари</h4>
        @foreach (var line in model.Lines)
        {
            <div class="border rounded p-3 mb-2" @key="line">
                <div class="row g-2">
                    <div class="col-md-3"><label>ID товару</label><InputText class="form-control" @bind-Value="line.ProductId" /><ValidationMessage For="@(() => line.ProductId)" /></div>
                    <div class="col-md-4"><label>Назва</label><InputText class="form-control" @bind-Value="line.Name" /><ValidationMessage For="@(() => line.Name)" /></div>
                    <div class="col-md-2"><label>Ціна</label><InputNumber class="form-control" @bind-Value="line.Price" /><ValidationMessage For="@(() => line.Price)" /></div>
                    <div class="col-md-2"><label>Кількість</label><InputNumber class="form-control" @bind-Value="line.Quantity" /><ValidationMessage For="@(() => line.Quantity)" /></div>
                    <div class="col-md-1 d-flex align-items-end"><button type="button" class="btn btn-outline-danger" @onclick="() => RemoveLine(line)">×</button></div>
                </div>
            </div>
        }
        <ValidationMessage For="@(() => model.Lines)" />
        <button type="button" class="btn btn-outline-primary mb-3" @onclick="AddLine">+ Додати товар</button>
        <div>
            <button type="submit" class="btn btn-primary" disabled="@saving">Зберегти</button>
            <a class="btn btn-secondary ms-2" href="/orders">Назад</a>
        </div>
    </EditForm>
}
<a class="d-inline-block mt-3" href="/orders">До списку</a>
@code {
    [Parameter] public string Id { get; set; } = "new";
    private bool IsNew => Id == "new";
    private OrderModel model = new();
    private EditContext? editContext;
    private ValidationMessageStore? serverMessages;
    private string? error;
    private bool saving;
    private CancellationTokenSource? loadCts;
    private bool disposed;
    protected override async Task OnParametersSetAsync()
    {
        loadCts?.Cancel();
        loadCts?.Dispose();
        loadCts = new CancellationTokenSource();
        var ct = loadCts.Token;
        error = null;
        editContext = null;
        if (IsNew) model = new();
        else
        {
            try
            {
                var found = await Api.FindAsync(Id, ct);
                if (ct.IsCancellationRequested || disposed) return;
                if (found is null) { error = "404: Замовлення не знайдено."; return; }
                model = found;
            }
            catch (HttpRequestException) { error = "Не вдалося отримати замовлення. Перевірте API."; return; }
            catch (OperationCanceledException) when (ct.IsCancellationRequested) { return; }
            catch (OperationCanceledException) { error = "API не відповідає."; return; }
            catch (System.Text.Json.JsonException) { error = "Не вдалося прочитати відповідь API."; return; }
        }
        if (ct.IsCancellationRequested || disposed) return;
        editContext = new EditContext(model);
        serverMessages = new ValidationMessageStore(editContext);
        editContext.OnFieldChanged += (_, e) => { serverMessages.Clear(e.FieldIdentifier); editContext.NotifyValidationStateChanged(); };
    }
    private void AddLine() { model.Lines.Add(new()); ClearServerErrors(); }
    private void RemoveLine(OrderLineModel line) { model.Lines.Remove(line); ClearServerErrors(); }
    private void ClearServerErrors() { serverMessages?.Clear(); editContext?.NotifyValidationStateChanged(); error = null; }
    private async Task SaveAsync()
    {
        if (saving || editContext is null || serverMessages is null) return;
        ClearServerErrors();
        if (!editContext.Validate()) return;
        saving = true;
        try
        {
            var result = IsNew ? await Api.CreateAsync(model) : await Api.UpdateAsync(Id, model);
            if (disposed) return;
            if (result.Ok) { Navigation.NavigateTo("/orders"); return; }
            error = result.Message;
            if (result.Errors is not null)
            {
                foreach (var pair in result.Errors)
                {
                    var key = pair.Key;
                    var match = Regex.Match(key, @"^\$?\.?lines\[(\d+)\]\.(\w+)$", RegexOptions.IgnoreCase);
                    FieldIdentifier field;
                    if (match.Success && int.TryParse(match.Groups[1].Value, out var index) && index >= 0 && index < model.Lines.Count)
                    {
                        var fieldName = match.Groups[2].Value.Equals("productName", StringComparison.OrdinalIgnoreCase) ? "Name" : match.Groups[2].Value;
                        var property = typeof(OrderLineModel).GetProperties().FirstOrDefault(p => p.Name.Equals(fieldName, StringComparison.OrdinalIgnoreCase));
                        field = new FieldIdentifier(model.Lines[index], property?.Name ?? match.Groups[2].Value);
                    }
                    else
                    {
                        var name = key.TrimStart('$', '.');
                        if (name.Equals("customer", StringComparison.OrdinalIgnoreCase)) name = "CustomerId";
                        if (name.Equals("createdAt", StringComparison.OrdinalIgnoreCase)) name = "Date";
                        var property = typeof(OrderModel).GetProperties().FirstOrDefault(p => p.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
                        field = new FieldIdentifier(model, property?.Name ?? name);
                    }
                    serverMessages.Add(field, pair.Value);
                }
                editContext.NotifyValidationStateChanged();
            }
        }
        finally { saving = false; }
    }
    public void Dispose()
    {
        disposed = true;
        loadCts?.Cancel();
        loadCts?.Dispose();
    }
}
'@

Write-Text 'src/Api/Program.cs' ($program.Replace('app.MapOrders();', "app.MapOrders();`r`nApi.Endpoints.OrderQueryEndpoints.MapOrderQuery(app);"))
Run-Dotnet sln CrossApp.slnx add src/Contracts/Contracts.csproj
Run-Dotnet add src/Api/Api.csproj reference src/Contracts/Contracts.csproj
Run-Dotnet add src/Web/Web.csproj reference src/Contracts/Contracts.csproj
$readme = @'

### ЛР12 — додаткові завдання
- DELETE /api/orders/{id}: підтвердження у браузері, оновлення списку через HttpClient без повного перезавантаження.
- GET /api/orders/query?search=C-100&sort=total-desc&page=1&pageSize=20: пошук, сортування і пагінація виконуються на Api до повернення результату.
- src/Contracts: спільні OrderReadDto, OrderLineReadDto, OrderQueryResult для Api і Web. Перевага — однаковий контракт списку, недолік — залежність клієнта та сервера від спільної версії бібліотеки. Старі CRUD DTO залишено без змін для сумісності.
- CancellationTokenSource: скасування попереднього GET при новому пошуку, зміні сортування або виході зі сторінки. Токен передається HttpClient. POST/PUT/DELETE не скасовуються автоматично, щоб не створювати невизначеність щодо результату запису.
'@
$oldReadme = if (Test-Path 'README.md') { Get-Content 'README.md' -Raw -Encoding UTF8 } else { '' }
Write-Text 'README.md' ($oldReadme + "`r`n" + $readme)
Run-Dotnet build CrossApp.slnx
Run-Dotnet test CrossApp.slnx --no-build
Write-Host 'Lab12 extras installed. Start Api and Web, verify and commit.' -ForegroundColor Green
