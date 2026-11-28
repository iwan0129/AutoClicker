using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Windows;
using AutoClicker.Desktop.Services;
using AutoClicker.Desktop.Services.Settings;
using Microsoft.AspNetCore.Components.WebView.WindowsForms;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Win32.SafeHandles;

namespace AutoClicker.Desktop;

/// <summary>Creates app-wide services and owns the WPF application lifetime, allowing a single running instance.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage(
    "Design",
    "CA1001:Types that own disposable fields should be disposable",
    Justification = "WPF Application lifetime is managed by the framework; owned handles are disposed in OnExit.")]
public partial class App : System.Windows.Application
{
    private Mutex? singleInstanceMutex;
    private EventWaitHandle? activateExistingInstanceEvent;
    private RegisteredWaitHandle? activateExistingInstanceWait;
    private volatile bool shutdownStarted;
    private const string TaskbarAppUserModelId = "iwan0129.AutoClicker";
    private const uint TokenQuery = 0x0008;
    private const int TokenUser = 1;
    private const int ErrorInsufficientBuffer = 122;
    private ServiceProvider? serviceProvider;

    [DllImport("shell32.dll", CharSet = CharSet.Unicode, PreserveSig = true)]
    private static extern int SetCurrentProcessExplicitAppUserModelID(string appId);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool AllowSetForegroundWindow(uint processId);

    [DllImport("advapi32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool OpenProcessToken(
        IntPtr processHandle,
        uint desiredAccess,
        out SafeAccessTokenHandle tokenHandle);

    [DllImport("advapi32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetTokenInformation(
        SafeAccessTokenHandle tokenHandle,
        int tokenInformationClass,
        IntPtr tokenInformation,
        uint tokenInformationLength,
        out uint returnLength);

    [DllImport("advapi32.dll")]
    private static extern uint GetLengthSid(IntPtr sid);

    public IServiceProvider Services => serviceProvider
        ?? throw new InvalidOperationException("The application services have not been initialized.");

    /// <summary>Registers services and shows the main window, or activates an already-running instance.</summary>
    protected override void OnStartup(StartupEventArgs e)
    {
        string instanceName = GetSingleInstanceMutexName();
        activateExistingInstanceEvent = new EventWaitHandle(
            initialState: false,
            EventResetMode.AutoReset,
            $"{instanceName}.Activate");
        singleInstanceMutex = new Mutex(initiallyOwned: false, instanceName);
        bool ownsMutex;
        try
        {
            ownsMutex = singleInstanceMutex.WaitOne(0);
        }
        catch (AbandonedMutexException)
        {
            ownsMutex = true;
        }

        if (!ownsMutex)
        {
            singleInstanceMutex.Dispose();
            singleInstanceMutex = null;
            AllowExistingInstanceForegroundActivation();
            activateExistingInstanceEvent.Set();
            Shutdown();
            return;
        }

        if (IsUnderProgramFiles(AppContext.BaseDirectory))
        {
            Marshal.ThrowExceptionForHR(SetCurrentProcessExplicitAppUserModelID(TaskbarAppUserModelId));
        }

        ServiceCollection services = new();
        services.AddWindowsFormsBlazorWebView();
        services.AddSingleton<AppSettingsService>();
        services.AddSingleton<AutoClickerService>();
        serviceProvider = services.BuildServiceProvider();

        // Load the saved profile before any service reads it. A blocking wait is safe
        // here because the dispatcher is fully alive during startup (unlike OnExit).
        // An unreadable profile falls back to the in-memory defaults.
        AppSettingsService settingsService = serviceProvider.GetRequiredService<AppSettingsService>();
        try
        {
            settingsService.LoadAsync().GetAwaiter().GetResult();
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            Trace.TraceWarning($"Could not load saved settings: {ex.Message}. Using defaults.");
        }

        base.OnStartup(e);

        MainWindow = new MainWindow();
        MainWindow.Show();
        activateExistingInstanceWait = ThreadPool.RegisterWaitForSingleObject(
            activateExistingInstanceEvent,
            static (state, _) => ((App)state!).QueueWindowActivation(),
            this,
            Timeout.Infinite,
            executeOnlyOnce: false);
    }

    private void QueueWindowActivation()
    {
        if (shutdownStarted || Dispatcher.HasShutdownStarted || Dispatcher.HasShutdownFinished)
        {
            return;
        }

        _ = Dispatcher.BeginInvoke(() =>
        {
            if (!shutdownStarted
                && !Dispatcher.HasShutdownStarted
                && !Dispatcher.HasShutdownFinished
                && MainWindow is AutoClicker.Desktop.MainWindow mainWindow)
            {
                mainWindow.ShowFromAnotherInstance();
            }
        });
    }

    private static bool IsUnderProgramFiles(string path)
    {
        string fullPath = Path.GetFullPath(path);
        return IsUnderDirectory(fullPath, Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles))
            || IsUnderDirectory(fullPath, Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86));
    }

    private static void AllowExistingInstanceForegroundActivation()
    {
        using Process currentProcess = Process.GetCurrentProcess();
        using WindowsIdentity currentIdentity = WindowsIdentity.GetCurrent();
        string? currentUserSid = currentIdentity.User?.Value;
        Process[] candidateProcesses = Process.GetProcessesByName(currentProcess.ProcessName)
            .Where(process => process.Id != currentProcess.Id)
            .ToArray();

        try
        {
            Process[] matchingProcesses = candidateProcesses
                .Where(process => currentUserSid is not null
                    && string.Equals(TryGetProcessUserSid(process), currentUserSid, StringComparison.Ordinal))
                .ToArray();
            Process? existingInstance = matchingProcesses.Length == 1 ? matchingProcesses[0] : null;

            if (existingInstance is null)
            {
                Trace.TraceWarning("Could not identify the existing AutoClicker process for foreground activation.");
                return;
            }

            if (!AllowSetForegroundWindow((uint)existingInstance.Id))
            {
                Trace.TraceWarning(
                    $"Could not grant foreground activation to process {existingInstance.Id}. Win32 error: {Marshal.GetLastWin32Error()}.");
            }
        }
        finally
        {
            foreach (Process process in candidateProcesses)
            {
                process.Dispose();
            }
        }
    }

    private static string? TryGetProcessUserSid(Process process)
    {
        try
        {
            if (!OpenProcessToken(process.Handle, TokenQuery, out SafeAccessTokenHandle tokenHandle))
            {
                return null;
            }

            using (tokenHandle)
            {
                bool hasTokenInformation = GetTokenInformation(
                    tokenHandle,
                    TokenUser,
                    IntPtr.Zero,
                    0,
                    out uint bufferLength);
                int error = Marshal.GetLastWin32Error();
                if ((!hasTokenInformation && error != ErrorInsufficientBuffer) || bufferLength == 0)
                {
                    return null;
                }

                IntPtr tokenInformation = Marshal.AllocHGlobal(checked((int)bufferLength));
                try
                {
                    if (!GetTokenInformation(
                        tokenHandle,
                        TokenUser,
                        tokenInformation,
                        bufferLength,
                        out _))
                    {
                        return null;
                    }

                    IntPtr sid = Marshal.ReadIntPtr(tokenInformation);
                    uint sidLength = GetLengthSid(sid);
                    if (sidLength == 0)
                    {
                        return null;
                    }

                    byte[] sidBytes = new byte[checked((int)sidLength)];
                    Marshal.Copy(sid, sidBytes, 0, sidBytes.Length);
                    return new SecurityIdentifier(sidBytes, 0).Value;
                }
                finally
                {
                    Marshal.FreeHGlobal(tokenInformation);
                }
            }
        }
        catch (InvalidOperationException)
        {
            return null;
        }
        catch (System.ComponentModel.Win32Exception)
        {
            return null;
        }
    }

    private static string GetSingleInstanceMutexName()
    {
        using WindowsIdentity identity = WindowsIdentity.GetCurrent();
        string userSid = identity.User?.Value
            ?? throw new InvalidOperationException("The current Windows user does not have a SID.");
        return $@"Global\AutoClicker.Desktop.{userSid}";
    }

    private static bool IsUnderDirectory(string path, string directory)
    {
        if (string.IsNullOrWhiteSpace(directory))
        {
            return false;
        }

        string normalizedDirectory = Path.GetFullPath(directory)
            .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
            + Path.DirectorySeparatorChar;
        return path.StartsWith(normalizedDirectory, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Disposes singleton services and releases the single-instance mutex after the window has closed.</summary>
    protected override void OnExit(ExitEventArgs e)
    {
        shutdownStarted = true;
        activateExistingInstanceWait?.Unregister(null);
        activateExistingInstanceWait = null;
        activateExistingInstanceEvent?.Dispose();
        activateExistingInstanceEvent = null;
        serviceProvider?.DisposeAsync().AsTask().GetAwaiter().GetResult();
        if (singleInstanceMutex is not null)
        {
            singleInstanceMutex.ReleaseMutex();
            singleInstanceMutex.Dispose();
            singleInstanceMutex = null;
        }

        base.OnExit(e);
    }
}
