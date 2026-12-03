using PhoneCallsMauiApp.ViewModels;

namespace PhoneCallsMauiApp.Views;

public partial class CallsPage : ContentPage
{
    private readonly CallsViewModel _vm;

    public CallsPage(CallsViewModel vm)
    {
        InitializeComponent();
        BindingContext = _vm = vm;
    }

    /// <summary>Оновлює списки фільтра й розмови; застосовує фільтр, переданий у маршруті.</summary>
    protected override void OnAppearing()
    {
        base.OnAppearing();
        _vm.LoadCommand.Execute(null);
    }
}
