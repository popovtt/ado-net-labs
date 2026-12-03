using PhoneCalls.Grpc;

namespace PhoneCallsGrpcClient.Models;

// Моделі форм. Валідація виконується на gRPC-сервері (єдине джерело правил), а сервер повертає
// помилки з іменами полів, що збігаються з іменами властивостей цих класів.

public class SubscriberForm
{
    public int Id { get; set; }
    public string LastName { get; set; } = "";
    public string FirstName { get; set; } = "";
    public string? MiddleName { get; set; }
    public string PhoneNumber { get; set; } = "";
    public string Street { get; set; } = "";
    public string House { get; set; } = "";
    public string? Apartment { get; set; }

    public static SubscriberForm From(Subscriber s) => new()
    {
        Id = s.Id, LastName = s.LastName, FirstName = s.FirstName, MiddleName = s.MiddleName,
        PhoneNumber = s.PhoneNumber, Street = s.Street, House = s.House, Apartment = s.Apartment,
    };

    // У protobuf рядок не може бути null, тому порожні значення передаються як ""
    public Subscriber ToProto() => new()
    {
        Id = Id, LastName = LastName ?? "", FirstName = FirstName ?? "", MiddleName = MiddleName ?? "",
        PhoneNumber = PhoneNumber ?? "", Street = Street ?? "", House = House ?? "", Apartment = Apartment ?? "",
    };
}

public class CityForm
{
    public int Id { get; set; }
    public string CityName { get; set; } = "";
    public string PhoneCode { get; set; } = "";
    public decimal TariffPerMinute { get; set; }

    public static CityForm From(City c) => new()
    {
        Id = c.Id, CityName = c.CityName, PhoneCode = c.PhoneCode, TariffPerMinute = c.TariffPerMinute,
    };

    public City ToProto() => new()
    {
        Id = Id, CityName = CityName ?? "", PhoneCode = PhoneCode ?? "", TariffPerMinute = TariffPerMinute,
    };
}

public class CallForm
{
    public int Id { get; set; }
    public int SubscriberId { get; set; }
    public int CityId { get; set; }
    public DateTime CallDate { get; set; }
    public int DurationMin { get; set; }

    public static CallForm From(Call c) => new()
    {
        Id = c.Id, SubscriberId = c.SubscriberId, CityId = c.CityId, CallDate = c.LocalDate, DurationMin = c.DurationMin,
    };

    public Call ToProto() => new()
    {
        Id = Id, SubscriberId = SubscriberId, CityId = CityId, CallDate = CallDate.ToTimestamp(), DurationMin = DurationMin,
    };
}
