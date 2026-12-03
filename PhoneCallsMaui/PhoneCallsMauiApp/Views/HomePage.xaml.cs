using PhoneCallsMauiApp.ViewModels;

namespace PhoneCallsMauiApp.Views;

public partial class HomePage : ContentPage
{
    private readonly HomeViewModel _vm;

    public HomePage(HomeViewModel vm)
    {
        InitializeComponent();
        BindingContext = _vm = vm;
    }

    /// <summary>Дані могли змінитися на інших сторінках — оновлюємо при кожному поверненні.</summary>
    protected override void OnAppearing()
    {
        base.OnAppearing();
        _vm.LoadCommand.Execute(null);
    }
}
