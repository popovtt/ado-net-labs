using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.EntityFrameworkCore;
using PhoneCallsRazorApp.Models;

namespace PhoneCallsRazorApp.Data;

/// <summary>
/// Бізнес-правила, які не можна виразити атрибутами валідації (унікальність, існування зв'язаних записів тощо).
/// Використовуються і Razor Pages, і Web API, щоб правила були однакові.
/// </summary>
public class DataRules(PhoneCallsContext db)
{
    public async Task<List<(string Field, string Error)>> CheckSubscriberAsync(Subscriber s)
    {
        var errors = new List<(string, string)>();
        if (await db.Subscribers.AnyAsync(x => x.PhoneNumber == s.PhoneNumber && x.SubscriberId != s.SubscriberId))
            errors.Add((nameof(Subscriber.PhoneNumber), "Абонент з таким номером уже існує"));
        return errors;
    }

    public async Task<List<(string Field, string Error)>> CheckCityAsync(City c)
    {
        var errors = new List<(string, string)>();
        if (await db.Cities.AnyAsync(x => x.CityName == c.CityName && x.CityId != c.CityId))
            errors.Add((nameof(City.CityName), "Місто з такою назвою вже існує"));
        if (await db.Cities.AnyAsync(x => x.PhoneCode == c.PhoneCode && x.CityId != c.CityId))
            errors.Add((nameof(City.PhoneCode), "Місто з таким кодом уже існує"));
        return errors;
    }

    public async Task<List<(string Field, string Error)>> CheckCallAsync(Call c)
    {
        var errors = new List<(string, string)>();
        if (!await db.Subscribers.AnyAsync(s => s.SubscriberId == c.SubscriberId))
            errors.Add((nameof(Call.SubscriberId), "Оберіть абонента зі списку"));
        if (!await db.Cities.AnyAsync(x => x.CityId == c.CityId))
            errors.Add((nameof(Call.CityId), "Оберіть місто зі списку"));
        if (c.CallDate > DateTime.Now)
            errors.Add((nameof(Call.CallDate), "Дата розмови не може бути в майбутньому"));
        return errors;
    }

    /// <summary>Повертає причину, чому абонента не можна видалити, або null.</summary>
    public async Task<string?> WhyCannotDeleteSubscriberAsync(int id) =>
        await db.Calls.AnyAsync(c => c.SubscriberId == id)
            ? "Не можна видалити абонента, у якого є розмови. Спочатку видаліть його розмови."
            : null;

    /// <summary>Повертає причину, чому місто не можна видалити, або null.</summary>
    public async Task<string?> WhyCannotDeleteCityAsync(int id) =>
        await db.Calls.AnyAsync(c => c.CityId == id)
            ? "Не можна видалити місто, з яким є розмови. Спочатку видаліть ці розмови."
            : null;
}

public static class ModelStateExtensions
{
    /// <summary>Додає помилки правил у ModelState (prefix — ім'я властивості PageModel, напр. "Subscriber").</summary>
    public static void AddErrors(this ModelStateDictionary modelState,
                                 IEnumerable<(string Field, string Error)> errors, string prefix = "")
    {
        foreach (var (field, error) in errors)
            modelState.AddModelError(prefix == "" ? field : $"{prefix}.{field}", error);
    }
}
