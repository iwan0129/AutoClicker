using AutoClicker.Desktop.Data;
using AutoClicker.Desktop.Services.Settings;
using AutoClicker.Desktop.Tools;
using AutoClicker.Desktop.Utilities;

namespace AutoClicker.Desktop.Services;

/// <summary>
/// A public, read-only projection of a recorded input for the UI layer.
/// </summary>
public sealed record InputEntry(string Name, bool IsMouse, int DelayMs);

/// <summary>
/// Owns the key logger, the recorded input list, and the async input sender.
/// Raises <see cref="StateChanged"/> from any thread whenever observable state changes.
/// </summary>
public sealed class AutoClickerService : IAsyncDisposable
{
    private readonly SemaphoreSlim sync = new(1, 1);
    private readonly KeyLogger keyLogger;
    private readonly InputList inputs;
    private readonly CancellationTokenSource inputCts;
    private readonly Task senderTask;
    private readonly AppSettingsService settingsService;

    private volatile bool recording;
    private volatile bool sending;
    private volatile bool capturingStartKey;
    private volatile int inputDelay = 300;
    private volatile int repeatCount;
    private volatile int jitterPercent;
    private int startKey = SpecialKeys.VK_F2;

    public event EventHandler? StateChanged;

    public AutoClickerService(AppSettingsService settingsService)
    {
        this.settingsService = settingsService;
        keyLogger = new KeyLogger();
        inputs = new InputList();
        inputCts = new CancellationTokenSource();

        LoadSettings();

        keyLogger.OnKeyPressEvent += OnKeyPress;
        keyLogger.Start();
        senderTask = InputSenderAsync(inputCts.Token);
    }

    public bool Recording => recording;

    public bool Sending => sending;

    public int InputDelay => inputDelay;

    public int RepeatCount => repeatCount;

    public int JitterPercent => jitterPercent;

    public int StartKey => startKey;

    public bool CapturingStartKey => capturingStartKey;

    public string StartKeyDisplay =>
        SpecialKeys.TryGetFormattedKey(startKey, out string formattedKey)
            ? formattedKey
            : ((char)startKey).ToString();

    public InputEntry[] GetInputs()
    {
        sync.Wait();
        try
        {
            return inputs
                .Select(input => new InputEntry(input.Name, input.Type == DataType.Mouse, input.DelayMs))
                .ToArray();
        }
        finally
        {
            sync.Release();
        }
    }

    public void ToggleRecording()
    {
        sync.Wait();
        try
        {
            recording = !recording;
        }
        finally
        {
            sync.Release();
        }

        RaiseStateChanged();
    }

    public void ClearKeys()
    {
        sync.Wait();
        try
        {
            inputs.Clear();
        }
        finally
        {
            sync.Release();
        }

        RaiseStateChanged();
        SaveSettings();
    }

    public void RemoveKey(int index)
    {
        sync.Wait();
        try
        {
            if (index >= 0 && index < inputs.Count)
            {
                inputs.RemoveAt(index);
            }
        }
        finally
        {
            sync.Release();
        }

        RaiseStateChanged();
        SaveSettings();
    }

    public void MoveKey(int index, int delta)
    {
        sync.Wait();
        try
        {
            int target = index + delta;

            if (index >= 0 && index < inputs.Count && target >= 0 && target < inputs.Count)
            {
                inputs.Swap(index, target);
            }
        }
        finally
        {
            sync.Release();
        }

        RaiseStateChanged();
        SaveSettings();
    }

    public void AddText(string text)
    {
        InputData[] parsed = InputUtilities.ParseToInputData(text);

        sync.Wait();
        try
        {
            foreach (InputData input in parsed)
            {
                inputs.Add(input);
            }
        }
        finally
        {
            sync.Release();
        }

        RaiseStateChanged();
        SaveSettings();
    }

    public void ToggleSending()
    {
        sending = !sending;

        RaiseStateChanged();
    }

    public void SetInputDelay(int value, int unitIndex)
    {
        inputDelay = unitIndex switch
        {
            1 => value * 1000,
            2 => value * 60000,
            3 => value * 3600000,
            _ => value
        };

        RaiseStateChanged();
        SaveSettings();
    }

    public void SetRepeatCount(int value)
    {
        repeatCount = Math.Max(0, value);

        RaiseStateChanged();
        SaveSettings();
    }

    public void SetJitterPercent(int value)
    {
        jitterPercent = Math.Clamp(value, 0, 100);

        RaiseStateChanged();
        SaveSettings();
    }

    public void SetKeyDelay(int index, int delayMs)
    {
        sync.Wait();
        try
        {
            if (index >= 0 && index < inputs.Count)
            {
                inputs[index].DelayMs = Math.Max(0, delayMs);
            }
        }
        finally
        {
            sync.Release();
        }

        RaiseStateChanged();
        SaveSettings();
    }

    public void SetStartKey(int vKey)
    {
        startKey = vKey;

        RaiseStateChanged();
        SaveSettings();
    }

    public void SetCapturingStartKey(bool capturing)
    {
        capturingStartKey = capturing;
    }

    private void OnKeyPress(object sender, int vKey, KeyState keyState)
    {
        if (SpecialKeys.IsMouseButton(vKey))
        {
            // Record mouse clicks on release so the click used to stop
            // recording is not briefly added and then removed (flicker).
            // The short delay lets the stop-recording button click (which
            // fires on this same release) win the race deterministically.
            if (keyState == KeyState.Released && recording)
            {
                _ = Task.Delay(50).ContinueWith(_ =>
                {
                    if (recording)
                    {
                        AddRecordedInput(vKey);
                    }
                });
            }

            return;
        }

        if (keyState != KeyState.Pressed)
        {
            return;
        }

        if ((recording || capturingStartKey) && !vKey.EqualsOneOf(160, 162, 164))
        {
            if (!capturingStartKey)
            {
                AddRecordedInput(vKey);
            }
            else
            {
                SetStartKey(vKey);
            }
        }
        else if (vKey == startKey)
        {
            ToggleSending();
        }
    }

    private void AddRecordedInput(int vKey)
    {
        sync.Wait();
        try
        {
            inputs.Add(new InputData(vKey));
        }
        finally
        {
            sync.Release();
        }

        RaiseStateChanged();
        SaveSettings();
    }

    private async Task InputSenderAsync(CancellationToken token)
    {
        while (!token.IsCancellationRequested)
        {
            if (sending)
            {
                InputData[] snapshot;

                await sync.WaitAsync(token);
                try
                {
                    snapshot = [.. inputs];
                }
                finally
                {
                    sync.Release();
                }

                int loops = repeatCount > 0 ? repeatCount : int.MaxValue;

                for (int loop = 0; loop < loops && sending; loop++)
                {
                    int length = snapshot.Length - 1;

                    for (int offset = 0; offset < snapshot.Length && sending; offset++)
                    {
                        InputData input = snapshot[offset];

                        if (input.IsSpecialKey() && offset < length && !snapshot[offset + 1].IsSpecialKey())
                        {
                            input.SendCombined(snapshot[++offset]);
                        }
                        else
                        {
                            input.Send();
                        }

                        await DelayAsync(EffectiveDelay(input), token);
                    }
                }

                if (repeatCount > 0 && sending)
                {
                    sending = false;
                    RaiseStateChanged();
                }
            }

            await Task.Delay(1, token);
        }
    }

    private int EffectiveDelay(InputData input)
    {
        int baseDelay = input.DelayMs > 0 ? input.DelayMs : inputDelay;

        if (jitterPercent <= 0 || baseDelay <= 0)
        {
            return baseDelay;
        }

        int jitterRange = baseDelay * jitterPercent / 100;
        return Math.Max(0, baseDelay + Random.Shared.Next(-jitterRange, jitterRange + 1));
    }

    private async Task DelayAsync(int delayMs, CancellationToken token)
    {
        int remaining = delayMs;

        while (remaining > 0 && sending && !token.IsCancellationRequested)
        {
            int chunk = Math.Min(remaining, 50);
            await Task.Delay(chunk, token);
            remaining -= chunk;
        }
    }

    private void RaiseStateChanged()
    {
        StateChanged?.Invoke(this, EventArgs.Empty);
    }

    private void LoadSettings()
    {
        AutoClickerSettings settings = settingsService.Current;

        inputDelay = settings.InputDelay;
        repeatCount = settings.RepeatCount;
        jitterPercent = settings.JitterPercent;
        startKey = settings.StartKey;

        sync.Wait();
        try
        {
            inputs.Clear();
            foreach (InputEntrySettings entry in settings.Inputs)
            {
                if (entry.UnicodeChar is { } unicodeChar)
                {
                    inputs.Add(new InputData(unicodeChar));
                }
                else
                {
                    inputs.Add(new InputData(entry.VKey));
                }

                inputs[^1].DelayMs = entry.DelayMs;
            }
        }
        finally
        {
            sync.Release();
        }
    }

    private void SaveSettings()
    {
        AutoClickerSettings settings = new()
        {
            InputDelay = inputDelay,
            RepeatCount = repeatCount,
            JitterPercent = jitterPercent,
            StartKey = startKey,
            Inputs = []
        };

        sync.Wait();
        try
        {
            foreach (InputData input in inputs)
            {
                settings.Inputs.Add(new InputEntrySettings
                {
                    VKey = input.VKey,
                    UnicodeChar = input.UnicodeChar,
                    IsMouse = input.Type == DataType.Mouse,
                    DelayMs = input.DelayMs
                });
            }
        }
        finally
        {
            sync.Release();
        }

        _ = settingsService.SaveAsync(settings);
    }

    public async ValueTask DisposeAsync()
    {
        inputCts.Cancel();

        await keyLogger.StopAsync();
        keyLogger.Dispose();

        try
        {
            await senderTask;
        }
        catch (OperationCanceledException)
        {
        }

        inputCts.Dispose();
        sync.Dispose();
    }
}
