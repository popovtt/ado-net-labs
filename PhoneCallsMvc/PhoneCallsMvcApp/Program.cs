using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Unicode;
using Microsoft.Extensions.WebEncoders;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;
using PhoneCallsMvcApp.Data;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews(options =>
{
    // Українські повідомлення про помилки прив'язки моделі
    var m = options.ModelBindingMessageProvider;
    m.SetValueMustNotBeNullAccessor(_ => "Поле обов'язкове");
    m.SetMissingKeyOrValueAccessor(() => "Поле обов'язкове");
    m.SetValueMustBeANumberAccessor(field => $"Поле «{field}» має бути числом");
    m.SetAttemptedValueIsInvalidAccessor((value, field) => $"Значення «{value}» недійсне для поля «{field}»");
    m.SetUnknownValueIsInvalidAccessor(field => $"Недійсне значення поля «{field}»");
    m.SetValueIsInvalidAccessor(value => $"Значення «{value}» недійсне");
});

// Не кодувати кирилицю в HTML як &#x...; (сторінки читабельні у «Перегляді коду»)
builder.Services.Configure<WebEncoderOptions>(o =>
    o.TextEncoderSettings = new TextEncoderSettings(UnicodeRanges.All));

builder.Services.AddDbContext<PhoneCallsContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("PhoneCalls")));

var app = builder.Build();

// Створюємо БД з початковими даними, якщо її ще немає
using (var scope = app.Services.CreateScope())
{
    scope.ServiceProvider.GetRequiredService<PhoneCallsContext>().Database.EnsureCreated();
}

// Українська культура (дати дд.ММ.рррр), але з крапкою як десятковим роздільником,
// щоб числа однаково розумів і сервер, і клієнтська валідація jQuery
var culture = (CultureInfo)CultureInfo.GetCultureInfo("uk-UA").Clone();
culture.NumberFormat.NumberDecimalSeparator = ".";
culture.NumberFormat.CurrencyDecimalSeparator = ".";
var localization = new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture(culture),
    SupportedCultures = [culture],
    SupportedUICultures = [culture],
};
localization.RequestCultureProviders.Clear();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseRequestLocalization(localization);
app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
