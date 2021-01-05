using System;
using System.Runtime.InteropServices;

namespace Auto_Clicker_GUI
{
    [Flags]
    internal enum Msg : int
    {
        SW_HIDE = 0x00,
        SW_RESTORE = 0x09,
        WM_SYSCOMMAND = 0x0112,
        SC_MINIMIZE = 0xF02,
        SC_CLOSE = 0xF060,
        SC_RESTORE = 0xF120,
        SC_MONITORPOWER = 0xF170
    }

    [Flags]
    internal enum PROCESS : int
    {
        None = 0,
        TERMINATE = 0x0001,
        CREATE_THREAD = 0x0002,
        VM_OPERATION = 0x0008,
        VM_READ = 0x0010,
        VM_WRITE = 0x0020,
        DUP_HANDLE = 0x0040,
        CREATE_PROCESS = 0x0080,
        SET_QUOTA = 0x0100,
        SET_INFORMATION = 0x0200,
        QUERY_INFORMATION = 0x0400,
        SUSPEND_RESUME = 0x0800,
        QUERY_LIMITED_INFORMATION = 0x1000,
        SYNCHRONIZE = 0x00100000,
        ALL_ACCESS = CREATE_PROCESS | CREATE_THREAD | DUP_HANDLE | QUERY_INFORMATION | QUERY_LIMITED_INFORMATION | SET_INFORMATION | SET_QUOTA | SUSPEND_RESUME | TERMINATE | VM_OPERATION | VM_READ | VM_WRITE | SYNCHRONIZE
    }

    internal enum PROCESSPRIORITY : int
    {
        NORMAL = 0x00000020,
        IDLE = 0x00000040,
        HIGH = 0x00000080,
        REALTIME = 0x00000100,
        BELOW_NORMAL = 0x00004000,
        ABOVE_NORMAL = 0x00008000,
        BACKGROUND_BEGIN = 0x00100000,
        BACKGROUND_END = 0x00200000
    }

    [Flags]
    internal enum TH32CS : uint
    {
        NONE = 0,
        SNAPHEAPLIST = 0x00000001,
        SNAPPROCESS = 0x00000002,
        SNAPTHREAD = 0x00000004,
        SNAPMODULE = 0x00000008,
        SNAPMODULE32 = 0x00000010,
        SNAPALL = SNAPHEAPLIST | SNAPMODULE | SNAPMODULE32 | SNAPPROCESS | SNAPTHREAD,
        INHERIT = 0x80000000
    }

    internal struct MOUSEEVENTF
    {
        public const uint MOVE = 0x0001;
        public const uint LEFTDOWN = 0x0002;
        public const uint LEFTUP = 0x0004;
        public const uint RIGHTDOWN = 0x0008;
        public const uint RIGHTUP = 0x0010;
        public const uint MIDDLEDOWN = 0x0020;
        public const uint MIDDLEUP = 0x0040;
        public const uint WHEEL = 0x0800;
        public const uint ABSOLUTE = 0x8000;
    }

    internal struct KEYEVENTF
    {
        public const uint KEYUP = 0x0002;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct HARDWAREINPUT
    {
        public int Msg;

        public short ParamL;
        public short ParamH;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct INPUT
    {
        public static readonly int Size = Marshal.SizeOf(typeof(INPUT));

        public uint Type;

        public MOUSEKEYBDHARDWAREINPUT Data;

        public INPUT(uint type)
        {
            Type = type;

            Data = new MOUSEKEYBDHARDWAREINPUT();
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct KEYBDINPUT
    {
        public short Vk;
        public short Scan;

        public uint Flags;

        public int Time;

        public UIntPtr ExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct MOUSEINPUT
    {
        public int X;
        public int Y;
        public int MouseData;

        public uint Flags;
        public uint Time;

        public UIntPtr ExtraInfo;
    }

    [StructLayout(LayoutKind.Explicit)]
    internal struct MOUSEKEYBDHARDWAREINPUT
    {
        [FieldOffset(0)]
        public HARDWAREINPUT Hardware;

        [FieldOffset(0)]
        public KEYBDINPUT Keyboard;

        [FieldOffset(0)]
        public MOUSEINPUT Mouse;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct PROCESSENTRY32
    {
        public uint dwSize;
        public uint cntUsage;
        public uint th32ProcessID;
        public uint th32ModuleID;
        public uint cntThreads;
        public uint th32ParentProcessID;
        public uint dwFlags;

        public IntPtr th32DefaultHeapID;

        public int pcPriClassBase;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)]
        public string szExeFile;

        public PROCESSENTRY32(uint dwSize) : this()
        {
            this.dwSize = dwSize;
        }
    };

    internal static class NativeMethods
    {
        [DllImport("gdi32.dll", SetLastError = true)]
        public static extern bool BitBlt(IntPtr hdcDest, int xDest, int yDest, int wDest, int hDest, IntPtr hdcSource, int xSrc, int ySrc, int RasterOp);

        [DllImport("user32.dll")]
        public static extern bool BlockInput(bool fBlockIt);

        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern bool CloseHandle(IntPtr Handle);

        [DllImport("gdi32.dll", SetLastError = true)]
        public static extern IntPtr CreateCompatibleBitmap(IntPtr hdc, int nWidth, int nHeight);

        [DllImport("gdi32.dll", SetLastError = true)]
        public static extern IntPtr CreateCompatibleDC(IntPtr hdc);

        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern IntPtr CreateToolhelp32Snapshot(TH32CS dwFlags, uint th32ProcessID);

        [DllImport("gdi32.dll", SetLastError = true)]
        public static extern int DeleteDC(IntPtr hDc);

        [DllImport("gdi32.dll", SetLastError = true)]
        public static extern int DeleteObject(IntPtr Ptr);

        [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        public static extern IntPtr FindWindow(string lpName, string lpMessage);

        [DllImport("user32.dll")]
        public static extern short GetAsyncKeyState(int vKey);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern IntPtr GetDC(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern IntPtr GetForegroundWindow();

        [DllImport("kernel32.dll")]
        public static extern int GetPriorityClass(IntPtr hProcess);

        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern IntPtr OpenProcess(PROCESS Access, bool bInheritHandle, uint processID);

        [DllImport("kernel32.dll")]
        public static extern bool Process32Next(IntPtr hSnapshot, ref PROCESSENTRY32 lppe);

        [DllImport("user32.dll")]
        public static extern uint SendInput(int numberOfInputs, INPUT[] inputs, int sizeOfInputStructure);

        [DllImport("user32.dll")]
        public static extern IntPtr SendMessage(IntPtr hWnd, Msg uMsg, int wParam, int lParam);

        [DllImport("user32.dll")]
        public static extern IntPtr SendMessage(IntPtr HWND, Msg uMsg, Msg wMsg, int LParam);

        [DllImport("user32.dll")]
        public static extern bool SetForegroundWindow(IntPtr hWnd);

        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern bool SetPriorityClass(IntPtr hProcess, PROCESSPRIORITY dwPriorityClass);

        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern bool TerminateProcess(IntPtr hProcess, uint uExitCode);
    }
}