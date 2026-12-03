using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.EntityFrameworkCore;
using PhoneCallsMauiApp.Data;

namespace PhoneCallsMauiApp.ViewModels;

/// <summary>Рядок списку абонентів.</summary>
public record SubscriberListItem(int Id, string FullName, string PhoneNumber, string Address, int CallsCount);

/// <summary>Список абонентів: пошук, додавання, редагування, видалення.</summary>
public partial class SubscribersViewModel(ServiceBag services) : BaseViewModel(services)
{
    private CancellationTokenSource? _searchDelay;

    [ObservableProperty] public partial List<SubscriberListItem> Items { get; set; } = [];

    /// <summary>Пошук за ПІБ, телефоном або вулицею — «на льоту», з невеликою затримкою після введення.</summary>
    [ObservableProperty] public partial string Search { get; set; } = "";

    partial void OnSearchChanged(string value)
    {
        _searchDelay?.Cancel();
        _searchDelay = new CancellationTokenSource();
        var token = _searchDelay.Token;
        Task.Delay(300, token).ContinueWith(_ => MainThread.BeginInvokeOnMainThread(() => LoadCommand.Execute(null)),
            token, TaskContinuationOptions.OnlyOnRanToCompletion, TaskScheduler.Default);
    }

    [RelayCommand]
    private Task LoadAsync() => RunAsync(async () =>
    {
        await using var db = await OpenDbAsync();
        var query = db.Subscribers.AsNoTracking();

        var s = Search.Trim();
        if (s.Length > 0)
            query = query.Where(x => x.LastName.Contains(s) || x.FirstName.Contains(s) || (x.MiddleName != null && x.MiddleName.Contains(s))
                                     || x.PhoneNumber.Contains(s) || x.Street.Contains(s));

        Items = await query
            .OrderBy(x => x.LastName).ThenBy(x => x.FirstName)
            .Select(x => new SubscriberListItem(
                x.SubscriberId,
                x.LastName + " " + x.FirstName + (x.MiddleName != null ? " " + x.MiddleName : ""),
                x.PhoneNumber,
                x.Street + ", буд. " + x.House + (x.Apartment != null ? ", кв. " + x.Apartment : ""),
                x.Calls.Count()))
            .ToListAsync();
    });

    [RelayCommand]
    private Task AddAsync() => Shell.Current.GoToAsync($"{Routes.SubscriberEdit}?id=0");

    [RelayCommand]
    private Task EditAsync(SubscriberListItem item) =>
        Shell.Current.GoToAsync($"{Routes.SubscriberEdit}?id={item.Id}");

    [RelayCommand]
    private Task ShowCallsAsync(SubscriberListItem item) =>
        Shell.Current.GoToAsync($"//calls?subscriberId={item.Id}");

    [RelayCommand]
    private async Task DeleteAsync(SubscriberListItem item)
    {
        if (!await Dialogs.ConfirmAsync("Видалення", $"Видалити абонента «{item.FullName}»?"))
            return;

        await RunAsync(async () =>
        {
            await using var db = await OpenDbAsync();
            var reason = await new DataRules(db).WhyCannotDeleteSubscriberAsync(item.Id);
            if (reason is not null)
            {
                await Dialogs.AlertAsync("Видалення неможливе", reason);
                return;
            }

            var deleted = await db.Subscribers.Where(x => x.SubscriberId == item.Id).ExecuteDeleteAsync();
            if (deleted == 0)
                await Dialogs.AlertAsync("Видалення", "Абонента вже видалено.");
        });
        await LoadAsync();
    }
}
