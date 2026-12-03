using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.EntityFrameworkCore;
using PhoneCallsMauiApp.Data;

namespace PhoneCallsMauiApp.ViewModels;

/// <summary>Рядок списку міст.</summary>
public record CityListItem(int Id, string CityName, string PhoneCode, decimal TariffPerMinute, int CallsCount, int Minutes, decimal Total);

/// <summary>Міста й тарифи: перегляд, додавання, редагування, видалення.</summary>
public partial class CitiesViewModel(ServiceBag services) : BaseViewModel(services)
{
    [ObservableProperty] public partial List<CityListItem> Items { get; set; } = [];

    [RelayCommand]
    private Task LoadAsync() => RunAsync(async () =>
    {
        await using var db = await OpenDbAsync();
        Items = await db.Cities.AsNoTracking()
            .OrderBy(c => c.CityName)
            .Select(c => new CityListItem(
                c.CityId, c.CityName, c.PhoneCode, c.TariffPerMinute,
                c.Calls.Count(),
                c.Calls.Sum(x => x.DurationMin),
                c.Calls.Sum(x => x.DurationMin) * c.TariffPerMinute))
            .ToListAsync();
    });

    [RelayCommand]
    private Task AddAsync() => Shell.Current.GoToAsync($"{Routes.CityEdit}?id=0");

    [RelayCommand]
    private Task EditAsync(CityListItem item) => Shell.Current.GoToAsync($"{Routes.CityEdit}?id={item.Id}");

    [RelayCommand]
    private Task ShowCallsAsync(CityListItem item) => Shell.Current.GoToAsync($"//calls?cityId={item.Id}");

    [RelayCommand]
    private async Task DeleteAsync(CityListItem item)
    {
        if (!await Dialogs.ConfirmAsync("Видалення", $"Видалити місто «{item.CityName}»?"))
            return;

        await RunAsync(async () =>
        {
            await using var db = await OpenDbAsync();
            var reason = await new DataRules(db).WhyCannotDeleteCityAsync(item.Id);
            if (reason is not null)
            {
                await Dialogs.AlertAsync("Видалення неможливе", reason);
                return;
            }

            if (await db.Cities.Where(c => c.CityId == item.Id).ExecuteDeleteAsync() == 0)
                await Dialogs.AlertAsync("Видалення", "Місто вже видалено.");
        });
        await LoadAsync();
    }
}
