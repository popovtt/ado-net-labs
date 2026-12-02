namespace PhoneCallsMvcApp.Models;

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

public class HomeViewModel
{
    public int SubscribersCount { get; set; }
    public int CitiesCount { get; set; }
    public int CallsCount { get; set; }
    public decimal TotalCost { get; set; }
    public List<ReportRow> Report { get; set; } = new();
}
