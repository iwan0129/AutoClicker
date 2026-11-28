namespace AutoClicker.Desktop.Services.Settings;

/// <summary>
/// Serializable user preferences for the Auto Clicker.
/// Defaults in this type define the profile used when no settings file exists.
/// </summary>
public sealed class AutoClickerSettings
{
    public int InputDelay { get; set; } = 300;
    public int RepeatCount { get; set; }
    public int JitterPercent { get; set; }
    public int StartKey { get; set; } = 0x71; // F2
    public List<InputEntrySettings> Inputs { get; set; } = [];
}

/// <summary>
/// A single recorded input entry for persistence.
/// </summary>
public sealed class InputEntrySettings
{
    public int VKey { get; set; }
    public char? UnicodeChar { get; set; }
    public bool IsMouse { get; set; }
    public int DelayMs { get; set; }
}
