using System.ComponentModel.DataAnnotations;

namespace PhoneCallsApi.Dtos;

// Контракт API. Сутності EF Core назовні не віддаються: відповіді містять лише потрібні поля
// (у т.ч. обчислювані — кількість розмов, вартість), а вхідні моделі — лише те, що може змінювати клієнт.
// JSON — camelCase: { "id": 1, "lastName": "…" }.

// ---------- Абоненти ----------

/// <summary>Рядок списку абонентів.</summary>
public record SubscriberListItem(int Id, string FullName, string PhoneNumber, string Address, int CallsCount);

/// <summary>Абонент для форми редагування.</summary>
public record SubscriberDto(int Id, string LastName, string FirstName, string? MiddleName,
                            string PhoneNumber, string Street, string House, string? Apartment);

/// <summary>Дані для створення / зміни абонента.</summary>
public class SubscriberInput
{
    [Required(ErrorMessage = "Вкажіть прізвище")]
    [StringLength(50, ErrorMessage = "Не більше {1} символів")]
    public string LastName { get; set; } = "";

    [Required(ErrorMessage = "Вкажіть ім'я")]
    [StringLength(50, ErrorMessage = "Не більше {1} символів")]
    public string FirstName { get; set; } = "";

    [StringLength(50, ErrorMessage = "Не більше {1} символів")]
    public string? MiddleName { get; set; }

    [Required(ErrorMessage = "Вкажіть телефонний номер")]
    [RegularExpression(@"^[\d\-\s\(\)\+]{5,20}$", ErrorMessage = "Номер може містити цифри, пробіли, дефіси, дужки та + (5–20 символів)")]
    public string PhoneNumber { get; set; } = "";

    [Required(ErrorMessage = "Вкажіть вулицю")]
    [StringLength(100, ErrorMessage = "Не більше {1} символів")]
    public string Street { get; set; } = "";

    [Required(ErrorMessage = "Вкажіть номер будинку")]
    [StringLength(10, ErrorMessage = "Не більше {1} символів")]
    public string House { get; set; } = "";

    [StringLength(10, ErrorMessage = "Не більше {1} символів")]
    public string? Apartment { get; set; }
}

// ---------- Міста ----------

/// <summary>Місто з тарифом і підсумками розмов з ним.</summary>
public record CityDto(int Id, string CityName, string PhoneCode, decimal TariffPerMinute,
                      int CallsCount, int Minutes, decimal Total);

public class CityInput
{
    [Required(ErrorMessage = "Вкажіть назву міста")]
    [StringLength(50, ErrorMessage = "Не більше {1} символів")]
    public string CityName { get; set; } = "";

    [Required(ErrorMessage = "Вкажіть телефонний код")]
    [RegularExpression(@"^\d{3,6}$", ErrorMessage = "Код має містити від 3 до 6 цифр")]
    public string PhoneCode { get; set; } = "";

    [Required(ErrorMessage = "Вкажіть тариф")]
    [Range(typeof(decimal), "0.01", "999.99", ParseLimitsInInvariantCulture = true,
           ErrorMessage = "Тариф має бути від {1} до {2} грн")]
    public decimal? TariffPerMinute { get; set; }
}

// ---------- Розмови ----------

/// <summary>Розмова з даними абонента й міста та обчисленою вартістю.</summary>
public record CallDto(int Id, int SubscriberId, string Subscriber, int CityId, string City, string PhoneCode,
                      DateTime CallDate, int DurationMin, decimal Tariff, decimal Cost);

/// <summary>Список розмов за фільтром і підсумки по ньому.</summary>
public record CallListDto(List<CallDto> Items, int TotalMinutes, decimal TotalCost);

public class CallInput
{
    [Required(ErrorMessage = "Оберіть абонента")]
    [Range(1, int.MaxValue, ErrorMessage = "Оберіть абонента")]
    public int? SubscriberId { get; set; }

    [Required(ErrorMessage = "Оберіть місто")]
    [Range(1, int.MaxValue, ErrorMessage = "Оберіть місто")]
    public int? CityId { get; set; }

    /// <summary>Місцевий час без часового поясу, напр. "2026-11-14T14:50".</summary>
    [Required(ErrorMessage = "Вкажіть дату й час розмови")]
    public DateTime? CallDate { get; set; }

    [Required(ErrorMessage = "Вкажіть тривалість")]
    [Range(1, 1440, ErrorMessage = "Тривалість має бути від {1} до {2} хв")]
    public int? DurationMin { get; set; }
}

// ---------- Звіт ----------

public record ReportRowDto(int SubscriberId, string Subscriber, string Phone, int Calls, int Cities, int Minutes, decimal Total);

public record SummaryDto(int SubscribersCount, int CitiesCount, int CallsCount, decimal TotalCost, List<ReportRowDto> Rows);
