using Converters;
using System.Collections;

namespace Auto_Clicker_GUI.Data
{
    internal struct SpecialKeys
    {
        public const int VK_BACK = 0x08;
        public const int VK_CAPITAL = 0x14;
        public const int VK_CONTROL = 0x11;
        public const int VK_ESCAPE = 0x1B;
        public const int VK_MENU = 0x12;
        public const int VK_OEM_1 = 0xBA;
        public const int VK_OEM_COMMA = 0xBC;
        public const int VK_OEM_MINUS = 0xBD;
        public const int VK_OEM_PERIOD = 0xBE;
        public const int VK_OEM_PLUS = 0xBB;
        public const int VK_RETURN = 0x0D;
        public const int VK_SHIFT = 0x10;
        public const int VK_SPACE = 0x20;
        public const int VK_TAB = 0x09;
        public const int VK_LMB = 0x01;
        public const int VK_RMB = 0x02;
        public const int VK_MMB = 0x04;
        public const int VK_F1 = 0x70;
        public const int VK_F2 = 0x71;
        public const int VK_F3 = 0x72;
        public const int VK_F4 = 0x73;
        public const int VK_F5 = 0x74;
        public const int VK_F6 = 0x75;
        public const int VK_F7 = 0x76;
        public const int VK_F8 = 0x77;
        public const int VK_F9 = 0x78;
        public const int VK_F10 = 0x79;
        public const int VK_F11 = 0x7A;
        public const int VK_F12 = 0x7B;
        public const int VK_Insert = 0x2D;
        public const int VK_Delete = 0x2E;

        public static readonly Hashtable SpecialKeyTable = new Hashtable()
        {
            { VK_F1, "F1" },
            { VK_F2, "F2" },
            { VK_F3, "F3" },
            { VK_F4, "F4" },
            { VK_F5, "F5" },
            { VK_F6, "F6" },
            { VK_F7, "F7" },
            { VK_F8, "F8" },
            { VK_F9, "F9" },
            { VK_F10, "F10" },
            { VK_F11, "F11" },
            { VK_F12, "F12" },
            { VK_Insert, "{INSERT}" },
            { VK_Delete, "{DELETE}" },
            { VK_BACK, "{BACKSPACE}" },
            { VK_CAPITAL, "{CAPSLOCK}" },
            { VK_CONTROL, "{CTRL}" },
            { VK_ESCAPE, "{ESCAPE}" },
            { VK_MENU, "{ALT}" },
            { VK_OEM_1, ";" },
            { VK_OEM_COMMA, "," },
            { VK_OEM_MINUS, "-" },
            { VK_OEM_PERIOD, "-" },
            { VK_OEM_PLUS, "+" },
            { VK_RETURN, "{ENTER}" },
            { VK_SHIFT, "{SHIFT}" },
            { VK_SPACE, "{SPACE}" },
            { VK_TAB, "{TAB}" },
            { VK_LMB, "{LEFT MOUSE}" },
            { VK_MMB, "{MIDDLE MOUSE}" },
            { VK_RMB, "{RIGHT MOUSE}" }
        };

        public static bool IsMouseButton(int vKey)
        {
            switch (vKey)
            {
                case VK_LMB:
                case VK_MMB:
                case VK_RMB:
                    return true;

                default:
                    return false;
            }
        }

        public static bool IsSpecialKey(int vKey)
        {
            return SpecialKeyTable.ContainsKey(vKey);
        }

        public static bool IsSpecialKey(int vKey, out string formattedKey)
        {
            if (SpecialKeyTable.ContainsKey(vKey))
            {
                formattedKey = (string)SpecialKeyTable[vKey];

                return true;
            }
            else
            {
                formattedKey = null;

                return false;
            }
        }

        public static string GetFormattedKey(int vKey)
        {
            if (SpecialKeyTable.ContainsKey(vKey))
            {
                return (string)SpecialKeyTable[vKey];
            }

            return null;
        }
    }
}