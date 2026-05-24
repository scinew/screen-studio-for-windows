using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.UI.Xaml;
using Lumencast.App.Services;

namespace Lumencast.App;

public partial class App : Application
{
    public static IHost? Host { get; private set; }
    public static IServiceProvider Services => Host!.Services;

    private Window? _mainWindow;

    public App()
    {
        InitializeComponent();
    }

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        Host = Microsoft.Extensions.Hosting.Host
            .CreateDefaultBuilder()
            .ConfigureServices(ConfigureServices)
            .Build();

        _mainWindow = new MainWindow();
        _mainWindow.Activate();
    }

    private static void ConfigureServices(IServiceCollection s)
    {
        s.AddSingleton<HotkeyService>();
        s.AddSingleton<RecorderCoordinator>();
        s.AddTransient<ViewModels.StartViewModel>();
        s.AddTransient<ViewModels.RecordingViewModel>();
        s.AddTransient<ViewModels.EditorViewModel>();
    }
}
