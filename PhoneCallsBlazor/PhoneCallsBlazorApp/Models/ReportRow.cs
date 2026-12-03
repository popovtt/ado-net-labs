namespace PhoneCallsBlazorApp.Models;

/// <summary>Рядок звіту «Підсумки по абонентах» на головній сторінці.</summary>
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
