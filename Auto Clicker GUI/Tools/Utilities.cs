using Auto_Clicker_GUI.Data;
using System;
using System.Collections.Generic;
using System.Windows.Input;

namespace Auto_Clicker_GUI.Tools
{
    internal static class Utilities
    {
        public static char ToChar(this Key key)
        {
            if (key >= Key.A && key <= Key.Z)
            {
                return (char)('a' + (key - Key.A));
            }
            else if (key >= Key.D0 && key <= Key.D9)
            {
                return (char)('0' + (key - Key.D0));
            }

            return '\0';
        }

        public static T[] FindAll<T>(this T[] array, Predicate<T> predict)
        {
            return Array.FindAll(array, predict);
        }

        public static IEnumerable<InputData> ParseToInputData(this string str)
        {
            List<InputData> inputs = new List<InputData>();

            for (int offset = 0; offset < str.Length; offset++)
            {
                char c = str[offset];

                int vKey;

                int extraKey = 0;

                string keyValue;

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
                    keyValue = SpecialKeys.GetFormattedKey(vKey) ?? c.ToString();

                    inputs.Add(new InputData(keyValue, vKey));
                }
                else
                {
                    keyValue = SpecialKeys.GetFormattedKey(extraKey);

                    inputs.Add(new InputData(keyValue, extraKey));

                    keyValue = SpecialKeys.GetFormattedKey(vKey) ?? c.ToString();

                    inputs.Add(new InputData(keyValue, vKey));
                }
            }

            return inputs;
        }
    }
}
