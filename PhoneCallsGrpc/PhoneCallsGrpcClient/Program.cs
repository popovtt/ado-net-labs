using System.Globalization;
using PhoneCalls.Grpc;
using PhoneCallsGrpcClient.Components;
using PhoneCallsGrpcClient.Services;

var builder = WebApplication.CreateBuilder(args);

// ---------- Blazor (Interactive Server) ----------
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

// ---------- gRPC-клієнти ----------
// Клієнт не має доступу до БД: усі дані він отримує й змінює лише через gRPC-сервіси сервера.
var serverAddress = new Uri(builder.Configuration["GrpcServer"] ?? "http://localhost:5077");
builder.Services.AddGrpcClient<SubscriberService.SubscriberServiceClient>(o => o.Address = serverAddress);
builder.Services.AddGrpcClient<CityService.CityServiceClient>(o => o.Address = serverAddress);
builder.Services.AddGrpcClient<CallService.CallServiceClient>(o => o.Address = serverAddress);
builder.Services.AddGrpcClient<ReportService.ReportServiceClient>(o => o.Address = serverAddress);

// Фонова підписка на потік змін (server streaming)
builder.Services.AddSingleton<ChangeFeed>();
builder.Services.AddHostedService(sp => sp.GetRequiredService<ChangeFeed>());

builder.Services.AddScoped<Notifier>();

var app = builder.Build();

// Українська культура, але з крапкою як десятковим роздільником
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

app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
