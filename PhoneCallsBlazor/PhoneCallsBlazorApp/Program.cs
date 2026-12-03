using System.Globalization;
using Microsoft.EntityFrameworkCore;
using PhoneCallsBlazorApp.Components;
using PhoneCallsBlazorApp.Data;
using PhoneCallsBlazorApp.Services;

var builder = WebApplication.CreateBuilder(args);

// ---------- Blazor (Interactive Server) ----------
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

// ---------- EF Core ----------
// У Blazor Server компонент живе довго (поки відкрита вкладка), тому замість одного DbContext на запит
// використовується фабрика: кожна операція створює короткоживучий контекст і одразу його звільняє.
builder.Services.AddDbContextFactory<PhoneCallsContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("PhoneCalls")));

builder.Services.AddScoped<Notifier>();

var app = builder.Build();

// Створюємо БД з початковими даними (ЛР №1), якщо її ще немає
await using (var db = await app.Services.GetRequiredService<IDbContextFactory<PhoneCallsContext>>().CreateDbContextAsync())
{
    await db.Database.EnsureCreatedAsync();
}

// Українська культура, але з крапкою як десятковим роздільником.
// Задаємо за замовчуванням для всіх потоків, бо обробники подій Blazor виконуються поза HTTP-запитом.
var culture = (CultureInfo)CultureInfo.GetCultureInfo("uk-UA").Clone();
culture.NumberFormat.NumberDecimalSeparator = ".";
culture.NumberFormat.CurrencyDecimalSeparator = ".";
CultureInfo.DefaultThreadCurrentCulture = culture;
CultureInfo.DefaultThreadCurrentUICulture = culture;

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();

app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
