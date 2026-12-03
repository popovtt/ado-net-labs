using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using PhoneCallsMauiApp.Data;
using PhoneCallsMauiApp.Services;
using PhoneCallsMauiApp.ViewModels;
using PhoneCallsMauiApp.Views;

namespace PhoneCallsMauiApp;

public static class MauiProgram
{
    /// <summary>Окрема база для цієї лабораторної; створюється автоматично з даними ЛР №1.</summary>
    public const string ConnectionString =
        @"Server=(localdb)\MSSQLLocalDB;Database=PhoneCallsMaui;Integrated Security=true;TrustServerCertificate=true";

    public static MauiApp CreateMauiApp()
    {
        // Українські формати чисел і дат (1 234,50; 03.12.2026)
        var uk = CultureInfo.GetCultureInfo("uk-UA");
        CultureInfo.DefaultThreadCurrentCulture = CultureInfo.DefaultThreadCurrentUICulture = uk;
        CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = uk;

        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
            });

        // ---------- EF Core ----------
        // Сторінки живуть довго, а DbContext має бути короткоживучим і не потокобезпечний,
        // тому реєструється фабрика: кожна операція створює власний контекст
        builder.Services.AddDbContextFactory<PhoneCallsContext>(o => o.UseSqlServer(ConnectionString));
        builder.Services.AddSingleton<DbInitializer>();
        builder.Services.AddSingleton<Dialogs>();
        builder.Services.AddSingleton<ServiceBag>();

        // ---------- Сторінки й моделі представлень ----------
        // Списки — одиночні (Shell тримає їх відкритими), форми — нові при кожному відкритті
        builder.Services.AddSingleton<HomePage>().AddSingleton<HomeViewModel>();
        builder.Services.AddSingleton<SubscribersPage>().AddSingleton<SubscribersViewModel>();
        builder.Services.AddSingleton<CitiesPage>().AddSingleton<CitiesViewModel>();
        builder.Services.AddSingleton<CallsPage>().AddSingleton<CallsViewModel>();
        builder.Services.AddTransient<SubscriberEditPage>().AddTransient<SubscriberEditViewModel>();
        builder.Services.AddTransient<CityEditPage>().AddTransient<CityEditViewModel>();
        builder.Services.AddTransient<CallEditPage>().AddTransient<CallEditViewModel>();

#if DEBUG
        builder.Logging.AddDebug();
#endif

        return builder.Build();
    }
}
