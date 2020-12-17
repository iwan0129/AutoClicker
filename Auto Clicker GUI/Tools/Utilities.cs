using System;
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
    }
}
