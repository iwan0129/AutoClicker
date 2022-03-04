using System;
using System.ComponentModel;

namespace Auto_Clicker_GUI.Data
{
    internal enum DataType : uint
    {
        Mouse = 0,
        Keyboard = 1
    }

    internal class InputData : IDisposable, INotifyPropertyChanged
    {
        private readonly string _Name;

        private bool Disposed;

        public event PropertyChangedEventHandler PropertyChanged;

        public int VKey { get; private set; }

        public INPUT[] Input { get; private set; }

        public DataType Type { get; private set; }

        public string Name
        {
            get => _Name;

            set
            {

            }
        }

        public InputData(int vKey)
        {
            _Name = SpecialKeys.IsSpecialKey(vKey, out string formattedKey)
                ? formattedKey
                : ((char)vKey).ToString();

            VKey = vKey;

            Type = vKey switch
            {
                SpecialKeys.VK_LMB or SpecialKeys.VK_MMB or SpecialKeys.VK_RMB => DataType.Mouse,
                _ => DataType.Keyboard,
            };

            switch (Type)
            {
                case DataType.Mouse:

                    uint flags = vKey switch
                    {
                        SpecialKeys.VK_LMB => MOUSEEVENTF.LEFTDOWN,
                        SpecialKeys.VK_MMB => MOUSEEVENTF.MIDDLEDOWN,
                        SpecialKeys.VK_RMB => MOUSEEVENTF.RIGHTDOWN,
                        _ => throw new Exception("Invalid mouse button")
                    };

                    Input = new INPUT[]
                    {
                        new(0)
                        {
                            Data =
                            {
                                Mouse =
                                {
                                    Flags = flags
                                }
                            }
                        },
                        new(0)
                        {
                            Data =
                            {
                                Mouse =
                                {
                                    Flags = flags * 2
                                }
                            }
                        }
                    };

                    break;

                case DataType.Keyboard:

                    Input = new INPUT[]
                    {
                        new(1)
                        {
                            Data =
                            {
                                Keyboard =
                                {
                                    Vk = (short)vKey
                                }
                            }
                        },
                        new(1)
                        {
                            Data =
                            {
                                Keyboard =
                                {
                                    Vk = (short)vKey,
                                    Flags = KEYEVENTF.KEYUP
                                }
                            }
                        }
                    };

                    break;
            }
        }

        ~InputData()
        {
            Dispose(false);
        }

        public bool IsSpecialKey()
        {
            return SpecialKeys.IsSpecialKey(Input[0].Data.Keyboard.Vk);
        }

        public bool Send()
        {
            return NativeMethods.SendInput(Input.Length, Input, INPUT.Size) == Input.Length;
        }

        public bool SendCombined(InputData inputData)
        {
            INPUT[] combinedInput =
            {
                Input[0],
                inputData.Input[0],
                inputData.Input[1],
                Input[1]
            };

            return NativeMethods.SendInput(combinedInput.Length, combinedInput, INPUT.Size) == combinedInput.Length;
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

                VKey = 0;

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