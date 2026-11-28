using AutoClicker.Desktop.Data;

namespace AutoClicker.Desktop.Utilities;

internal static class InputUtilities
{
    public static InputData[] ParseToInputData(string text)
    {
        List<InputData> inputs = [];

        foreach (char c in text)
        {
            if (c == '\r')
            {
                continue;
            }

            if (c == '\n')
            {
                inputs.Add(new InputData(SpecialKeys.VK_RETURN));

                continue;
            }

            if (c == ' ')
            {
                inputs.Add(new InputData(SpecialKeys.VK_SPACE));

                continue;
            }

            if (c >= 'A' && c <= 'Z')
            {
                inputs.Add(new InputData(SpecialKeys.VK_SHIFT));
                inputs.Add(new InputData((int)c));

                continue;
            }

            if ((c >= 'a' && c <= 'z') || (c >= '0' && c <= '9'))
            {
                // Windows virtual key codes for letters are always uppercase (0x41-0x5A).
                // Lowercase ASCII codes (0x61-0x7A) collide with F-key codes (0x70-0x7B).
                inputs.Add(new InputData((int)char.ToUpperInvariant(c)));

                continue;
            }

            if (SpecialKeys.TryGetVKeyForChar(c, out int vKey))
            {
                inputs.Add(new InputData(vKey));
            }
            else if (char.IsLetterOrDigit(c) || char.IsSymbol(c) || char.IsPunctuation(c))
            {
                // Fallback: use Unicode input for characters without a VKey mapping (e.g. Cyrillic).
                inputs.Add(new InputData(c));
            }
        }

        return [.. inputs];
    }
}
