using Google.Protobuf.WellKnownTypes;
using PhoneCallsGrpcServer.Models;
using Proto = PhoneCalls.Grpc;

namespace PhoneCallsGrpcServer.Services;

/// <summary>Перетворення між сутностями EF Core і повідомленнями protobuf.</summary>
public static class Mapping
{
    // ---------- Абоненти

    public static Proto.Subscriber ToProto(this Subscriber s, int callsCount = 0) => new()
    {
        Id = s.SubscriberId,
        LastName = s.LastName,
        FirstName = s.FirstName,
        MiddleName = s.MiddleName ?? "",   // у protobuf рядок не буває null
        PhoneNumber = s.PhoneNumber,
        Street = s.Street,
        House = s.House,
        Apartment = s.Apartment ?? "",
        CallsCount = callsCount,
    };

    /// <summary>Повідомлення → сутність; заодно прибирає зайві пробіли, "" необов'язкових полів → NULL.</summary>
    public static Subscriber ToEntity(this Proto.Subscriber s) => new()
    {
        SubscriberId = s.Id,
        LastName = s.LastName.Trim(),
        FirstName = s.FirstName.Trim(),
        MiddleName = NullIfEmpty(s.MiddleName),
        PhoneNumber = s.PhoneNumber.Trim(),
        Street = s.Street.Trim(),
        House = s.House.Trim(),
        Apartment = NullIfEmpty(s.Apartment),
    };

    // ---------- Міста

    public static Proto.City ToProto(this City c, int callsCount = 0, int minutes = 0) => new()
    {
        Id = c.CityId,
        CityName = c.CityName,
        PhoneCode = c.PhoneCode,
        TariffPerMinute = c.TariffPerMinute,
        CallsCount = callsCount,
        Minutes = minutes,
    };

    public static City ToEntity(this Proto.City c) => new()
    {
        CityId = c.Id,
        CityName = c.CityName.Trim(),
        PhoneCode = c.PhoneCode.Trim(),
        TariffPerMinute = c.TariffPerMinute,
    };

    // ---------- Розмови

    /// <summary>Розмова з даними абонента й міста (вони мають бути завантажені через Include).</summary>
    public static Proto.Call ToProto(this Call c) => new()
    {
        Id = c.CallId,
        SubscriberId = c.SubscriberId,
        CityId = c.CityId,
        CallDate = ToTimestamp(c.CallDate),
        DurationMin = c.DurationMin,
        SubscriberName = c.Subscriber.FullName,
        SubscriberPhone = c.Subscriber.PhoneNumber,
        CityName = c.City.CityName,
        PhoneCode = c.City.PhoneCode,
        TariffPerMinute = c.City.TariffPerMinute,
        Cost = c.Cost,
    };

    public static Call ToEntity(this Proto.Call c) => new()
    {
        CallId = c.Id,
        SubscriberId = c.SubscriberId,
        CityId = c.CityId,
        CallDate = c.CallDate is null ? default : FromTimestamp(c.CallDate),
        DurationMin = c.DurationMin,
    };

    // ---------- Дата й час
    // У БД зберігається місцевий час (datetime2), а Timestamp — момент часу в UTC.

    public static Timestamp ToTimestamp(DateTime local) =>
        Timestamp.FromDateTime(DateTime.SpecifyKind(local, DateTimeKind.Local).ToUniversalTime());

    public static DateTime FromTimestamp(Timestamp ts)
    {
        var local = ts.ToDateTime().ToLocalTime();
        // Секунди відкидаємо: у застосунку дата розмови вказується з точністю до хвилини
        return new DateTime(local.Year, local.Month, local.Day, local.Hour, local.Minute, 0, DateTimeKind.Unspecified);
    }

    private static string? NullIfEmpty(string s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();
}
