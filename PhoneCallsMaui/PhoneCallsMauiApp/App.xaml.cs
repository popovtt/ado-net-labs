namespace PhoneCallsMauiApp;

public partial class App : Application
{
    public App()
    {
        InitializeComponent();
        Routes.Register();
    }

    protected override Window CreateWindow(IActivationState? activationState) =>
        new(new AppShell())
        {
            Title = "Телефонні розмови",
            Width = 1200,
            Height = 800,
            MinimumWidth = 800,
            MinimumHeight = 500,
        };
}
