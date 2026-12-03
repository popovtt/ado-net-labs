using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.EntityFrameworkCore;
using PhoneCallsMauiApp.Data;

namespace PhoneCallsMauiApp.ViewModels;

/// <summary>Елемент випадного списку (абонент або місто). Id = 0 — «усі».</summary>
public record LookupItem(int Id, string Label, decimal Tariff = 0)
{
    public override string ToString() => Label;
}

/// <summary>Рядок списку розмов з обчисленою вартістю.</summary>
public record CallListItem(int Id, DateTime CallDate, string Subscriber, string City, string PhoneCode,
                           int DurationMin, decimal Tariff, decimal Cost);

/// <summary>
/// Телефонні розмови: фільтр за абонентом і містом, підсумки, додавання, редагування, видалення.
/// Фільтр можна задати й переходом з інших сторінок: <c>//calls?subscriberId=3</c> або <c>?cityId=2</c>.
/// </summary>
public partial class CallsViewModel(ServiceBag services) : BaseViewModel(services), IQueryAttributable
{
    private bool _suppressFilter;
    private int? _pendingSubscriberId, _pendingCityId;

    [ObservableProperty] public partial List<LookupItem> SubscriberFilter { get; set; } = [];
    [ObservableProperty] public partial List<LookupItem> CityFilter { get; set; } = [];
    [ObservableProperty] public partial LookupItem? SelectedSubscriber { get; set; }
    [ObservableProperty] public partial LookupItem? SelectedCity { get; set; }

    [ObservableProperty] public partial List<CallListItem> Items { get; set; } = [];
    [ObservableProperty] public partial int TotalMinutes { get; set; }
    [ObservableProperty] public partial decimal TotalCost { get; set; }

    partial void OnSelectedSubscriberChanged(LookupItem? value) => FilterChanged();
    partial void OnSelectedCityChanged(LookupItem? value) => FilterChanged();

    private void FilterChanged()
    {
        if (!_suppressFilter) LoadCallsCommand.Execute(null);
    }

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        // Перехід з фільтром: застосовується при наступному завантаженні (OnAppearing сторінки)
        if (query.Count == 0) return;
        _pendingSubscriberId = query.TryGetValue("subscriberId", out var s) && int.TryParse(s?.ToString(), out var sid) ? sid : 0;
        _pendingCityId = query.TryGetValue("cityId", out var c) && int.TryParse(c?.ToString(), out var cid) ? cid : 0;
        query.Clear();
    }

    /// <summary>Оновлює списки для фільтрів (їх могли змінити на інших сторінках) і самі розмови.</summary>
    [RelayCommand]
    private Task LoadAsync() => RunAsync(async () =>
    {
        await using var db = await OpenDbAsync();

        var subscribers = await db.Subscribers.AsNoTracking()
            .OrderBy(s => s.LastName).ThenBy(s => s.FirstName)
            .Select(s => new LookupItem(s.SubscriberId, s.LastName + " " + s.FirstName + " (" + s.PhoneNumber + ")", 0))
            .ToListAsync();
        var cities = await db.Cities.AsNoTracking()
            .OrderBy(c => c.CityName)
            .Select(c => new LookupItem(c.CityId, c.CityName + " (" + c.PhoneCode + ")", c.TariffPerMinute))
            .ToListAsync();

        var subscriberId = _pendingSubscriberId ?? SelectedSubscriber?.Id ?? 0;
        var cityId = _pendingCityId ?? SelectedCity?.Id ?? 0;
        _pendingSubscriberId = _pendingCityId = null;

        // Заміна ItemsSource у Picker скидає вибір, тому спершу списки, потім вибір — без зайвих запитів
        _suppressFilter = true;
        try
        {
            SubscriberFilter = [new LookupItem(0, "— усі абоненти —"), .. subscribers];
            CityFilter = [new LookupItem(0, "— усі міста —"), .. cities];
            SelectedSubscriber = SubscriberFilter.FirstOrDefault(x => x.Id == subscriberId) ?? SubscriberFilter[0];
            SelectedCity = CityFilter.FirstOrDefault(x => x.Id == cityId) ?? CityFilter[0];
        }
        finally
        {
            _suppressFilter = false;
        }

        await LoadCallsCoreAsync(db);
    });

    [RelayCommand]
    private Task LoadCallsAsync() => RunAsync(async () =>
    {
        await using var db = await OpenDbAsync();
        await LoadCallsCoreAsync(db);
    });

    private async Task LoadCallsCoreAsync(PhoneCallsContext db)
    {
        var query = db.Calls.AsNoTracking();
        if (SelectedSubscriber is { Id: > 0 } s) query = query.Where(c => c.SubscriberId == s.Id);
        if (SelectedCity is { Id: > 0 } ci) query = query.Where(c => c.CityId == ci.Id);

        Items = await query
            .OrderByDescending(c => c.CallDate)
            .Select(c => new CallListItem(
                c.CallId, c.CallDate,
                c.Subscriber.LastName + " " + c.Subscriber.FirstName,
                c.City.CityName, c.City.PhoneCode,
                c.DurationMin, c.City.TariffPerMinute,
                c.DurationMin * c.City.TariffPerMinute))
            .ToListAsync();

        TotalMinutes = Items.Sum(c => c.DurationMin);
        TotalCost = Items.Sum(c => c.Cost);
    }

    [RelayCommand]
    private void ClearFilter()
    {
        _suppressFilter = true;
        SelectedSubscriber = SubscriberFilter.FirstOrDefault();
        SelectedCity = CityFilter.FirstOrDefault();
        _suppressFilter = false;
        LoadCallsCommand.Execute(null);
    }

    /// <summary>Нова розмова; абонент і місто з фільтра підставляються у форму.</summary>
    [RelayCommand]
    private Task AddAsync() => Shell.Current.GoToAsync(
        $"{Routes.CallEdit}?id=0&subscriberId={SelectedSubscriber?.Id ?? 0}&cityId={SelectedCity?.Id ?? 0}");

    [RelayCommand]
    private Task EditAsync(CallListItem item) => Shell.Current.GoToAsync($"{Routes.CallEdit}?id={item.Id}");

    [RelayCommand]
    private async Task DeleteAsync(CallListItem item)
    {
        if (!await Dialogs.ConfirmAsync("Видалення",
                $"Видалити розмову {item.Subscriber} з містом {item.City} від {item.CallDate:g}?"))
            return;

        await RunAsync(async () =>
        {
            await using var db = await OpenDbAsync();
            if (await db.Calls.Where(c => c.CallId == item.Id).ExecuteDeleteAsync() == 0)
                await Dialogs.AlertAsync("Видалення", "Розмову вже видалено.");
        });
        await LoadCallsAsync();
    }
}
