using System.IO;
using System.Text.Json;

namespace AutoClicker.Desktop.Services.Settings;

/// <summary>
/// Loads and persists the current Auto Clicker profile under the current user's local app data.
/// </summary>
/// <remarks>
/// Reads and writes are serialized through one asynchronous gate. Saves use a same-directory temporary
/// file and replace the active JSON file only after serialization and flushing have succeeded.
/// </remarks>
public sealed class AppSettingsService : IDisposable
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };
    private readonly SemaphoreSlim ioGate = new(1, 1);
    private readonly string settingsPath;

    public AppSettingsService()
        : this(Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "AutoClicker",
            "settings.json"))
    {
    }

    internal AppSettingsService(string settingsPath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(settingsPath);
        this.settingsPath = settingsPath;
    }

    /// <summary>The most recently loaded or successfully saved profile.</summary>
    public AutoClickerSettings Current { get; private set; } = new();

    internal string SettingsFilePath => settingsPath;

    /// <summary>Raised after a successful save.</summary>
    public event EventHandler? Changed;

    /// <summary>
    /// Loads the saved profile, or creates an in-memory default profile when no file exists.
    /// </summary>
    public async Task LoadAsync(CancellationToken cancellationToken = default)
    {
        await ioGate.WaitAsync(cancellationToken);
        try
        {
            if (!File.Exists(settingsPath))
            {
                Current = new AutoClickerSettings();
                return;
            }

            AutoClickerSettings loadedSettings;
            await using (FileStream stream = File.OpenRead(settingsPath))
            {
                loadedSettings = await JsonSerializer.DeserializeAsync<AutoClickerSettings>(
                    stream,
                    JsonOptions,
                    cancellationToken).ConfigureAwait(false)
                    ?? throw new InvalidDataException("The saved AutoClicker settings file is empty.");
            }

            Current = loadedSettings;
        }
        finally
        {
            ioGate.Release();
        }
    }

    /// <summary>
    /// Writes a complete profile through a temporary file, then replaces the persisted settings.
    /// </summary>
    public async Task SaveAsync(AutoClickerSettings settings, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(settings);
        await ioGate.WaitAsync(cancellationToken);
        try
        {
            await PersistSettingsAsync(settings, cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            ioGate.Release();
        }

        Changed?.Invoke(this, EventArgs.Empty);
    }

    private async Task PersistSettingsAsync(AutoClickerSettings settings, CancellationToken cancellationToken)
    {
        string directory = Path.GetDirectoryName(settingsPath)
            ?? throw new InvalidOperationException("The settings directory could not be determined.");
        Directory.CreateDirectory(directory);
        string temporaryPath = $"{settingsPath}.{Guid.NewGuid():N}.tmp";
        try
        {
            await using (FileStream stream = new(
                temporaryPath,
                FileMode.CreateNew,
                FileAccess.Write,
                FileShare.None,
                4096,
                FileOptions.Asynchronous | FileOptions.WriteThrough))
            {
                await JsonSerializer.SerializeAsync(stream, settings, JsonOptions, cancellationToken)
                    .ConfigureAwait(false);
                await stream.FlushAsync(cancellationToken).ConfigureAwait(false);
            }

            File.Move(temporaryPath, settingsPath, overwrite: true);
            Current = settings;
        }
        finally
        {
            if (File.Exists(temporaryPath))
            {
                File.Delete(temporaryPath);
            }
        }
    }

    public void Dispose()
    {
        ioGate.Dispose();
    }
}
