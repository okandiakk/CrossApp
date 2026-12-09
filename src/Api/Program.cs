using System.Text.Encodings.Web;
using Library.Contracts;
using Api.Endpoints;
using Api.Errors;
using Api.Validation;
using Core;
using Core.Abstractions;
using Core.Storage;
using FluentValidation;
using Scalar.AspNetCore;
using Infrastructure;
using Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.ConfigureHttpJsonOptions(o =>
    o.SerializerOptions.Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping);

builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<DomainExceptionHandler>(); // DomainException -> 409; решта -> 500

builder.Services.AddSingleton<IValidator<SaveBookRequest>, SaveBookRequestValidator>();

// --- CORS (лаба 12): потрібен для браузерних клієнтів з іншим origin (Blazor WebAssembly) ---
var webOrigin = builder.Configuration["Cors:WebOrigin"] ?? "http://localhost:5090";
builder.Services.AddCors(o => o.AddPolicy("web", p =>
    p.WithOrigins(webOrigin).AllowAnyHeader().AllowAnyMethod()));

// --- база даних SQLite (лаба 11) ---
string rawConnection = builder.Configuration.GetConnectionString("AppDb") ?? "Data Source=data/app.db";
var csb = new SqliteConnectionStringBuilder(rawConnection) { ForeignKeys = true };
if (!Path.IsPathRooted(csb.DataSource))
{
    // відносний шлях завжди від каталогу застосунку, а не від поточного каталогу
    string full = Path.Combine(builder.Environment.ContentRootPath, csb.DataSource);
    Directory.CreateDirectory(Path.GetDirectoryName(full)!);
    csb.DataSource = full;
}

builder.Services.AddDbContext<AppDbContext>(o => o.UseSqlite(csb.ConnectionString)); // Scoped за замовчуванням
builder.Services.AddScoped<IBookStore, EfBookStore>();
builder.Services.AddScoped<IBookCopyStore, EfBookCopyStore>();

WebApplication app = builder.Build();

// У Development схема й початкові дані з'являються самі; у Production лише командою dotnet ef database update.
bool migrate = builder.Configuration.GetValue("Database:MigrateOnStartup", app.Environment.IsDevelopment());
bool seed = builder.Configuration.GetValue("Database:Seed", app.Environment.IsDevelopment());
if (migrate)
{
    using IServiceScope scope = app.Services.CreateScope();
    AppDbContext db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.Migrate();          // застосовує міграції, а не EnsureCreated
    if (seed)
        DatabaseSeeder.Seed(db);
}

app.Use(async (context, next) =>
{
    try
    {
        await next(context);
    }
    catch (BadHttpRequestException)
    {
        if (context.Response.HasStarted)
            throw;

        context.Response.StatusCode = StatusCodes.Status400BadRequest;
        await Results.Problem(
            title: "Некоректний параметр запиту або формат JSON.",
            statusCode: StatusCodes.Status400BadRequest
        ).ExecuteAsync(context);
    }
});

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseCors("web");   // обов'язково до MapBooks()

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

app.MapGet("/health", () => Results.Ok(new { status = "ok" }));
app.MapBooks();

app.Run();

// Робить тип Program доступним для WebApplicationFactory<Program> в інтеграційних тестах.
public partial class Program { }