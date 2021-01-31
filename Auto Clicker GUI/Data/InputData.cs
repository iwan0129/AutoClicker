using System;
using System.ComponentModel;

namespace Auto_Clicker_GUI.Data
{
    internal enum DataType : uint
    {
        Mouse = 0,
        Keyboard = 1
    }

    internal struct InputUpdate
    {
        public string Name;

        public int Value;

        public INPUT[] Input;

        public InputUpdate(InputData inputData)
        {
            Value = inputData.Value;

            Name = inputData.Name;

            Input = inputData.Input;
        }
    }

    internal class InputData : IDisposable, INotifyPropertyChanged
    {
        private readonly DataType Type;

        private string _Name;

        private bool Disposed;

        public event PropertyChangedEventHandler PropertyChanged;

        public int Value { get; private set; }

        public INPUT[] Input { get; private set; }

        public string Name
        {
            get => _Name;

            set
            {

            }
        }

        public InputData(int vKey)
        {
            _Name = SpecialKeys.IsSpecialKey(vKey, out string formattedKey) ? formattedKey : ((char)vKey).ToString();

            Value = vKey;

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

            Input = new[]
            {
                new INPUT((uint)Type),
                new INPUT((uint)Type)
            };

            switch (Type)
            {
                case DataType.Mouse:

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

                    Input[1].Data.Keyboard.Flags = KEYEVENTF.KEYUP;

                    Input[0].Data.Keyboard.Vk = Input[1].Data.Keyboard.Vk = (short)vKey;

                    break;
            }
        }

        ~InputData()
        {
            Dispose(false);
        }

        public void Update(InputUpdate update)
        {
            _Name = update.Name;

            Value = update.Value;

            Input = update.Input;

            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs("Name"));
        }

        public bool IsSpecialKey()
        {
            return SpecialKeys.IsSpecialKey(Input[0].Data.Keyboard.Vk);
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