using PhoneCallsMauiApp.Views;

namespace PhoneCallsMauiApp;

/// <summary>Маршрути Shell для форм (сторінки списків оголошені в AppShell.xaml).</summary>
public static class Routes
{
    public const string SubscriberEdit = "subscriber-edit";
    public const string CityEdit = "city-edit";
    public const string CallEdit = "call-edit";

    public static void Register()
    {
        Routing.RegisterRoute(SubscriberEdit, typeof(SubscriberEditPage));
        Routing.RegisterRoute(CityEdit, typeof(CityEditPage));
        Routing.RegisterRoute(CallEdit, typeof(CallEditPage));
    }
}
