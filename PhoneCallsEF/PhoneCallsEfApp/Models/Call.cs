namespace PhoneCallsEfApp.Models;

/// <summary>Телефонна розмова абонента з містом.</summary>
public class Call
{
    public int CallId { get; set; }
    public DateTime CallDate { get; set; }
    public int DurationMin { get; set; }

    public int SubscriberId { get; set; }
    public Subscriber Subscriber { get; set; } = null!;

    public int CityId { get; set; }
    public City City { get; set; } = null!;
}
