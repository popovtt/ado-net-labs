using System.Globalization;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding.Metadata;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using PhoneCallsApi.Data;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

// ---------- Web API ----------
builder.Services.AddControllers(o =>
        // Ключі помилок валідації — як імена полів у JSON (camelCase): "phoneNumber", а не "PhoneNumber"
        o.ModelMetadataDetailsProviders.Add(new SystemTextJsonValidationMetadataProvider()))
    // Автоматичну відповідь 400 вимкнено: дії самі об'єднують помилки атрибутів і бізнес-правил
    // (ApiControllerBase.ValidationResult), щоб усі помилки форми приходили однією відповіддю
    .ConfigureApiBehaviorOptions(o => o.SuppressModelStateInvalidFilter = true);
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<DbExceptionHandler>();
builder.Services.AddOpenApi();   // опис API: /openapi/v1.json, інтерактивна документація: /scalar

// ---------- EF Core ----------
builder.Services.AddDbContext<PhoneCallsContext>(o =>
    o.UseSqlServer(builder.Configuration.GetConnectionString("PhoneCalls")));
builder.Services.AddScoped<DataRules>();

var app = builder.Build();

// Створюємо БД з початковими даними (ЛР №1), якщо її ще немає
using (var scope = app.Services.CreateScope())
    scope.ServiceProvider.GetRequiredService<PhoneCallsContext>().Database.EnsureCreated();

// Українські повідомлення та формати у відповідях сервера
CultureInfo.DefaultThreadCurrentCulture = CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.GetCultureInfo("uk-UA");

app.UseExceptionHandler();   // необроблені винятки → application/problem+json
app.UseStatusCodePages();    // порожні 4xx/5xx → теж problem+json

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference(o => o.WithTitle("Телефонні розмови — Web API"));
}

// Клієнт TypeScript (зібраний Vite у wwwroot)
app.UseDefaultFiles();
app.UseStaticFiles();

app.MapControllers();
// Невідомі адреси /api/... — 404 у форматі API, а не сторінка клієнта
app.Map("/api/{**rest}", () => Results.Problem(title: "Не знайдено", statusCode: 404));
// Решта адрес (/subscribers, /calls?…) — маршрути клієнта: віддаємо index.html
app.MapFallbackToFile("index.html");

app.Run();

/// <summary>
/// Перетворює помилки SQL Server, що виникають при одночасних змінах (дані змінилися між перевіркою
/// DataRules і записом), у зрозумілі відповіді 409 замість 500.
/// </summary>
internal sealed class DbExceptionHandler(IProblemDetailsService problems) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext http, Exception ex, CancellationToken ct)
    {
        var sql = ex as SqlException ?? ex.InnerException as SqlException;
        string? detail = sql?.Number switch
        {
            547 => "Операцію відхилено: є пов'язані записи (розмови).",
            2601 or 2627 => "Такий запис уже існує (порушено унікальність).",
            _ => null,
        };
        if (ex is DbUpdateConcurrencyException)
            detail = "Запис уже змінив або видалив інший користувач. Оновіть сторінку.";
        if (detail is null) return false;

        http.Response.StatusCode = StatusCodes.Status409Conflict;
        return await problems.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = http,
            Exception = ex,
            ProblemDetails = new ProblemDetails { Status = 409, Title = "Конфлікт даних", Detail = detail },
        });
    }
}
