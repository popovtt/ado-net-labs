namespace PhoneCallsEfApp.Models;

/// <summary>Абонент: ПІБ, телефонний номер і домашня адреса.</summary>
public class Subscriber
{
    public int SubscriberId { get; set; }
    public string LastName { get; set; } = "";
    public string FirstName { get; set; } = "";
    public string? MiddleName { get; set; }
    public string PhoneNumber { get; set; } = "";
    public string Street { get; set; } = "";
    public string House { get; set; } = "";
    public string? Apartment { get; set; }

    public List<Call> Calls { get; set; } = new();
}
