namespace PhoneCallsRazorApp.Models;

/// <summary>Розмова в API-відповіді: разом з іменем абонента, містом і вартістю.</summary>
public record CallDto(
    int CallId,
    DateTime CallDate,
    int SubscriberId,
    string Subscriber,
    string SubscriberPhone,
    int CityId,
    string City,
    string PhoneCode,
    int DurationMin,
    decimal TariffPerMinute,
    decimal Cost);

/// <summary>Рядок звіту на головній сторінці.</summary>
public class ReportRow
{
    public int SubscriberId { get; set; }
    public string Subscriber { get; set; } = "";
    public string Phone { get; set; } = "";
    public int Calls { get; set; }
    public int Cities { get; set; }
    public int Minutes { get; set; }
    public decimal Total { get; set; }
}
