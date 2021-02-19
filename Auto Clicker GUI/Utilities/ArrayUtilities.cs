using System;

namespace Auto_Clicker_GUI.Utilities
{
    internal static class ArrayUtilities
    {
        public static T[] FindAll<T>(this T[] array, Predicate<T> predict)
        {
            return Array.FindAll(array, predict);
        }
    }
}
