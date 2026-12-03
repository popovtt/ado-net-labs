using System.Globalization;
using Microsoft.EntityFrameworkCore;
using PhoneCallsGrpcServer.Data;
using PhoneCallsGrpcServer.Services;

var builder = WebApplication.CreateBuilder(args);

// ---------- gRPC ----------
builder.Services.AddGrpc(o => o.EnableDetailedErrors = builder.Environment.IsDevelopment());
builder.Services.AddGrpcReflection();   // опис сервісів для grpcurl / Postman

// ---------- EF Core ----------
// Кожен виклик gRPC — окремий запит HTTP/2 зі своєю областю DI, тож звичайного scoped DbContext достатньо
builder.Services.AddDbContext<PhoneCallsContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("PhoneCalls")));
builder.Services.AddScoped<DataRules>();
builder.Services.AddSingleton<ChangeNotifier>();

var app = builder.Build();

// Створюємо БД з початковими даними (ЛР №1), якщо її ще немає
using (var scope = app.Services.CreateScope())
{
    scope.ServiceProvider.GetRequiredService<PhoneCallsContext>().Database.EnsureCreated();
}

// Українські формати дат у текстах сповіщень
CultureInfo.DefaultThreadCurrentCulture = CultureInfo.GetCultureInfo("uk-UA");

app.MapGrpcService<SubscriberGrpcService>();
app.MapGrpcService<CityGrpcService>();
app.MapGrpcService<CallGrpcService>();
app.MapGrpcService<ReportGrpcService>();

if (app.Environment.IsDevelopment())
    app.MapGrpcReflectionService();

app.MapGet("/", () => "gRPC-сервер «Телефонні розмови». Звертатися до нього потрібно gRPC-клієнтом (HTTP/2), " +
                      "напр. PhoneCallsGrpcClient або grpcurl.");

app.Run();
