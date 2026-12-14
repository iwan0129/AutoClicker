using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Windows;
using System.Windows.Interop;
using AutoClicker.Desktop.Components;
using AutoClicker.Desktop.Services;
using Microsoft.AspNetCore.Components.WebView.WindowsForms;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Forms = System.Windows.Forms;

namespace AutoClicker.Desktop;

/// <summary>
/// Hosts the Blazor WebView2 interface and provides native window-control behavior.
/// </summary>
[SuppressMessage("Design", "CA1001:Types that own disposable fields should be disposable", Justification = "Tray resources are disposed in OnClosed.")]
public partial class MainWindow : Window
{
    private readonly AutoClickerService autoClicker;
    private readonly Forms.NotifyIcon trayIcon;
    private readonly Forms.ContextMenuStrip trayMenu;
    private readonly Forms.ToolStripMenuItem trayWindowItem;
    private readonly Forms.ToolStripMenuItem trayExitItem;
    private readonly System.Drawing.Icon trayApplicationIcon;
    private readonly System.Drawing.Icon traySendingIcon;
    private readonly IntPtr traySendingIconHandle;

    private bool exitRequested;
    private bool windowClosed;
    private bool isResizingWindow;
    private WindowState lastNonMinimizedWindowState = WindowState.Normal;
    private HwndSource? windowSource;

    private const int WmSizing = 0x0214;
    private const int WmExitSizeMove = 0x0232;

    public MainWindow()
    {
        InitializeComponent();

        IServiceProvider services = ((App)System.Windows.Application.Current).Services;

        AutoClickerBlazorWebView blazorWebView = new()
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

        autoClicker = services.GetRequiredService<AutoClickerService>();
        autoClicker.StateChanged += OnAutoClickerStateChanged;

        string exePath = Environment.ProcessPath
            ?? throw new InvalidOperationException("Could not determine the application executable path.");
        trayApplicationIcon = System.Drawing.Icon.ExtractAssociatedIcon(exePath)
            ?? throw new InvalidOperationException("Could not extract the application icon.");
        traySendingIcon = CreateStatusIcon(trayApplicationIcon, Color.FromArgb(230, 44, 58), out traySendingIconHandle);

        trayWindowItem = new Forms.ToolStripMenuItem("Show window");
        trayWindowItem.Click += OnTrayWindowClick;

        trayExitItem = new Forms.ToolStripMenuItem("Exit");
        trayExitItem.Click += OnTrayExitClick;

        trayMenu = new Forms.ContextMenuStrip();
        trayMenu.Items.Add(trayWindowItem);
        trayMenu.Items.Add(new Forms.ToolStripSeparator());
        trayMenu.Items.Add(trayExitItem);

        trayIcon = new Forms.NotifyIcon
        {
            Icon = trayApplicationIcon,
            Text = "Auto Clicker",
            ContextMenuStrip = trayMenu,
            Visible = true,
        };
        trayIcon.DoubleClick += OnTrayIconDoubleClick;
    }

    /// <summary>
    /// Serves static web assets from the executable's own directory so the published
    /// single-file app finds wwwroot next to the exe instead of the single-file
    /// extraction directory.
    /// </summary>
    private sealed class AutoClickerBlazorWebView : BlazorWebView
    {
        public override IFileProvider CreateFileProvider(string contentRootDir)
        {
            string? applicationDirectory = Path.GetDirectoryName(Environment.ProcessPath);
            string contentRoot = applicationDirectory is null
                ? contentRootDir
                : Path.Combine(applicationDirectory, "wwwroot");
            return base.CreateFileProvider(contentRoot);
        }
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);

        windowSource = HwndSource.FromHwnd(new WindowInteropHelper(this).Handle);
        windowSource?.AddHook(ProcessWindowMessage);
    }

    /// <summary>Brings the window to the foreground when a second instance is launched.</summary>
    internal void ShowFromAnotherInstance() => ShowWindow();

    protected override void OnClosing(CancelEventArgs e)
    {
        if (!exitRequested)
        {
            e.Cancel = true;
            Hide();
            UpdateTrayMenu();
            return;
        }

        base.OnClosing(e);
    }

    protected override void OnClosed(EventArgs e)
    {
        if (windowClosed)
        {
            base.OnClosed(e);
            return;
        }

        windowClosed = true;

        windowSource?.RemoveHook(ProcessWindowMessage);
        autoClicker.StateChanged -= OnAutoClickerStateChanged;

        trayIcon.Visible = false;
        trayIcon.DoubleClick -= OnTrayIconDoubleClick;
        trayIcon.Dispose();
        trayMenu.Dispose();
        trayApplicationIcon.Dispose();
        traySendingIcon.Dispose();
        DestroyIcon(traySendingIconHandle);

        base.OnClosed(e);
    }

    private void OnTrayWindowClick(object? sender, EventArgs e)
    {
        if (IsWindowPresented)
        {
            Hide();
        }
        else
        {
            ShowWindow();
        }

        UpdateTrayMenu();
    }

    private void OnTrayExitClick(object? sender, EventArgs e)
    {
        Dispatcher.BeginInvoke(() =>
        {
            exitRequested = true;
            Close();
        });
    }

    private void OnTrayIconDoubleClick(object? sender, EventArgs e) => ShowWindow();

    private void OnAutoClickerStateChanged(object? sender, EventArgs e)
    {
        Dispatcher.BeginInvoke(() => UpdateTrayMenu());
    }

    private void ShowWindow()
    {
        if (WindowState == WindowState.Minimized)
        {
            WindowState = lastNonMinimizedWindowState;
        }

        Show();
        Activate();
        UpdateTrayMenu();
    }

    private bool IsWindowPresented => IsVisible && WindowState != WindowState.Minimized;

    private void UpdateTrayMenu()
    {
        bool sending = autoClicker.Sending;

        trayWindowItem.Text = IsWindowPresented ? "Hide window" : "Show window";
        trayIcon.Icon = sending ? traySendingIcon : trayApplicationIcon;
        trayIcon.Text = sending ? "Auto Clicker (sending)" : "Auto Clicker";
    }

    private static System.Drawing.Icon CreateStatusIcon(
        System.Drawing.Icon baseIcon,
        Color badgeColor,
        out IntPtr iconHandle)
    {
        const int size = 32;
        using Bitmap bitmap = new(size, size, PixelFormat.Format32bppArgb);
        using Graphics graphics = Graphics.FromImage(bitmap);
        graphics.Clear(Color.Transparent);
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        graphics.DrawIcon(baseIcon, new Rectangle(0, 0, size, size));

        int badgeSize = size * 3 / 8;
        Rectangle badge = new(size - badgeSize - 1, size - badgeSize - 1, badgeSize, badgeSize);
        using SolidBrush badgeBrush = new(badgeColor);
        using Pen badgeOutline = new(Color.White, Math.Max(1, size / 16));
        graphics.FillEllipse(badgeBrush, badge);
        graphics.DrawEllipse(badgeOutline, badge);

        iconHandle = bitmap.GetHicon();
        try
        {
            return System.Drawing.Icon.FromHandle(iconHandle);
        }
        catch
        {
            DestroyIcon(iconHandle);
            throw;
        }
    }

    [System.Runtime.InteropServices.DllImport("user32.dll", SetLastError = true)]
    private static extern bool DestroyIcon(IntPtr icon);

    private void OnWindowStateChanged(object? sender, EventArgs e)
    {
        if (WindowState != WindowState.Minimized)
        {
            lastNonMinimizedWindowState = WindowState;
        }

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

    private IntPtr ProcessWindowMessage(IntPtr hwnd, int message, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (message == WmSizing && !isResizingWindow)
        {
            isResizingWindow = true;
            webViewHost.Visibility = Visibility.Hidden;
            resizePlaceholder.Visibility = Visibility.Visible;
            return IntPtr.Zero;
        }

        if (message == WmExitSizeMove && isResizingWindow)
        {
            isResizingWindow = false;
            resizePlaceholder.Visibility = Visibility.Collapsed;
            webViewHost.Visibility = Visibility.Visible;
            return IntPtr.Zero;
        }

        return IntPtr.Zero;
    }
}
