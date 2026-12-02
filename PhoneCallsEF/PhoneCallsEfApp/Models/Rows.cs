using System.ComponentModel;

namespace PhoneCallsEfApp.Models;

// Рядки для відображення в таблицях. DisplayName задає заголовок колонки в DataGridView.

public record SubscriberRow(
    [property: DisplayName("№")] int Id,
    [property: DisplayName("Прізвище")] string LastName,
    [property: DisplayName("Ім'я")] string FirstName,
    [property: DisplayName("По батькові")] string? MiddleName,
    [property: DisplayName("Телефон")] string Phone,
    [property: DisplayName("Домашня адреса")] string Address);

public record CityRow(
    [property: DisplayName("№")] int Id,
    [property: DisplayName("Місто")] string City,
    [property: DisplayName("Телефонний код")] string Code,
    [property: DisplayName("Тариф, грн/хв")] decimal Tariff);

public record CallRow(
    [property: DisplayName("Дата")] DateTime Date,
    [property: DisplayName("Абонент")] string Subscriber,
    [property: DisplayName("Телефон абонента")] string Phone,
    [property: DisplayName("Місто")] string City,
    [property: DisplayName("Код міста")] string Code,
    [property: DisplayName("Тривалість, хв")] int Minutes,
    [property: DisplayName("Тариф, грн/хв")] decimal Tariff,
    [property: DisplayName("Вартість, грн")] decimal Cost);

public record ReportRow(
    [property: DisplayName("Абонент")] string Subscriber,
    [property: DisplayName("Телефон")] string Phone,
    [property: DisplayName("Кількість розмов")] int Calls,
    [property: DisplayName("Різних міст")] int Cities,
    [property: DisplayName("Хвилин")] int Minutes,
    [property: DisplayName("Сума, грн")] decimal Total);

public record ComboItem(int Id, string Name);
