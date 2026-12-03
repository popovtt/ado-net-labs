using System.ComponentModel.DataAnnotations;

namespace PhoneCallsMauiApp.Services;

/// <summary>
/// Помилки валідації «поле → повідомлення». У XAML: <c>{Binding Errors[PhoneNumber]}</c>.
/// Об'єкт незмінний: після кожної перевірки модель представлення створює новий і повідомляє про зміну
/// властивості <c>Errors</c>, тож оновлюються всі прив'язки до неї.
/// </summary>
public class FieldErrors
{
    public static readonly FieldErrors None = new(new Dictionary<string, List<string>>());

    private readonly Dictionary<string, List<string>> _errors;

    public FieldErrors(Dictionary<string, List<string>> errors) => _errors = errors;

    /// <summary>Повідомлення для поля (кожне з нового рядка) або null, якщо помилок немає.</summary>
    public string? this[string field] =>
        _errors.TryGetValue(field, out var list) && list.Count > 0 ? string.Join(Environment.NewLine, list) : null;

    public bool HasErrors => _errors.Count > 0;

    /// <summary>Перевіряє атрибути валідації ([Required], [Range]…) і додає помилки бізнес-правил.</summary>
    public static Dictionary<string, List<string>> Validate(object model)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(model, new ValidationContext(model), results, validateAllProperties: true);

        var errors = new Dictionary<string, List<string>>();
        foreach (var r in results)
            foreach (var member in r.MemberNames.DefaultIfEmpty(""))
                Add(errors, member, r.ErrorMessage ?? "Невірне значення");
        return errors;
    }

    public static void Add(Dictionary<string, List<string>> errors, string field, string message)
    {
        if (!errors.TryGetValue(field, out var list))
            errors[field] = list = [];
        list.Add(message);
    }

    /// <summary>
    /// Додає помилки бізнес-правил до полів, які пройшли перевірку атрибутами
    /// (щоб не показувати під полем дві схожі помилки, напр. «Оберіть абонента» двічі).
    /// </summary>
    public static void Merge(Dictionary<string, List<string>> target, Dictionary<string, List<string>> source)
    {
        foreach (var (field, messages) in source)
            if (!target.ContainsKey(field))
                foreach (var m in messages)
                    Add(target, field, m);
    }
}
