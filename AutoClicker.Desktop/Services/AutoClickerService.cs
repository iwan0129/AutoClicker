using AutoClicker.Desktop.Data;
using AutoClicker.Desktop.Tools;
using AutoClicker.Desktop.Utilities;

namespace AutoClicker.Desktop.Services;

/// <summary>
/// A public, read-only projection of a recorded input for the UI layer.
/// </summary>
public sealed record InputEntry(string Name, bool IsMouse);

/// <summary>
/// Owns the key logger, the recorded input list, and the async input sender.
/// Raises <see cref="StateChanged"/> from any thread whenever observable state changes.
/// </summary>
public sealed class AutoClickerService : IAsyncDisposable
{
    private readonly object sync = new();
    private readonly KeyLogger keyLogger;
    private readonly InputList inputs;
    private readonly CancellationTokenSource inputCts;
    private readonly Task senderTask;

    private volatile bool recording;
    private volatile bool sending;
    private volatile bool capturingStartKey;
    private volatile int inputDelay = 300;
    private int startKey = SpecialKeys.VK_F2;

    public event EventHandler? StateChanged;

    public AutoClickerService()
    {
        keyLogger = new KeyLogger();
        inputs = new InputList();
        inputCts = new CancellationTokenSource();

        keyLogger.OnKeyPressEvent += OnKeyPress;
        keyLogger.Start();
        senderTask = InputSenderAsync(inputCts.Token);
    }

    public bool Recording => recording;

    public bool Sending => sending;

    public int InputDelay => inputDelay;

    public int StartKey => startKey;

    public bool CapturingStartKey => capturingStartKey;

    public string StartKeyDisplay =>
        SpecialKeys.TryGetFormattedKey(startKey, out string formattedKey)
            ? formattedKey
            : ((char)startKey).ToString();

    public InputEntry[] GetInputs()
    {
        lock (sync)
        {
            return inputs
                .Select(input => new InputEntry(input.Name, input.Type == DataType.Mouse))
                .ToArray();
        }
    }

    public void ToggleRecording()
    {
        lock (sync)
        {
            recording = !recording;

            if (!recording && inputs.Count > 0 && inputs[^1].VKey == SpecialKeys.VK_LMB)
            {
                inputs.RemoveAt(inputs.Count - 1);
            }
        }

        RaiseStateChanged();
    }

    public void ClearKeys()
    {
        lock (sync)
        {
            inputs.Clear();
        }

        RaiseStateChanged();
    }

    public void RemoveKey(int index)
    {
        lock (sync)
        {
            if (index >= 0 && index < inputs.Count)
            {
                inputs.RemoveAt(index);
            }
        }

        RaiseStateChanged();
    }

    public void MoveKey(int index, int delta)
    {
        lock (sync)
        {
            int target = index + delta;

            if (index >= 0 && index < inputs.Count && target >= 0 && target < inputs.Count)
            {
                inputs.Swap(index, target);
            }
        }

        RaiseStateChanged();
    }

    public void AddText(string text)
    {
        InputData[] parsed = InputUtilities.ParseToInputData(text);

        lock (sync)
        {
            foreach (InputData input in parsed)
            {
                inputs.Add(input);
            }
        }

        RaiseStateChanged();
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
    }

    public void SetStartKey(int vKey)
    {
        startKey = vKey;

        RaiseStateChanged();
    }

    public void SetCapturingStartKey(bool capturing)
    {
        capturingStartKey = capturing;
    }

    private void OnKeyPress(object sender, int vKey, KeyState keyState)
    {
        if (keyState != KeyState.Pressed)
        {
            return;
        }

        if ((recording || capturingStartKey) && !vKey.EqualsOneOf(160, 162, 164))
        {
            if (!capturingStartKey)
            {
                lock (sync)
                {
                    inputs.Add(new InputData(vKey));
                }

                RaiseStateChanged();
            }
            else if (!SpecialKeys.IsMouseButton(vKey))
            {
                SetStartKey(vKey);
            }
        }
        else if (vKey == startKey)
        {
            ToggleSending();
        }
    }

    private async Task InputSenderAsync(CancellationToken token)
    {
        while (!token.IsCancellationRequested)
        {
            if (sending)
            {
                InputData[] snapshot;

                lock (sync)
                {
                    snapshot = [.. inputs];
                }

                int length = snapshot.Length - 1;

                for (int offset = 0; offset < snapshot.Length; offset++)
                {
                    InputData input = snapshot[offset];

                    if (!sending)
                    {
                        break;
                    }

                    if (input.IsSpecialKey() && offset < length && !snapshot[offset + 1].IsSpecialKey())
                    {
                        input.SendCombined(snapshot[++offset]);
                    }
                    else
                    {
                        input.Send();
                    }

                    for (int i = 0; i < inputDelay; i++)
                    {
                        if (!sending)
                        {
                            break;
                        }

                        await Task.Delay(1, token);
                    }
                }
            }

            await Task.Delay(1, token);
        }
    }

    private void RaiseStateChanged()
    {
        StateChanged?.Invoke(this, EventArgs.Empty);
    }

    public async ValueTask DisposeAsync()
    {
        inputCts.Cancel();

        await keyLogger.StopAsync();

        try
        {
            await senderTask;
        }
        catch (OperationCanceledException)
        {
        }

        inputCts.Dispose();
    }
}
