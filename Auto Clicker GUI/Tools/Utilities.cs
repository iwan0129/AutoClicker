using Auto_Clicker_GUI.Data;
using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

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
                    inputs.Add(new InputData(vKey));
                }
                else
                {
                    inputs.Add(new InputData(extraKey));

                    inputs.Add(new InputData(vKey));
                }
            }

            return inputs;
        }

        public static T GetLastSelectedItem<T>(this DataGrid dataGrid)
        {
            int length = dataGrid.SelectedItems.Count;

            return (T)dataGrid.SelectedItems[length > 1 ? length - 1 : length];
        }
    }
}
