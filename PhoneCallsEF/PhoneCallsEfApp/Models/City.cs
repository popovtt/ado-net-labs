namespace PhoneCallsEfApp.Models;

/// <summary>Місто: назва, телефонний код і тариф за 1 хвилину розмови.</summary>
public class City
{
    public int CityId { get; set; }
    public string CityName { get; set; } = "";
    public string PhoneCode { get; set; } = "";
    public decimal TariffPerMinute { get; set; }

    public List<Call> Calls { get; set; } = new();
}
