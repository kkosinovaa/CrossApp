using Api.Contracts;
using Api.Errors;
using Api.Validation;
using FluentValidation;
using Api.Endpoints;
using Core.Abstractions;
using Infrastructure;
using Infrastructure.Persistence;
using Microsoft.AspNetCore.Routing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();

builder.Services.AddExceptionHandler<DomainExceptionHandler>();

builder.Services.AddScoped<IValidator<SaveOrderRequest>,
    SaveOrderRequestValidator>();

builder.Services.Configure<RouteHandlerOptions>(
    options => options.ThrowOnBadRequest = false);

var raw = builder.Configuration.GetConnectionString("AppDb")
    ?? "Data Source=data/app.db";

var csb = new SqliteConnectionStringBuilder(raw);

if (!Path.IsPathRooted(csb.DataSource))
{
    csb.DataSource = Path.GetFullPath(
        Path.Combine(
            builder.Environment.ContentRootPath,
            csb.DataSource));
}

Directory.CreateDirectory(
    Path.GetDirectoryName(csb.DataSource)!);

builder.Services.AddDbContext<AppDbContext>(
    options => options.UseSqlite(csb.ConnectionString));

builder.Services.AddScoped<IOrderStore, EfOrderStore>();

var webOrigin = builder.Configuration["Cors:WebOrigin"]
    ?? throw new InvalidOperationException("Cors:WebOrigin is missing");
builder.Services.AddCors(options => options.AddPolicy("web", policy =>
    policy.WithOrigins(webOrigin).AllowAnyHeader().AllowAnyMethod()));
var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();

    var db = scope.ServiceProvider
        .GetRequiredService<AppDbContext>();

    db.Database.Migrate();

    app.MapOpenApi();
    app.MapScalarApiReference();
}

app.MapGet("/health",
    () => TypedResults.Ok(new { status = "ok" }));

app.UseCors("web");
app.MapOrders();
Api.Endpoints.OrderQueryEndpoints.MapOrderQuery(app);

app.Run();

public partial class Program { }