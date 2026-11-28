namespace AutoClicker.Desktop.Data;

public enum DataType : uint
{
    Mouse = Input.Mouse,
    Keyboard = Input.Keyboard
}

internal sealed class InputData
{
    public int VKey { get; }

    public char? UnicodeChar { get; }

    public DataType Type { get; }

    public string Name { get; }

    public Input[] Inputs { get; }

    /// <summary>
    /// Per-input delay in milliseconds. A value of 0 means "use the global delay".
    /// </summary>
    public int DelayMs { get; set; }

    public InputData(int vKey)
    {
        VKey = vKey;

        Name = SpecialKeys.GetFormattedKey(vKey) ?? ((char)vKey).ToString();

        Type = SpecialKeys.IsMouseButton(vKey)
            ? DataType.Mouse
            : DataType.Keyboard;

        Inputs = Type == DataType.Mouse
            ? CreateMouseInput(vKey)
            : CreateKeyboardInput(vKey);
    }

    public InputData(char unicodeChar)
    {
        VKey = 0;
        UnicodeChar = unicodeChar;
        Name = unicodeChar.ToString();
        Type = DataType.Keyboard;
        Inputs = CreateUnicodeInput(unicodeChar);
    }

    public bool IsSpecialKey()
    {
        return UnicodeChar is null && Type == DataType.Keyboard && SpecialKeys.IsSpecialKey(VKey);
    }

    public bool Send()
    {
        return NativeMethods.SendInput((uint)Inputs.Length, Inputs, Input.Size) == Inputs.Length;
    }

    public bool SendCombined(InputData inputData)
    {
        Input[] combinedInput =
        {
            Inputs[0],
            inputData.Inputs[0],
            inputData.Inputs[1],
            Inputs[1]
        };

        return NativeMethods.SendInput((uint)combinedInput.Length, combinedInput, Input.Size) == combinedInput.Length;
    }

    private static Input[] CreateMouseInput(int vKey)
    {
        uint downFlags = vKey switch
        {
            SpecialKeys.VK_LMB => MouseEventFlags.LeftDown,
            SpecialKeys.VK_MMB => MouseEventFlags.MiddleDown,
            SpecialKeys.VK_RMB => MouseEventFlags.RightDown,
            _ => throw new ArgumentException("Invalid mouse button", nameof(vKey))
        };

        return
        [
            new Input(Input.Mouse)
            {
                Data =
                {
                    Mouse =
                    {
                        Flags = downFlags
                    }
                }
            },
            new Input(Input.Mouse)
            {
                Data =
                {
                    Mouse =
                    {
                        Flags = downFlags * 2
                    }
                }
            }
        ];
    }

    private static Input[] CreateKeyboardInput(int vKey)
    {
        return
        [
            new Input(Input.Keyboard)
            {
                Data =
                {
                    Keyboard =
                    {
                        Vk = (short)vKey
                    }
                }
            },
            new Input(Input.Keyboard)
            {
                Data =
                {
                    Keyboard =
                    {
                        Vk = (short)vKey,
                        Flags = KeyEventFlags.KeyUp
                    }
                }
            }
        ];
    }

    private static Input[] CreateUnicodeInput(char unicodeChar)
    {
        return
        [
            new Input(Input.Keyboard)
            {
                Data =
                {
                    Keyboard =
                    {
                        Scan = (short)unicodeChar,
                        Flags = KeyEventFlags.Unicode
                    }
                }
            },
            new Input(Input.Keyboard)
            {
                Data =
                {
                    Keyboard =
                    {
                        Scan = (short)unicodeChar,
                        Flags = KeyEventFlags.Unicode | KeyEventFlags.KeyUp
                    }
                }
            }
        ];
    }
}
