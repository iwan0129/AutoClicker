using System.Windows;
using AutoClicker.Desktop.Services;
using Microsoft.AspNetCore.Components.WebView.WindowsForms;
using Microsoft.Extensions.DependencyInjection;

namespace AutoClicker.Desktop;

public partial class App : System.Windows.Application
{
    private ServiceProvider? serviceProvider;

    public IServiceProvider Services => serviceProvider
        ?? throw new InvalidOperationException("The application services have not been initialized.");

    protected override void OnStartup(StartupEventArgs e)
    {
        ServiceCollection services = new();
        services.AddWindowsFormsBlazorWebView();
        services.AddSingleton<AutoClickerService>();
        serviceProvider = services.BuildServiceProvider();

        base.OnStartup(e);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        serviceProvider?.DisposeAsync().AsTask().GetAwaiter().GetResult();
        serviceProvider = null;

        base.OnExit(e);
    }
}
