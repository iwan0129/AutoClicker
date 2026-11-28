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
    private Thread? loggerThread;

    private volatile bool running;

    public event OnKeyPress? OnKeyPressEvent;

    public bool Running => running;

    public void Start()
    {
        if (running)
        {
            return;
        }

        running = true;

        loggerThread = new Thread(Logger)
        {
            IsBackground = true,
            Priority = ThreadPriority.Lowest
        };

        loggerThread.Start();
    }

    public void Stop()
    {
        running = false;
    }

    private void Logger()
    {
        while (running)
        {
            for (int key = 0; key <= 255; key++)
            {
                if (TryDecodeState(NativeMethods.GetAsyncKeyState(key), out KeyState keyState))
                {
                    OnKeyPressEvent?.BeginInvoke(this, key, keyState, null, null);
                }
            }

            Thread.Sleep(1);
        }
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
