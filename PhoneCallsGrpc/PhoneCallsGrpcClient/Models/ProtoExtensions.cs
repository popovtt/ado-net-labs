using Google.Protobuf.WellKnownTypes;

// Класи, згенеровані з phonecalls.proto, оголошені як partial — доповнюємо їх зручними властивостями для відображення.
namespace PhoneCalls.Grpc;

public partial class Subscriber
{
    public string FullName => $"{LastName} {FirstName} {MiddleName}".Trim();
    public string Address => $"{Street}, буд. {House}" + (Apartment == "" ? "" : $", кв. {Apartment}");
    public string Label => $"{LastName} {FirstName} ({PhoneNumber})";
}

public partial class City
{
    public string Label => $"{CityName} ({PhoneCode})";
}

public partial class Call
{
    /// <summary>Дата розмови в місцевому часі (у protobuf — Timestamp в UTC).</summary>
    public DateTime LocalDate => CallDate?.ToDateTime().ToLocalTime() ?? default;
    public string CityLabel => $"{CityName} ({PhoneCode})";
}

public static class TimestampExtensions
{
    public static Timestamp ToTimestamp(this DateTime local) =>
        Timestamp.FromDateTime(DateTime.SpecifyKind(local, DateTimeKind.Local).ToUniversalTime());
}
