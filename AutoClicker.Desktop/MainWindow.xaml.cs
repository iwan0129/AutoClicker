using System.ComponentModel;
using System.IO;
using System.Windows;
using AutoClicker.Desktop.Components;
using Microsoft.AspNetCore.Components.WebView.WindowsForms;

namespace AutoClicker.Desktop;

/// <summary>
/// Hosts the Blazor WebView2 interface and provides native window-control behavior.
/// </summary>
public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();

        IServiceProvider services = ((App)System.Windows.Application.Current).Services;

        BlazorWebView blazorWebView = new()
        {
            HostPage = "wwwroot\\index.html",
            Services = services
        };

        blazorWebView.BlazorWebViewInitializing += (_, args) =>
        {
            args.UserDataFolder = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "AutoClicker",
                "WebView2");
        };

        blazorWebView.RootComponents.Add(new RootComponent("#app", typeof(Home), null));
        webViewHost.Child = blazorWebView;
    }

    /// <summary>Brings the window to the foreground when a second instance is launched.</summary>
    internal void ShowFromAnotherInstance()
    {
        if (WindowState == WindowState.Minimized)
        {
            WindowState = WindowState.Normal;
        }

        Show();
        Activate();
    }

    private void OnWindowStateChanged(object? sender, EventArgs e)
    {
        UpdateWindowControlGlyphs();
    }

    private void UpdateWindowControlGlyphs()
    {
        bool isMaximized = WindowState == WindowState.Maximized;

        MaximizeGlyph.Visibility = isMaximized ? Visibility.Collapsed : Visibility.Visible;
        RestoreGlyph.Visibility = isMaximized ? Visibility.Visible : Visibility.Collapsed;
    }

    private void MinimizeWindow_Click(object sender, RoutedEventArgs e) =>
        WindowState = WindowState.Minimized;

    private void ToggleMaximizeWindow_Click(object sender, RoutedEventArgs e) =>
        WindowState = WindowState == WindowState.Maximized
            ? WindowState.Normal
            : WindowState.Maximized;

    private void CloseWindow_Click(object sender, RoutedEventArgs e) =>
        Close();
}
