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

            if (c >= 'a' && c <= 'z')
            {
                inputs.Add(new InputData(SpecialKeys.VK_SHIFT));
                inputs.Add(new InputData(c - 'a' + 'A'));

                continue;
            }

            if ((c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9'))
            {
                inputs.Add(new InputData(c));

                continue;
            }

            if (SpecialKeys.TryGetVKeyForChar(c, out int vKey))
            {
                inputs.Add(new InputData(vKey));
            }
        }

        return [.. inputs];
    }
}
