using Auto_Clicker_GUI.Data;
using System.Collections.Generic;

namespace Auto_Clicker_GUI.Utilities
{
    internal static class InputUtilities
    {
        public static IEnumerable<InputData> ParseToInputData(this string str)
        {
            List<InputData> inputs = new();

            for (int offset = 0; offset < str.Length; offset++)
            {
                char c = str[offset];

                int vKey;

                int extraKey = 0;

                if (char.IsLetter(c))
                {
                    if (c >= 97 && c <= 122)
                    {
                        vKey = c - 32;
                    }
                    else
                    {
                        extraKey = SpecialKeys.VK_SHIFT;

                        vKey = c;
                    }
                }
                else
                {
                    vKey = c;
                }

                if (extraKey == 0)
                {
                    inputs.Add(new(vKey));
                }
                else
                {
                    inputs.Add(new(extraKey));

                    inputs.Add(new(vKey));
                }
            }

            return inputs;
        }
    }
}
