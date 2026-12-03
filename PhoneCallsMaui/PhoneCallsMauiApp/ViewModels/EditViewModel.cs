using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PhoneCallsMauiApp.Data;
using PhoneCallsMauiApp.Services;

namespace PhoneCallsMauiApp.ViewModels;

/// <summary>
/// Основа форм створення / редагування. Сторінка відкривається маршрутом <c>…?id=5</c> (редагування)
/// або без id (створення). Збереження: атрибути валідації → бізнес-правила (<see cref="DataRules"/>) → БД.
/// </summary>
public abstract partial class EditViewModel(ServiceBag services) : BaseViewModel(services), IQueryAttributable
{
    protected int Id { get; private set; }
    protected IDictionary<string, object> Query { get; private set; } = new Dictionary<string, object>();

    public bool IsNew => Id == 0;

    /// <summary>Помилки біля полів форми.</summary>
    [ObservableProperty] public partial FieldErrors Errors { get; set; } = FieldErrors.None;

    /// <summary>Загальне повідомлення над формою (є помилки, запис не знайдено тощо).</summary>
    [ObservableProperty] public partial string? Summary { get; set; }

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        Query = query;
        Id = query.TryGetValue("id", out var v) && int.TryParse(v?.ToString(), out var id) ? id : 0;
        OnPropertyChanged(nameof(IsNew));
        LoadCommand.Execute(null);
    }

    protected int? QueryInt(string key) =>
        Query.TryGetValue(key, out var v) && int.TryParse(v?.ToString(), out var i) ? i : null;

    [RelayCommand]
    private Task LoadAsync() => RunAsync(async () =>
    {
        Errors = FieldErrors.None;
        Summary = null;
        await using var db = await OpenDbAsync();
        if (!await LoadCoreAsync(db))
        {
            await Dialogs.AlertAsync("Не знайдено", "Запис не знайдено — можливо, його вже видалено.");
            await GoBackAsync();
        }
    });

    [RelayCommand]
    private Task SaveAsync() => RunAsync(async () =>
    {
        await using var db = await OpenDbAsync();

        var errors = await ValidateAsync(db);
        Errors = new FieldErrors(errors);
        if (errors.Count > 0)
        {
            Summary = "Виправте помилки у формі.";
            return;
        }

        Summary = null;
        await SaveCoreAsync(db);
        await db.SaveChangesAsync();
        await GoBackAsync();
    });

    [RelayCommand]
    private Task CancelAsync() => GoBackAsync();

    /// <summary>Завантажує дані форми; повертає false, якщо запис для редагування не знайдено.</summary>
    protected abstract Task<bool> LoadCoreAsync(PhoneCallsContext db);

    /// <summary>Перевіряє введення; повертає помилки «поле → повідомлення».</summary>
    protected abstract Task<Dictionary<string, List<string>>> ValidateAsync(PhoneCallsContext db);

    /// <summary>Додає або оновлює сутність у контексті (SaveChanges викликає база).</summary>
    protected abstract Task SaveCoreAsync(PhoneCallsContext db);

    protected static string? NullIfEmpty(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();
}
