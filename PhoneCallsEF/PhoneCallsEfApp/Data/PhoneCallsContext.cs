using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using PhoneCallsEfApp.Models;

namespace PhoneCallsEfApp.Data;

/// <summary>Контекст EF Core для бази «Телефонні розмови» (підхід Code First).</summary>
public class PhoneCallsContext : DbContext
{
    public const string ConnectionString =
        @"Server=(localdb)\MSSQLLocalDB;Database=PhoneCallsEF;Integrated Security=true;TrustServerCertificate=true";

    /// <summary>Сюди надходять SQL-запити, які генерує EF Core (для вкладки «SQL-лог»).</summary>
    public static Action<string>? SqlLog { get; set; }

    public DbSet<City> Cities => Set<City>();
    public DbSet<Subscriber> Subscribers => Set<Subscriber>();
    public DbSet<Call> Calls => Set<Call>();

    protected override void OnConfiguring(DbContextOptionsBuilder options) =>
        options.UseSqlServer(ConnectionString)
               .LogTo(msg => SqlLog?.Invoke(msg),
                      new[] { DbLoggerCategory.Database.Command.Name },
                      LogLevel.Information);

    protected override void OnModelCreating(ModelBuilder model)
    {
        // ---------- Cities ----------
        model.Entity<City>(e =>
        {
            e.ToTable("Cities", t => t.HasCheckConstraint("CK_Cities_Tariff", "[TariffPerMinute] > 0"));
            e.Property(c => c.CityName).HasMaxLength(50).IsRequired();
            e.Property(c => c.PhoneCode).HasMaxLength(6).IsUnicode(false).IsRequired();
            e.Property(c => c.TariffPerMinute).HasPrecision(6, 2);
            e.HasIndex(c => c.CityName).IsUnique();
            e.HasIndex(c => c.PhoneCode).IsUnique();
        });

        // ---------- Subscribers ----------
        model.Entity<Subscriber>(e =>
        {
            e.ToTable("Subscribers");
            e.Property(s => s.LastName).HasMaxLength(50).IsRequired();
            e.Property(s => s.FirstName).HasMaxLength(50).IsRequired();
            e.Property(s => s.MiddleName).HasMaxLength(50);
            e.Property(s => s.PhoneNumber).HasMaxLength(20).IsUnicode(false).IsRequired();
            e.Property(s => s.Street).HasMaxLength(100).IsRequired();
            e.Property(s => s.House).HasMaxLength(10).IsRequired();
            e.Property(s => s.Apartment).HasMaxLength(10);
            e.HasIndex(s => s.PhoneNumber).IsUnique();
        });

        // ---------- Calls ----------
        model.Entity<Call>(e =>
        {
            e.ToTable("Calls", t => t.HasCheckConstraint("CK_Calls_Duration", "[DurationMin] > 0"));
            e.Property(c => c.CallDate).HasColumnType("datetime2(0)");
            e.HasOne(c => c.Subscriber).WithMany(s => s.Calls)
             .HasForeignKey(c => c.SubscriberId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(c => c.City).WithMany(ci => ci.Calls)
             .HasForeignKey(c => c.CityId).OnDelete(DeleteBehavior.Restrict);
        });

        Seed(model);
    }

    /// <summary>Початкові дані — ті самі, що й у лабораторній №1.</summary>
    private static void Seed(ModelBuilder model)
    {
        model.Entity<City>().HasData(
            new City { CityId = 1, CityName = "Київ",   PhoneCode = "044", TariffPerMinute = 1.20m },
            new City { CityId = 2, CityName = "Львів",  PhoneCode = "032", TariffPerMinute = 1.50m },
            new City { CityId = 3, CityName = "Одеса",  PhoneCode = "048", TariffPerMinute = 1.40m },
            new City { CityId = 4, CityName = "Харків", PhoneCode = "057", TariffPerMinute = 1.30m },
            new City { CityId = 5, CityName = "Дніпро", PhoneCode = "056", TariffPerMinute = 1.35m });

        model.Entity<Subscriber>().HasData(
            new Subscriber { SubscriberId = 1,  LastName = "Шевченко",   FirstName = "Олександр", MiddleName = "Петрович",      PhoneNumber = "41-23-45", Street = "вул. Київська",            House = "12",  Apartment = "5" },
            new Subscriber { SubscriberId = 2,  LastName = "Коваленко",  FirstName = "Марія",     MiddleName = "Іванівна",      PhoneNumber = "42-56-78", Street = "вул. Велика Бердичівська", House = "7",   Apartment = "14" },
            new Subscriber { SubscriberId = 3,  LastName = "Бондаренко", FirstName = "Андрій",    MiddleName = "Миколайович",   PhoneNumber = "43-11-22", Street = "просп. Миру",              House = "45",  Apartment = "101" },
            new Subscriber { SubscriberId = 4,  LastName = "Ткаченко",   FirstName = "Олена",     MiddleName = "Василівна",     PhoneNumber = "44-98-76", Street = "вул. Пушкінська",          House = "3" },
            new Subscriber { SubscriberId = 5,  LastName = "Кравченко",  FirstName = "Дмитро",    MiddleName = "Сергійович",    PhoneNumber = "45-34-12", Street = "вул. Чуднівська",          House = "88",  Apartment = "23" },
            new Subscriber { SubscriberId = 6,  LastName = "Олійник",    FirstName = "Наталія",   MiddleName = "Олегівна",      PhoneNumber = "46-77-01", Street = "вул. Хлібна",              House = "19",  Apartment = "2" },
            new Subscriber { SubscriberId = 7,  LastName = "Мельник",    FirstName = "Ігор",      MiddleName = "Володимирович", PhoneNumber = "47-65-43", Street = "вул. Перемоги",            House = "60",  Apartment = "47" },
            new Subscriber { SubscriberId = 8,  LastName = "Лисенко",    FirstName = "Світлана",  MiddleName = "Андріївна",     PhoneNumber = "48-20-30", Street = "вул. Шевченка",            House = "101" },
            new Subscriber { SubscriberId = 9,  LastName = "Савченко",   FirstName = "Віктор",    MiddleName = "Юрійович",      PhoneNumber = "49-55-66", Street = "вул. Михайлівська",        House = "5",   Apartment = "9" },
            new Subscriber { SubscriberId = 10, LastName = "Руденко",    FirstName = "Ірина",     MiddleName = "Богданівна",    PhoneNumber = "40-12-89", Street = "майдан Корольова",         House = "2",   Apartment = "31" });

        // Абоненти 1–5 дзвонили щонайменше двічі в різні міста
        model.Entity<Call>().HasData(
            new Call { CallId = 1,  SubscriberId = 1, CityId = 1, CallDate = new DateTime(2026, 11, 2, 9, 15, 0),   DurationMin = 12 },
            new Call { CallId = 2,  SubscriberId = 1, CityId = 2, CallDate = new DateTime(2026, 11, 5, 18, 40, 0),  DurationMin = 7 },
            new Call { CallId = 3,  SubscriberId = 1, CityId = 3, CallDate = new DateTime(2026, 11, 20, 12, 5, 0),  DurationMin = 3 },
            new Call { CallId = 4,  SubscriberId = 2, CityId = 3, CallDate = new DateTime(2026, 11, 3, 10, 0, 0),   DurationMin = 15 },
            new Call { CallId = 5,  SubscriberId = 2, CityId = 4, CallDate = new DateTime(2026, 11, 11, 21, 30, 0), DurationMin = 4 },
            new Call { CallId = 6,  SubscriberId = 3, CityId = 1, CallDate = new DateTime(2026, 11, 4, 8, 45, 0),   DurationMin = 9 },
            new Call { CallId = 7,  SubscriberId = 3, CityId = 5, CallDate = new DateTime(2026, 11, 8, 16, 20, 0),  DurationMin = 22 },
            new Call { CallId = 8,  SubscriberId = 3, CityId = 2, CallDate = new DateTime(2026, 11, 25, 19, 10, 0), DurationMin = 6 },
            new Call { CallId = 9,  SubscriberId = 4, CityId = 2, CallDate = new DateTime(2026, 11, 6, 11, 11, 0),  DurationMin = 5 },
            new Call { CallId = 10, SubscriberId = 4, CityId = 4, CallDate = new DateTime(2026, 11, 14, 14, 50, 0), DurationMin = 11 },
            new Call { CallId = 11, SubscriberId = 5, CityId = 5, CallDate = new DateTime(2026, 11, 7, 20, 5, 0),   DurationMin = 8 },
            new Call { CallId = 12, SubscriberId = 5, CityId = 1, CallDate = new DateTime(2026, 11, 18, 13, 35, 0), DurationMin = 14 },
            new Call { CallId = 13, SubscriberId = 6, CityId = 1, CallDate = new DateTime(2026, 11, 9, 17, 0, 0),   DurationMin = 10 },
            new Call { CallId = 14, SubscriberId = 7, CityId = 3, CallDate = new DateTime(2026, 11, 12, 9, 30, 0),  DurationMin = 2 },
            new Call { CallId = 15, SubscriberId = 8, CityId = 4, CallDate = new DateTime(2026, 11, 15, 15, 45, 0), DurationMin = 18 },
            new Call { CallId = 16, SubscriberId = 9, CityId = 5, CallDate = new DateTime(2026, 11, 21, 10, 25, 0), DurationMin = 6 });
    }
}
