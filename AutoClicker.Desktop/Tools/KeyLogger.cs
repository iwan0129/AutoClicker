namespace AutoClicker.Desktop.Tools;

public delegate void OnKeyPress(object sender, int vKey, KeyState keyState);

public enum KeyState : short
{
    None = 0,
    Pressed = 1,
    Held = 0x80
}

internal sealed class KeyLogger
{
    private const int MaxVirtualKey = 255;

    private readonly Func<int, short> keyStateProvider;

    private CancellationTokenSource? cts;

    private Task? pumpTask;

    public event OnKeyPress? OnKeyPressEvent;

    public bool Running => cts is not null && !cts.IsCancellationRequested;

    public KeyLogger(Func<int, short>? keyStateProvider = null)
    {
        this.keyStateProvider = keyStateProvider ?? NativeMethods.GetAsyncKeyState;
    }

    public void Start()
    {
        if (cts is not null)
        {
            return;
        }

        cts = new CancellationTokenSource();
        pumpTask = PumpAsync(cts.Token);
    }

    public async Task StopAsync()
    {
        if (cts is null)
        {
            return;
        }

        cts.Cancel();

        if (pumpTask is not null)
        {
            try
            {
                await pumpTask;
            }
            catch (OperationCanceledException)
            {
            }
        }

        cts.Dispose();
        cts = null;
        pumpTask = null;
    }

    private async Task PumpAsync(CancellationToken token)
    {
        while (!token.IsCancellationRequested)
        {
            for (int key = 0; key <= MaxVirtualKey; key++)
            {
                if (TryDecodeState(keyStateProvider(key), out KeyState keyState))
                {
                    Dispatch(key, keyState);
                }
            }

            await Task.Delay(1, token);
        }
    }

    private void Dispatch(int key, KeyState keyState)
    {
        OnKeyPress? handler = OnKeyPressEvent;

        if (handler is null)
        {
            return;
        }

        _ = Task.Run(() =>
        {
            try
            {
                handler(this, key, keyState);
            }
            catch
            {
                // A subscriber exception must not take down the pump.
            }
        });
    }

    internal static bool TryDecodeState(short state, out KeyState keyState)
    {
        byte lowByte = (byte)(state & 0xFF);
        byte highByte = (byte)(state >> 8);

        if (lowByte == 1)
        {
            keyState = KeyState.Pressed;

            return true;
        }

        if (highByte == 0x80)
        {
            keyState = KeyState.Held;

            return true;
        }

        keyState = KeyState.None;

        return false;
    }
}
