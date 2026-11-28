namespace AutoClicker.Desktop.Tools;

public delegate void OnKeyPress(object sender, int vKey, KeyState keyState);

public enum KeyState : short
{
    None = 0,
    Pressed = 1,
    Released = 2
}

internal sealed class KeyLogger : IDisposable
{
    private const int MaxVirtualKey = 255;

    private readonly Func<int, short> keyStateProvider;
    private readonly bool[] wasDown = new bool[MaxVirtualKey + 1];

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
                bool down = (keyStateProvider(key) & 0x0001) != 0;

                if (down && !wasDown[key])
                {
                    wasDown[key] = true;
                    Dispatch(key, KeyState.Pressed);
                }
                else if (!down && wasDown[key])
                {
                    wasDown[key] = false;
                    Dispatch(key, KeyState.Released);
                }
            }

            await Task.Delay(1, token);
        }
    }

    public void Dispose()
    {
        cts?.Dispose();
        cts = null;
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
}
