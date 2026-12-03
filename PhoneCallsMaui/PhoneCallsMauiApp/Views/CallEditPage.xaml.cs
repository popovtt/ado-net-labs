using PhoneCallsMauiApp.ViewModels;

namespace PhoneCallsMauiApp.Views;

/// <summary>Створення / редагування розмови.</summary>
public partial class CallEditPage : ContentPage
{
    public CallEditPage(CallEditViewModel vm)
    {
        InitializeComponent();
        BindingContext = vm;
    }
}
