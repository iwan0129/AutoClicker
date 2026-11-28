using System.Runtime.InteropServices;

namespace AutoClicker.Desktop;

internal static class MouseEventFlags
{
    public const uint LeftDown = 0x0002;
    public const uint LeftUp = 0x0004;
    public const uint RightDown = 0x0008;
    public const uint RightUp = 0x0010;
    public const uint MiddleDown = 0x0020;
    public const uint MiddleUp = 0x0040;
}

internal static class KeyEventFlags
{
    public const uint KeyUp = 0x0002;
    public const uint Unicode = 0x0004;
}

[StructLayout(LayoutKind.Sequential)]
internal struct HardwareInput
{
    public int Msg;
    public short ParamL;
    public short ParamH;
}

[StructLayout(LayoutKind.Sequential)]
internal struct KeybdInput
{
    public short Vk;
    public short Scan;
    public uint Flags;
    public int Time;
    public UIntPtr ExtraInfo;
}

[StructLayout(LayoutKind.Sequential)]
internal struct MouseInput
{
    public int X;
    public int Y;
    public int MouseData;
    public uint Flags;
    public uint Time;
    public UIntPtr ExtraInfo;
}

[StructLayout(LayoutKind.Explicit)]
internal struct MouseKeybdHardwareInput
{
    [FieldOffset(0)]
    public HardwareInput Hardware;

    [FieldOffset(0)]
    public KeybdInput Keyboard;

    [FieldOffset(0)]
    public MouseInput Mouse;
}

[StructLayout(LayoutKind.Sequential)]
internal struct Input
{
    public const uint Mouse = 0;
    public const uint Keyboard = 1;

    public static readonly int Size = Marshal.SizeOf<Input>();

    public uint Type;
    public MouseKeybdHardwareInput Data;

    public Input(uint type)
    {
        Type = type;
    }
}

internal static class NativeMethods
{
    [DllImport("user32.dll")]
    public static extern short GetAsyncKeyState(int vKey);

    [DllImport("user32.dll")]
    public static extern uint SendInput(uint numberOfInputs, Input[] inputs, int sizeOfInputStructure);

    [DllImport("user32.dll")]
    public static extern bool SetForegroundWindow(IntPtr hWnd);
}
