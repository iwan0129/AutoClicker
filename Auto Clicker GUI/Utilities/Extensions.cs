using System.Linq;
using System.Windows.Controls;
using System.Windows.Input;

namespace Auto_Clicker_GUI.Utilities
{
    internal static class Extensions
    {
        public static char ToChar(this Key key)
        {
            if (key is >= Key.A and <= Key.Z)
            {
                return (char)('a' + (key - Key.A));
            }
            else if (key is >= Key.D0 and <= Key.D9)
            {
                return (char)('0' + (key - Key.D0));
            }

            return '\0';
        }

        public static T GetLastSelectedItem<T>(this DataGrid dataGrid)
        {
            int length = dataGrid.SelectedItems.Count;

            return (T)dataGrid.SelectedItems[length > 1 ? length - 1 : length];
        }

        public static bool EqualsOneOf<T>(this T obj, params T[] objects)
        {
            return objects.Contains(obj);
        }
    }
}
