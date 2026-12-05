using System.Text.Json;
using Microsoft.AspNetCore.Mvc;

namespace PhoneCallsApi.Controllers;

/// <summary>
/// Спільні відповіді з помилками у форматі RFC 9457 (application/problem+json),
/// однакові для атрибутів валідації та бізнес-правил, — клієнт обробляє їх одним кодом.
/// </summary>
[ApiController]
[Produces("application/json")]
public abstract class ApiControllerBase : ControllerBase
{
    /// <summary>
    /// Об'єднує помилки атрибутів (ModelState) і бізнес-правил <see cref="Data.DataRules"/> в одну відповідь 400,
    /// щоб користувач одразу бачив усі помилки, а не «Київ уже існує» лише після виправлення коду міста.
    /// Помилка правила не додається до поля, яке вже має помилку атрибута (без дублів «Оберіть абонента»).
    /// Повертає null, якщо помилок немає. (Автоматичну відповідь 400 вимкнено в Program.cs.)
    /// </summary>
    protected ActionResult? ValidationResult(Dictionary<string, List<string>> ruleErrors)
    {
        foreach (var (field, messages) in ruleErrors)
        {
            var key = JsonNamingPolicy.CamelCase.ConvertName(field);
            if (ModelState.TryGetValue(key, out var entry) && entry.Errors.Count > 0) continue;
            foreach (var m in messages)
                ModelState.AddModelError(key, m);
        }
        return ModelState.IsValid ? null : ValidationProblem(ModelState);
    }

    /// <summary>Тіло запиту порожнє або не розібране (некоректний JSON).</summary>
    protected ActionResult BadBody()
    {
        if (ModelState.IsValid)   // порожнє тіло: параметр nullable, тож MVC помилки не додає
            ModelState.AddModelError("", "Тіло запиту порожнє: очікується JSON-об'єкт");
        return ValidationProblem(ModelState);
    }

    /// <summary>409: дію не можна виконати через стан даних (напр., є пов'язані розмови).</summary>
    protected ObjectResult ConflictProblem(string detail) =>
        Problem(title: "Операцію відхилено", detail: detail, statusCode: StatusCodes.Status409Conflict);

    protected ObjectResult NotFoundProblem(string detail) =>
        Problem(title: "Не знайдено", detail: detail, statusCode: StatusCodes.Status404NotFound);

    protected static string? NullIfEmpty(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();
}
