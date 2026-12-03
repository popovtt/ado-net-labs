using PhoneCallsMauiApp.ViewModels;

namespace PhoneCallsMauiApp.Views;

/// <summary>Створення / редагування міста.</summary>
public partial class CityEditPage : ContentPage
{
    public CityEditPage(CityEditViewModel vm)
    {
        InitializeComponent();
        BindingContext = vm;
    }
}
