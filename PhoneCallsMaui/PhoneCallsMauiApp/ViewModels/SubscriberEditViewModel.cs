using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.EntityFrameworkCore;
using PhoneCallsMauiApp.Data;
using PhoneCallsMauiApp.Models;
using PhoneCallsMauiApp.Services;

namespace PhoneCallsMauiApp.ViewModels;

/// <summary>Форма абонента: поля прив'язані напряму до сутності <see cref="Subscriber"/>.</summary>
public partial class SubscriberEditViewModel(ServiceBag services) : EditViewModel(services)
{
    [ObservableProperty] public partial Subscriber Item { get; set; } = new();

    protected override async Task<bool> LoadCoreAsync(PhoneCallsContext db)
    {
        Title = IsNew ? "Новий абонент" : "Редагування абонента";
        if (IsNew)
        {
            Item = new Subscriber();
            return true;
        }

        var item = await db.Subscribers.AsNoTracking().FirstOrDefaultAsync(s => s.SubscriberId == Id);
        if (item is null) return false;
        Item = item;
        return true;
    }

    protected override async Task<Dictionary<string, List<string>>> ValidateAsync(PhoneCallsContext db)
    {
        // Порожні необов'язкові поля зберігаються як NULL, зайві пробіли прибираються
        var s = Item;
        s.LastName = s.LastName?.Trim() ?? "";
        s.FirstName = s.FirstName?.Trim() ?? "";
        s.MiddleName = NullIfEmpty(s.MiddleName);
        s.PhoneNumber = s.PhoneNumber?.Trim() ?? "";
        s.Street = s.Street?.Trim() ?? "";
        s.House = s.House?.Trim() ?? "";
        s.Apartment = NullIfEmpty(s.Apartment);
        OnPropertyChanged(nameof(Item));

        var errors = FieldErrors.Validate(s);
        FieldErrors.Merge(errors, await new DataRules(db).CheckSubscriberAsync(s));
        return errors;
    }

    protected override Task SaveCoreAsync(PhoneCallsContext db)
    {
        if (IsNew) db.Subscribers.Add(Item);
        else db.Subscribers.Update(Item);
        return Task.CompletedTask;
    }
}
