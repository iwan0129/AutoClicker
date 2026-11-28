using AutoClicker.Desktop.Data;

namespace AutoClicker.Desktop.Utilities;

internal static class InputUtilities
{
    public static InputData[] ParseToInputData(string text)
    {
        List<InputData> inputs = [];

        for (int i = 0; i < text.Length; i++)
        {
            char c = text[i];

            if (char.IsHighSurrogate(c) && i + 1 < text.Length && char.IsLowSurrogate(text[i + 1]))
            {
                // Non-BMP code point (surrogate pair): send each half as Unicode so the
                // pair is preserved instead of being dropped as an invalid lone surrogate.
                inputs.Add(new InputData(c));
                inputs.Add(new InputData(text[i + 1]));
                i++;

                continue;
            }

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

            if (c == '+')
            {
                // VK_OEM_PLUS without Shift produces '=' on a US layout; send '+' as Unicode.
                inputs.Add(new InputData(c));

                continue;
            }

            if (SpecialKeys.TryGetVKeyForChar(c, out int vKey))
            {
                inputs.Add(new InputData(vKey));
            }
            else if (IsSendableChar(c))
            {
                // Fallback: use Unicode input for characters without a VKey mapping
                // (e.g. Cyrillic, combining marks).
                inputs.Add(new InputData(c));
            }
        }

        return [.. inputs];
    }

    private static bool IsSendableChar(char c)
    {
        return char.IsLetterOrDigit(c) || char.IsSymbol(c) || char.IsPunctuation(c);
    }
}
