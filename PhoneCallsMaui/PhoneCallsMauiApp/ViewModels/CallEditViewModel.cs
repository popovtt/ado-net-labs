using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.EntityFrameworkCore;
using PhoneCallsMauiApp.Data;
using PhoneCallsMauiApp.Models;
using PhoneCallsMauiApp.Services;

namespace PhoneCallsMauiApp.ViewModels;

/// <summary>
/// Форма розмови: абонент і місто зі списків, дата й час окремими полями,
/// вартість перераховується під час введення.
/// </summary>
public partial class CallEditViewModel(ServiceBag services) : EditViewModel(services)
{
    [ObservableProperty] public partial List<LookupItem> Subscribers { get; set; } = [];
    [ObservableProperty] public partial List<LookupItem> Cities { get; set; } = [];

    [ObservableProperty] public partial LookupItem? SelectedSubscriber { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CostText))]
    public partial LookupItem? SelectedCity { get; set; }

    [ObservableProperty] public partial DateTime? Date { get; set; } = DateTime.Today;
    [ObservableProperty] public partial TimeSpan? Time { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CostText))]
    public partial string DurationText { get; set; } = "";

    public DateTime MaxDate => DateTime.Today;

    /// <summary>Попередній розрахунок: тривалість × тариф вибраного міста.</summary>
    public string CostText =>
        SelectedCity is { } city && int.TryParse(DurationText, out var minutes) && minutes > 0
            ? $"{minutes} хв × {city.Tariff:N2} грн = {minutes * city.Tariff:N2} грн"
            : "—";

    protected override async Task<bool> LoadCoreAsync(PhoneCallsContext db)
    {
        Title = IsNew ? "Нова розмова" : "Редагування розмови";

        Subscribers = await db.Subscribers.AsNoTracking()
            .OrderBy(s => s.LastName).ThenBy(s => s.FirstName)
            .Select(s => new LookupItem(s.SubscriberId, s.LastName + " " + s.FirstName + " (" + s.PhoneNumber + ")", 0))
            .ToListAsync();
        // Тариф форматується на клієнті (українська кома), а не в SQL
        Cities = (await db.Cities.AsNoTracking().OrderBy(c => c.CityName).ToListAsync())
            .Select(c => new LookupItem(c.CityId, $"{c.CityName} ({c.PhoneCode}), {c.TariffPerMinute:N2} грн/хв", c.TariffPerMinute))
            .ToList();

        Call call;
        if (IsNew)
        {
            var now = DateTime.Now;
            call = new Call
            {
                SubscriberId = QueryInt("subscriberId") ?? 0,
                CityId = QueryInt("cityId") ?? 0,
                CallDate = now.Date.AddHours(now.Hour).AddMinutes(now.Minute),
            };
        }
        else
        {
            var found = await db.Calls.AsNoTracking().FirstOrDefaultAsync(c => c.CallId == Id);
            if (found is null) return false;
            call = found;
        }

        SelectedSubscriber = Subscribers.FirstOrDefault(s => s.Id == call.SubscriberId);
        SelectedCity = Cities.FirstOrDefault(c => c.Id == call.CityId);
        Date = call.CallDate.Date;
        Time = call.CallDate.TimeOfDay;
        DurationText = IsNew ? "" : call.DurationMin.ToString();
        return true;
    }

    private Call BuildCall(out bool durationOk)
    {
        durationOk = int.TryParse(DurationText?.Trim(), out var minutes);
        return new Call
        {
            CallId = Id,
            SubscriberId = SelectedSubscriber?.Id ?? 0,
            CityId = SelectedCity?.Id ?? 0,
            CallDate = (Date ?? DateTime.Today).Date + (Time ?? TimeSpan.Zero),
            DurationMin = durationOk ? minutes : 0,
        };
    }

    protected override async Task<Dictionary<string, List<string>>> ValidateAsync(PhoneCallsContext db)
    {
        var call = BuildCall(out var durationOk);
        var errors = FieldErrors.Validate(call);
        if (!durationOk)
        {
            errors.Remove(nameof(Call.DurationMin));
            FieldErrors.Add(errors, nameof(Call.DurationMin),
                string.IsNullOrWhiteSpace(DurationText) ? "Вкажіть тривалість" : "Тривалість — ціле число хвилин");
        }

        FieldErrors.Merge(errors, await new DataRules(db).CheckCallAsync(call));
        return errors;
    }

    protected override Task SaveCoreAsync(PhoneCallsContext db)
    {
        var call = BuildCall(out _);
        if (IsNew) db.Calls.Add(call);
        else db.Calls.Update(call);
        return Task.CompletedTask;
    }
}
