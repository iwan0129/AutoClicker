using System;

namespace Auto_Clicker_GUI.Data
{
    internal enum DataType : uint
    {
        Mouse = 0,
        Keyboard = 1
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

    internal class InputData : IDisposable
    {
        private readonly DataType Type;

        private bool Disposed;

        public int Value { get; private set; }

        public string Name { get; private set; }

        public INPUT[] Input { get; private set; }

        public InputData(int vKey)
        {
            Value = vKey;

            Name = SpecialKeys.IsSpecialKey(vKey, out string formattedKey) ? formattedKey : ((char)vKey).ToString();

            switch (vKey)
            {
                case SpecialKeys.VK_LMB:
                case SpecialKeys.VK_MMB:
                case SpecialKeys.VK_RMB:

                    Type = DataType.Mouse;

                    break;

                default:

                    Type = DataType.Keyboard;

                    break;
            }

            switch (Type)
            {
                case DataType.Mouse:

                    Input = new INPUT[]
                    {
                        new INPUT(0),
                        new INPUT(0)
                    };

                    switch (vKey)
                    {
                        case SpecialKeys.VK_LMB:

                            Input[0].Data.Mouse.Flags = MOUSEEVENTF.LEFTDOWN;

                            Input[1].Data.Mouse.Flags = MOUSEEVENTF.LEFTUP;

                            break;

                        case SpecialKeys.VK_MMB:

                            Input[0].Data.Mouse.Flags = MOUSEEVENTF.MIDDLEDOWN;

                            Input[1].Data.Mouse.Flags = MOUSEEVENTF.MIDDLEUP;

                            break;

                        case SpecialKeys.VK_RMB:

                            Input[0].Data.Mouse.Flags = MOUSEEVENTF.RIGHTDOWN;

                            Input[1].Data.Mouse.Flags = MOUSEEVENTF.RIGHTUP;

                            break;
                    }

                    break;

                case DataType.Keyboard:

                    Input = new INPUT[]
                    {
                        new INPUT(1),
                        new INPUT(1)
                    };

                    Input[1].Data.Keyboard.Flags = KEYEVENTF.KEYUP;

                    Input[0].Data.Keyboard.Vk = Input[1].Data.Keyboard.Vk = (ushort)vKey;

                    break;
            }
        }

        ~InputData()
        {
            Dispose(false);
        }

        public bool IsSpecialKey()
        {
            return SpecialKeys.IsSpecialKey(Value);
        }

        public void Send()
        {
            NativeMethods.SendInput(Input.Length, Input, INPUT.Size);
        }

        public void SendCombined(InputData inputData)
        {
            INPUT[] combinedInput =
            {
                Input[0],
                inputData.Input[0],
                inputData.Input[1],
                Input[1]
            };

            NativeMethods.SendInput(combinedInput.Length, combinedInput, INPUT.Size);
        }

        protected virtual void Dispose(bool disposing)
        {
            if (!Disposed)
            {
                Disposed = true;

                if (disposing)
                {
                }

                Input = null;

                Value = 0;

                Name = null;
            }
        }

        public void Dispose()
        {
            Dispose(true);

            GC.SuppressFinalize(this);
        }
    }
}