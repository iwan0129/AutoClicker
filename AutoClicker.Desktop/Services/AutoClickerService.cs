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
    private readonly object pendingGate = new();
    private readonly List<Task> pendingTasks = [];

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
        if (value < 0)
        {
            value = 0;
        }

        long multiplier = unitIndex switch
        {
            1 => 1000L,
            2 => 60000L,
            3 => 3600000L,
            _ => 1L
        };

        // Use 64-bit arithmetic so large values (e.g. hours) cannot overflow int.
        long milliseconds = (long)value * multiplier;
        inputDelay = (int)Math.Clamp(milliseconds, 0, int.MaxValue);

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
                Task recordingTask = Task.Delay(50).ContinueWith(_ =>
                {
                    if (recording)
                    {
                        AddRecordedInput(vKey);
                    }
                });
                TrackPending(recordingTask);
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
                int loops = repeatCount > 0 ? repeatCount : int.MaxValue;

                for (int loop = 0; loop < loops && sending; loop++)
                {
                    // Take a fresh snapshot each pass so edits made while sending
                    // (add/remove/reorder) are applied to subsequent passes.
                    InputData[] snapshot;

                    await sync.WaitAsync(token).ConfigureAwait(false);
                    try
                    {
                        snapshot = [.. inputs];
                    }
                    finally
                    {
                        sync.Release();
                    }

                    // An empty sequence has nothing to send; yield and re-check so an
                    // empty or zero-delay replay never spins the caller's thread.
                    if (snapshot.Length == 0)
                    {
                        await Task.Delay(1, token).ConfigureAwait(false);
                        continue;
                    }

                    int offset = 0;
                    while (offset < snapshot.Length && sending)
                    {
                        int groupEnd;

                        if (TrySendCombined(snapshot, offset, out int consumed))
                        {
                            groupEnd = offset + consumed - 1;
                            offset += consumed;
                        }
                        else
                        {
                            snapshot[offset].Send();
                            groupEnd = offset;
                            offset++;
                        }

                        // Use the target (last) input's delay override for a combined group.
                        await DelayAsync(EffectiveDelay(snapshot[groupEnd]), token).ConfigureAwait(false);
                    }
                }

                if (repeatCount > 0 && sending)
                {
                    sending = false;
                    RaiseStateChanged();
                }
            }

            await Task.Delay(1, token).ConfigureAwait(false);
        }
    }

    /// <summary>
    /// Sends a run of consecutive modifier keys together with the following keyboard
    /// target as a single combined input. Returns false (and leaves <paramref name="consumed"/>
    /// at 1) when the input at <paramref name="offset"/> is not the start of a combination.
    /// </summary>
    private static bool TrySendCombined(InputData[] snapshot, int offset, out int consumed)
    {
        consumed = 1;

        // A combination starts only with an explicit modifier key (Shift/Ctrl/Alt/CapsLock).
        if (snapshot[offset].UnicodeChar is not null || !SpecialKeys.IsModifier(snapshot[offset].VKey))
        {
            return false;
        }

        // Collect consecutive modifiers (e.g. Ctrl+Shift before the target).
        int end = offset;
        while (end + 1 < snapshot.Length
            && snapshot[end + 1].UnicodeChar is null
            && SpecialKeys.IsModifier(snapshot[end + 1].VKey))
        {
            end++;
        }

        int target = end + 1;
        if (target >= snapshot.Length || snapshot[target].Type != DataType.Keyboard)
        {
            return false;
        }

        // Order: all modifiers down, target down, target up, all modifiers up (reverse).
        List<Input> combined = [];
        for (int i = offset; i <= end; i++)
        {
            combined.Add(snapshot[i].Inputs[0]);
        }

        combined.Add(snapshot[target].Inputs[0]);
        combined.Add(snapshot[target].Inputs[1]);

        for (int i = end; i >= offset; i--)
        {
            combined.Add(snapshot[i].Inputs[1]);
        }

        bool ok = NativeMethods.SendInput((uint)combined.Count, [.. combined], Input.Size) == combined.Count;
        consumed = target - offset + 1;
        return ok;
    }

    private int EffectiveDelay(InputData input)
    {
        int baseDelay = input.DelayMs > 0 ? input.DelayMs : inputDelay;
        if (baseDelay < 0)
        {
            baseDelay = 0;
        }

        if (jitterPercent <= 0 || baseDelay <= 0)
        {
            return baseDelay;
        }

        // 64-bit arithmetic so baseDelay * jitterPercent cannot overflow int.
        long jitterRange = (long)baseDelay * jitterPercent / 100;
        if (jitterRange <= 0)
        {
            return baseDelay;
        }

        int range = (int)Math.Min(jitterRange, int.MaxValue - 1);
        long randomized = baseDelay + Random.Shared.Next(-range, range + 1);
        return (int)Math.Clamp(randomized, 0, int.MaxValue);
    }

    private async Task DelayAsync(int delayMs, CancellationToken token)
    {
        int remaining = Math.Max(0, delayMs);

        while (remaining > 0 && sending && !token.IsCancellationRequested)
        {
            int chunk = Math.Min(remaining, 50);
            await Task.Delay(chunk, token).ConfigureAwait(false);
            remaining -= chunk;
        }

        // Always yield so a zero-delay pass never blocks the caller's thread.
        if (sending && !token.IsCancellationRequested)
        {
            await Task.Delay(0, token).ConfigureAwait(false);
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

        TrackPending(settingsService.SaveAsync(settings));
    }

    private void TrackPending(Task task)
    {
        lock (pendingGate)
        {
            pendingTasks.Add(task);
        }
    }

    private async Task DrainPendingAsync()
    {
        List<Task> tasks;
        lock (pendingGate)
        {
            tasks = [.. pendingTasks];
            pendingTasks.Clear();
        }

        if (tasks.Count == 0)
        {
            return;
        }

        try
        {
            await Task.WhenAll(tasks).ConfigureAwait(false);
        }
        catch
        {
            // A failed save or recording callback must not prevent shutdown.
        }
    }

    public async ValueTask DisposeAsync()
    {
        inputCts.Cancel();

        await keyLogger.StopAsync().ConfigureAwait(false);
        keyLogger.Dispose();

        try
        {
            await senderTask.ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
        }

        // Drain in-flight recording callbacks and pending settings saves before the
        // settings service is disposed, so no save races the ioGate teardown.
        await DrainPendingAsync().ConfigureAwait(false);

        inputCts.Dispose();
        sync.Dispose();
    }
}
