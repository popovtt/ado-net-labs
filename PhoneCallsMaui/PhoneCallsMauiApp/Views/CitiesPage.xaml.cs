using PhoneCallsMauiApp.ViewModels;

namespace PhoneCallsMauiApp.Views;

public partial class CitiesPage : ContentPage
{
    private readonly CitiesViewModel _vm;

    public CitiesPage(CitiesViewModel vm)
    {
        InitializeComponent();
        BindingContext = _vm = vm;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        _vm.LoadCommand.Execute(null);
    }
}
