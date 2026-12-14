$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
if (!(Test-Path 'src/Api/Program.cs') -or !(Test-Path 'CrossApp.slnx')) { throw 'Place this script in the CrossApp root folder.' }
if (Test-Path 'src/Web') { throw 'src/Web already exists. Stop to avoid overwriting your work.' }
function Run-Dotnet { & dotnet @args; if ($LASTEXITCODE -ne 0) { throw "dotnet failed: $args" } }
function Write-Text($Path, $Value) {
    $full = [IO.Path]::GetFullPath((Join-Path (Get-Location).Path $Path))
    [IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($full)) | Out-Null
    [IO.File]::WriteAllText($full, $Value, (New-Object System.Text.UTF8Encoding($false)))
}
Run-Dotnet new blazor -n Web -o src/Web -f net10.0 --interactivity Server --all-interactive
Run-Dotnet sln CrossApp.slnx add src/Web/Web.csproj

Write-Text 'src/Web/Contracts/OrderModel.cs' @'
using System.ComponentModel.DataAnnotations;
namespace Web.Contracts;

public sealed class OrderModel
{
    public string Id { get; set; } = "";
    [Required(ErrorMessage = "Введіть ID клієнта.")]
    public string CustomerId { get; set; } = "";
    [Required(ErrorMessage = "Вкажіть дату.")]
    public string Date { get; set; } = DateTime.Today.ToString("yyyy-MM-dd");
    public string Status { get; set; } = "";
    public decimal Total { get; set; }
    public List<OrderLineModel> Lines { get; set; } = [new()];
}
public sealed class OrderLineModel
{
    public string ProductId { get; set; } = "";
    public string Name { get; set; } = "";
    public decimal Price { get; set; }
    public int Quantity { get; set; } = 1;
}
public sealed record ApiResult(bool Ok, string? Message = null, Dictionary<string, string[]>? Errors = null);
public sealed record ValidationProblemResponse(string? Title, string? Detail, Dictionary<string, string[]>? Errors);
'@

Write-Text 'src/Web/Services/OrdersApiClient.cs' @'
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Web.Contracts;
namespace Web.Services;

public sealed class OrdersApiClient(HttpClient http)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    public async Task<List<OrderModel>> ListAsync()
    {
        using var response = await http.GetAsync("api/orders?page=1&pageSize=100");
        response.EnsureSuccessStatusCode();
        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var root = doc.RootElement;
        if (root.ValueKind == JsonValueKind.Object)
        {
            if (root.TryGetProperty("items", out var items)) root = items;
            else if (root.TryGetProperty("data", out var data)) root = data;
        }
        return root.Deserialize<List<OrderModel>>(Json) ?? [];
    }
    public async Task<OrderModel?> FindAsync(string id)
    {
        using var response = await http.GetAsync($"api/orders/{Uri.EscapeDataString(id)}");
        if (response.StatusCode == HttpStatusCode.NotFound) return null;
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<OrderModel>();
    }
    public Task<ApiResult> CreateAsync(OrderModel model) => SendAsync(HttpMethod.Post, "api/orders", model);
    public Task<ApiResult> UpdateAsync(string id, OrderModel model) => SendAsync(HttpMethod.Put, $"api/orders/{Uri.EscapeDataString(id)}", model);
    private async Task<ApiResult> SendAsync(HttpMethod method, string url, OrderModel model)
    {
        try
        {
            using var request = new HttpRequestMessage(method, url)
            {
                Content = JsonContent.Create(new { model.CustomerId, model.Date, model.Lines })
            };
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
        catch (TaskCanceledException) { return new(false, "API не відповідає."); }
    }
}
'@

Write-Text 'src/Web/Components/Pages/Home.razor' @'
@page "/"
<PageTitle>CrossApp</PageTitle>
<h1>CrossApp — Замовлення</h1>
<p>Вебклієнт до API замовлень.</p>
<a class="btn btn-primary" href="/orders">Відкрити замовлення</a>
'@

Write-Text 'src/Web/Components/Pages/Orders.razor' @'
@page "/orders"
@using Web.Contracts
@using Web.Services
@inject OrdersApiClient Api
<PageTitle>Замовлення</PageTitle>
<h1>Замовлення</h1>
<a class="btn btn-primary mb-3" href="/orders/new">Створити замовлення</a>
<button class="btn btn-outline-secondary mb-3 ms-2" @onclick="LoadAsync">Оновити</button>
@if (error is not null)
{
    <div class="alert alert-danger">@error</div>
}
else if (items is null)
{
    <p>Завантаження...</p>
}
else if (items.Count == 0)
{
    <p>Замовлень ще немає.</p>
}
else
{
    <div class="table-responsive">
        <table class="table table-striped">
            <thead><tr><th>ID</th><th>Клієнт</th><th>Дата</th><th>Статус</th><th>Сума, грн</th><th>Дії</th></tr></thead>
            <tbody>
            @foreach (var item in items)
            {
                <tr><td>@item.Id</td><td>@item.CustomerId</td><td>@item.Date</td><td>@item.Status</td><td>@item.Total.ToString("F2")</td>
                <td><a href="@($"/orders/{Uri.EscapeDataString(item.Id)}")">Редагувати</a></td></tr>
            }
            </tbody>
        </table>
    </div>
}
@code {
    private List<OrderModel>? items;
    private string? error;
    protected override Task OnInitializedAsync() => LoadAsync();
    private async Task LoadAsync()
    {
        error = null;
        items = null;
        try { items = await Api.ListAsync(); }
        catch (HttpRequestException ex) { error = ex.StatusCode is null ? "API недоступний. Перевірте, чи запущено src/Api." : $"Помилка API: {(int)ex.StatusCode.Value}"; }
        catch (TaskCanceledException) { error = "API не відповідає."; }
        catch (System.Text.Json.JsonException) { error = "Не вдалося прочитати відповідь API."; }
    }
}
'@

Write-Text 'src/Web/Components/Pages/OrderEdit.razor' @'
@page "/orders/{Id}"
@using Web.Contracts
@using Web.Services
@using System.Text.RegularExpressions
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
    protected override async Task OnParametersSetAsync()
    {
        error = null;
        editContext = null;
        if (IsNew) model = new();
        else
        {
            try
            {
                var found = await Api.FindAsync(Id);
                if (found is null) { error = "404: Замовлення не знайдено."; return; }
                model = found;
            }
            catch (HttpRequestException) { error = "Не вдалося отримати замовлення. Перевірте API."; return; }
            catch (TaskCanceledException) { error = "API не відповідає."; return; }
            catch (System.Text.Json.JsonException) { error = "Не вдалося прочитати відповідь API."; return; }
        }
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
                        var property = typeof(OrderLineModel).GetProperties().FirstOrDefault(p => p.Name.Equals(match.Groups[2].Value, StringComparison.OrdinalIgnoreCase));
                        field = new FieldIdentifier(model.Lines[index], property?.Name ?? match.Groups[2].Value);
                    }
                    else
                    {
                        var name = key.TrimStart('$', '.');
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
}
'@

Write-Text 'src/Web/Components/Layout/NavMenu.razor' @'
<div class="top-row ps-3 navbar navbar-dark">
    <div class="container-fluid"><a class="navbar-brand" href="">CrossApp</a></div>
</div>
<nav class="nav flex-column p-3">
    <NavLink class="nav-link text-light" href="" Match="NavLinkMatch.All">Головна</NavLink>
    <NavLink class="nav-link text-light" href="orders">Замовлення</NavLink>
</nav>
'@


$webConfig = Get-Content 'src/Web/appsettings.json' -Raw -Encoding UTF8 | ConvertFrom-Json
$webConfig | Add-Member -NotePropertyName Api -NotePropertyValue ([pscustomobject]@{BaseUrl='http://localhost:5080'}) -Force
Write-Text 'src/Web/appsettings.json' ($webConfig | ConvertTo-Json -Depth 50)
$webProgram = Get-Content 'src/Web/Program.cs' -Raw -Encoding UTF8
$webAnchor = 'var app = builder.Build();'
if (!$webProgram.Contains($webAnchor)) { throw 'Unexpected Web Program.cs' }
$webRegistration = @'
var apiBaseUrl = builder.Configuration["Api:BaseUrl"]
    ?? throw new InvalidOperationException("Api:BaseUrl is missing");
builder.Services.AddHttpClient<Web.Services.OrdersApiClient>(client =>
{
    client.BaseAddress = new Uri(apiBaseUrl);
    client.Timeout = TimeSpan.FromSeconds(10);
});
'@
$webProgram = $webProgram.Replace($webAnchor, "$webRegistration`r`n$webAnchor").Replace('app.UseHttpsRedirection();', '')
Write-Text 'src/Web/Program.cs' $webProgram
$apiProgram = Get-Content 'src/Api/Program.cs' -Raw -Encoding UTF8
$apiAnchor = 'var app = builder.Build();'
if (!$apiProgram.Contains($apiAnchor) -or !$apiProgram.Contains('app.MapOrders()')) { throw 'Unexpected API Program.cs; inspect it before changing CORS.' }
if ($apiProgram -match '\.AddCors\(' -or $apiProgram -match '\.UseCors\(') { throw 'API already contains CORS configuration; inspect existing policy.' }
$apiConfig = Get-Content 'src/Api/appsettings.json' -Raw -Encoding UTF8 | ConvertFrom-Json
$apiConfig | Add-Member -NotePropertyName Cors -NotePropertyValue ([pscustomobject]@{WebOrigin='http://localhost:5090'}) -Force
Write-Text 'src/Api/appsettings.json' ($apiConfig | ConvertTo-Json -Depth 50)
$apiRegistration = @'
var webOrigin = builder.Configuration["Cors:WebOrigin"]
    ?? throw new InvalidOperationException("Cors:WebOrigin is missing");
builder.Services.AddCors(options => options.AddPolicy("web", policy =>
    policy.WithOrigins(webOrigin).AllowAnyHeader().AllowAnyMethod()));
'@
$apiProgram = $apiProgram.Replace($apiAnchor, "$apiRegistration`r`n$apiAnchor").Replace('app.MapOrders()', "app.UseCors(`"web`");`r`napp.MapOrders()")
Write-Text 'src/Api/Program.cs' $apiProgram
$readme = @'

## ЛР12 — Blazor Web App

Web працює в режимі Interactive Server: C# виконується на сервері Web, браузер отримує оновлення UI через SignalR. Web використовує типізований OrdersApiClient і не має посилання на Infrastructure або доступу до SQLite.

Термінал 1: `dotnet run --project src/Api --urls http://localhost:5080`

Термінал 2: `dotnet run --project src/Web --urls http://localhost:5090`

Список: http://localhost:5090/orders. Scalar: http://localhost:5080/scalar/v1.

Конфігурація: `Api:BaseUrl` у Web та `Cors:WebOrigin` у Api. CORS дозволяє браузерні запити з указаного origin; для server-to-server HttpClient у Interactive Server він не потрібний.

| Сторінка | Маршрут UI | API | Коди |
|---|---|---|---|
| Список | /orders | GET /api/orders | 200 |
| Створення | /orders/new | POST /api/orders | 201, 400, 409 |
| Редагування | /orders/{id} | GET, PUT /api/orders/{id} | 200, 400, 404, 409 |

'@
$oldReadme = if (Test-Path 'README.md') { Get-Content 'README.md' -Raw -Encoding UTF8 } else { '' }
Write-Text 'README.md' ($oldReadme + "`r`n" + $readme)
Run-Dotnet build CrossApp.slnx
Run-Dotnet test CrossApp.slnx --no-build
Write-Host 'Lab12 files generated. Run both applications, verify UI, then commit.' -ForegroundColor Green
