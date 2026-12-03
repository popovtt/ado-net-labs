using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.EntityFrameworkCore;
using PhoneCallsMauiApp.Models;

namespace PhoneCallsMauiApp.ViewModels;

/// <summary>Головна: загальна статистика й підсумки по абонентах.</summary>
public partial class HomeViewModel(ServiceBag services) : BaseViewModel(services)
{
    private readonly ServiceBag _services = services;
    private List<ReportRow> _all = [];

    [ObservableProperty] public partial int SubscribersCount { get; set; }
    [ObservableProperty] public partial int CitiesCount { get; set; }
    [ObservableProperty] public partial int CallsCount { get; set; }
    [ObservableProperty] public partial decimal TotalCost { get; set; }
    [ObservableProperty] public partial List<ReportRow> Report { get; set; } = [];

    /// <summary>Показати лише абонентів, які дзвонили щонайменше у два різні міста.</summary>
    [ObservableProperty] public partial bool OnlyMultiCity { get; set; }

    partial void OnOnlyMultiCityChanged(bool value) => ApplyFilter();

    [RelayCommand]
    private Task LoadAsync() => RunAsync(async () =>
    {
        await using var db = await OpenDbAsync();

        var report = await db.Subscribers
            .AsNoTracking()
            .Select(s => new ReportRow
            {
                SubscriberId = s.SubscriberId,
                Subscriber = s.LastName + " " + s.FirstName + (s.MiddleName != null ? " " + s.MiddleName : ""),
                Phone = s.PhoneNumber,
                Calls = s.Calls.Count(),
                Cities = s.Calls.Select(c => c.CityId).Distinct().Count(),
                Minutes = s.Calls.Sum(c => c.DurationMin),
                Total = s.Calls.Sum(c => c.DurationMin * c.City.TariffPerMinute),
            })
            .ToListAsync();

        _all = report.OrderByDescending(r => r.Total).ThenBy(r => r.Subscriber).ToList();
        SubscribersCount = _all.Count;
        CitiesCount = await db.Cities.CountAsync();
        CallsCount = _all.Sum(r => r.Calls);
        TotalCost = _all.Sum(r => r.Total);
        ApplyFilter();
    });

    private void ApplyFilter() =>
        Report = _all.Where(r => !OnlyMultiCity || r.Cities >= 2).ToList();

    /// <summary>Перехід до розмов вибраного абонента.</summary>
    [RelayCommand]
    private Task OpenCallsAsync(ReportRow row) =>
        Shell.Current.GoToAsync($"//calls?subscriberId={row.SubscriberId}");

    [RelayCommand]
    private async Task RecreateDatabaseAsync()
    {
        if (!await Dialogs.ConfirmAsync("Перестворити БД",
                "Базу буде видалено й створено заново з початковими даними ЛР №1. Усі зміни буде втрачено. Продовжити?"))
            return;

        await RunAsync(() => _services.DbInitializer.RecreateAsync());
        await LoadAsync();
    }
}
