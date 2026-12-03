using PhoneCallsMauiApp.ViewModels;

namespace PhoneCallsMauiApp.Views;

public partial class SubscribersPage : ContentPage
{
    private readonly SubscribersViewModel _vm;

    public SubscribersPage(SubscribersViewModel vm)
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
