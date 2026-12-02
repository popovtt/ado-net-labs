using System.Globalization;
using System.Reflection;
using System.Text.Encodings.Web;
using System.Text.Unicode;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.WebEncoders;
using PhoneCallsRazorApp.Data;

var builder = WebApplication.CreateBuilder(args);

// ---------- Razor Pages + Web API ----------
builder.Services.AddRazorPages();
builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Encoder = JavaScriptEncoder.Create(UnicodeRanges.All));

// Українські повідомлення про помилки прив'язки моделі (і для сторінок, і для API)
builder.Services.Configure<MvcOptions>(options =>
{
    var m = options.ModelBindingMessageProvider;
    m.SetValueMustNotBeNullAccessor(_ => "Поле обов'язкове");
    m.SetMissingKeyOrValueAccessor(() => "Поле обов'язкове");
    m.SetValueMustBeANumberAccessor(field => $"Поле «{field}» має бути числом");
    m.SetAttemptedValueIsInvalidAccessor((value, field) => $"Значення «{value}» недійсне для поля «{field}»");
    m.SetUnknownValueIsInvalidAccessor(field => $"Недійсне значення поля «{field}»");
    m.SetValueIsInvalidAccessor(value => $"Значення «{value}» недійсне");
    m.SetMissingRequestBodyRequiredValueAccessor(() => "Потрібне тіло запиту у форматі JSON");
});

// У Web API ModelState перевіряється вручну в діях контролерів, щоб помилки атрибутів
// і бізнес-правил (DataRules) поверталися клієнту разом, однією відповіддю 400
builder.Services.Configure<ApiBehaviorOptions>(o => o.SuppressModelStateInvalidFilter = true);

// Обов'язковість полів задана явними [Required] з українськими повідомленнями
builder.Services.Configure<MvcOptions>(o => o.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true);

// Не кодувати кирилицю в HTML як &#x...;
builder.Services.Configure<WebEncoderOptions>(o =>
    o.TextEncoderSettings = new TextEncoderSettings(UnicodeRanges.All));

// ---------- EF Core ----------
builder.Services.AddDbContext<PhoneCallsContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("PhoneCalls")));
builder.Services.AddScoped<DataRules>();

// ---------- Swagger (документація й тестування Web API) ----------
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(o =>
{
    var xml = Path.Combine(AppContext.BaseDirectory, $"{Assembly.GetExecutingAssembly().GetName().Name}.xml");
    if (File.Exists(xml)) o.IncludeXmlComments(xml);
});

var app = builder.Build();

// Створюємо БД з початковими даними, якщо її ще немає
using (var scope = app.Services.CreateScope())
{
    scope.ServiceProvider.GetRequiredService<PhoneCallsContext>().Database.EnsureCreated();
}

// Українська культура, але з крапкою як десятковим роздільником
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
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseRequestLocalization(localization);
app.UseHttpsRedirection();

app.UseSwagger();
app.UseSwaggerUI();   // /swagger

app.UseRouting();
app.UseAuthorization();

app.MapStaticAssets();
app.MapRazorPages().WithStaticAssets();
app.MapControllers();

app.Run();
