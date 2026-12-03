using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.EntityFrameworkCore;
using PhoneCallsMauiApp.Data;
using PhoneCallsMauiApp.Models;
using PhoneCallsMauiApp.Services;

namespace PhoneCallsMauiApp.ViewModels;

/// <summary>
/// Форма міста. Назва й код прив'язані до сутності, а тариф вводиться як текст:
/// так некоректне число («1,5а») стає помилкою біля поля, а не мовчки відкидається прив'язкою.
/// </summary>
public partial class CityEditViewModel(ServiceBag services) : EditViewModel(services)
{
    [ObservableProperty] public partial City Item { get; set; } = new();

    [ObservableProperty] public partial string TariffText { get; set; } = "";

    protected override async Task<bool> LoadCoreAsync(PhoneCallsContext db)
    {
        Title = IsNew ? "Нове місто" : "Редагування міста";
        if (IsNew)
        {
            Item = new City();
            TariffText = "";
            return true;
        }

        var item = await db.Cities.AsNoTracking().FirstOrDefaultAsync(c => c.CityId == Id);
        if (item is null) return false;
        Item = item;
        TariffText = item.TariffPerMinute.ToString("0.00", CultureInfo.CurrentCulture);
        return true;
    }

    protected override async Task<Dictionary<string, List<string>>> ValidateAsync(PhoneCallsContext db)
    {
        Item.CityName = Item.CityName?.Trim() ?? "";
        Item.PhoneCode = Item.PhoneCode?.Trim() ?? "";
        OnPropertyChanged(nameof(Item));

        var tariffOk = TryParseDecimal(TariffText, out var tariff);
        Item.TariffPerMinute = tariffOk ? tariff : 0;

        var errors = FieldErrors.Validate(Item);
        if (!tariffOk)
        {
            errors.Remove(nameof(City.TariffPerMinute));
            FieldErrors.Add(errors, nameof(City.TariffPerMinute),
                string.IsNullOrWhiteSpace(TariffText) ? "Вкажіть тариф" : "Тариф має бути числом, напр. 1,25");
        }

        FieldErrors.Merge(errors, await new DataRules(db).CheckCityAsync(Item));
        return errors;
    }

    protected override Task SaveCoreAsync(PhoneCallsContext db)
    {
        if (IsNew) db.Cities.Add(Item);
        else db.Cities.Update(Item);
        return Task.CompletedTask;
    }

    /// <summary>Приймає і кому, і крапку як десятковий роздільник.</summary>
    internal static bool TryParseDecimal(string? text, out decimal value) =>
        decimal.TryParse((text ?? "").Trim().Replace(" ", "").Replace(',', '.'),
            NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out value);
}
