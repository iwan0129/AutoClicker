using System.Threading.Channels;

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
    private readonly Channel<(int Key, KeyState State)> dispatchChannel =
        Channel.CreateUnbounded<(int, KeyState)>();

    private CancellationTokenSource? cts;

    private Task? pumpTask;

    private Task? consumerTask;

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
        consumerTask = ConsumeAsync();
        pumpTask = PumpAsync(cts.Token);
    }

    public async Task StopAsync()
    {
        if (cts is null)
        {
            return;
        }

        cts.Cancel();

        // Signal the consumer to drain any remaining events and then stop.
        dispatchChannel.Writer.TryComplete();

        if (pumpTask is not null)
        {
            try
            {
                await pumpTask.ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
            }
        }

        if (consumerTask is not null)
        {
            try
            {
                await consumerTask.ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
            }
        }

        cts.Dispose();
        cts = null;
        pumpTask = null;
        consumerTask = null;
    }

    private async Task PumpAsync(CancellationToken token)
    {
        while (!token.IsCancellationRequested)
        {
            for (int key = 0; key <= MaxVirtualKey; key++)
            {
                // GetAsyncKeyState sets the high bit (0x8000) while the key is held down.
                // The low bit (0x0001) is a one-shot transition flag and is unreliable here.
                bool down = (keyStateProvider(key) & 0x8000) != 0;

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

            await Task.Delay(1, token).ConfigureAwait(false);
        }
    }

    private async Task ConsumeAsync()
    {
        await foreach ((int key, KeyState state) in dispatchChannel.Reader.ReadAllAsync().ConfigureAwait(false))
        {
            OnKeyPress? handler = OnKeyPressEvent;

            if (handler is null)
            {
                continue;
            }

            try
            {
                handler(this, key, state);
            }
            catch
            {
                // A subscriber exception must not take down the consumer.
            }
        }
    }

    public void Dispose()
    {
        cts?.Dispose();
        cts = null;
    }

    private void Dispatch(int key, KeyState keyState)
    {
        dispatchChannel.Writer.TryWrite((key, keyState));
    }
}
