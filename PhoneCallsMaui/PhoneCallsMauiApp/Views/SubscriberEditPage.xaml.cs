using PhoneCallsMauiApp.ViewModels;

namespace PhoneCallsMauiApp.Views;

/// <summary>Створення / редагування абонента. Дані завантажує модель представлення за параметром маршруту id.</summary>
public partial class SubscriberEditPage : ContentPage
{
    public SubscriberEditPage(SubscriberEditViewModel vm)
    {
        InitializeComponent();
        BindingContext = vm;
    }
}
