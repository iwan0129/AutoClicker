using System;
using System.Runtime.InteropServices;

namespace Auto_Clicker.Data
{
    internal enum DataType : uint
    {
        Mouse = 0,
        Keyboard = 1
    }

    [Flags]
    internal enum InputFlags : uint
    {
        MOUSEEVENTF_MOVE = 0x0001,
        MOUSEEVENTF_LEFTDOWN = 0x0002,
        KEYEVENTF_KEYUP = MOUSEEVENTF_LEFTDOWN,
        MOUSEEVENTF_LEFTUP = 0x0004,
        MOUSEEVENTF_RIGHTDOWN = 0x0008,
        MOUSEEVENTF_RIGHTUP = 0x0010,
        MOUSEEVENTF_MIDDLEDOWN = 0x0020,
        MOUSEEVENTF_MIDDLEUP = 0x0040,
        MOUSEEVENTF_WHEEL = 0x0800,
        MOUSEEVENTF_ABSOLUTE = 0x8000
    }

    internal class InputData
    {
        private readonly DataType Type;

        public int Data { get; }

        public string Key { get; }

        public InputData(string key, int data)
        {
            Key = key;

            Data = data;

            switch (data)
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
        }


        public bool IsSpecialKey()
        {
            return SpecialKeys.IsSpecialKey(Data);
        }

        public void SendInput()
        {
            INPUT[] input = ToInput();

            NativeMethods.SendInput(input.Length, input, Marshal.SizeOf(typeof(INPUT)));
        }

        public void CombinedSend(InputData inputData)
        {
            INPUT[] input = ToInput();

            INPUT[] _input = inputData.ToInput();

            INPUT[] combinedInput =
            {
                _input[0],
                input[0],
                input[1],
                _input[1]
            };

            NativeMethods.SendInput(combinedInput.Length, combinedInput, Marshal.SizeOf(typeof(INPUT)));
        }

        public INPUT[] ToInput()
        {
            INPUT[] input;

            switch (Type)
            {
                case DataType.Mouse:

                    input = new INPUT[]
                    {
                        new INPUT(0),
                        new INPUT(0)
                    };

                    switch (Data)
                    {
                        case SpecialKeys.VK_LMB:

                            input[0].Data.Mouse.Flags = (uint)InputFlags.MOUSEEVENTF_LEFTDOWN;

                            input[1].Data.Mouse.Flags = (uint)InputFlags.MOUSEEVENTF_LEFTUP;

                            break;

                        case SpecialKeys.VK_MMB:

                            input[0].Data.Mouse.Flags = (uint)InputFlags.MOUSEEVENTF_MIDDLEDOWN;

                            input[1].Data.Mouse.Flags = (uint)InputFlags.MOUSEEVENTF_MIDDLEUP;

                            break;

                        case SpecialKeys.VK_RMB:

                            input[0].Data.Mouse.Flags = (uint)InputFlags.MOUSEEVENTF_RIGHTDOWN;

                            input[1].Data.Mouse.Flags = (uint)InputFlags.MOUSEEVENTF_RIGHTUP;

                            break;

                        default:

                            return null;
                    }

                    return input;

                case DataType.Keyboard:

                    input = new INPUT[]
                    {
                        new INPUT(1),
                        new INPUT(1)
                    };

                    input[1].Data.Keyboard.Flags = (uint)InputFlags.KEYEVENTF_KEYUP;

                    input[0].Data.Keyboard.Vk = input[1].Data.Keyboard.Vk = (ushort)Data;

                    return input;

                default:

                    return null;
            }
        }
    }
}