namespace Auto_Clicker.Data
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

        public static bool IsSpecialKey(int vKey, out string formattedKey)
        {
            switch (vKey)
            {
                case VK_RETURN:

                    formattedKey = "{ENTER}";

                    return true;

                case VK_SHIFT:

                    formattedKey = "{SHIFT}";

                    return true;

                case VK_TAB:

                    formattedKey = "{TAB}";

                    return true;

                case VK_BACK:

                    formattedKey = "{BACKSPACE}";

                    return true;

                case VK_MENU:

                    formattedKey = "{ALT}";

                    return true;

                case VK_SPACE:

                    formattedKey = "{SPACE}";

                    return true;

                case VK_LMB:

                    formattedKey = "{LEFT MOUSE}";

                    return true;

                case VK_MMB:

                    formattedKey = "{MIDDLE MOUSE}";

                    return true;

                case VK_RMB:

                    formattedKey = "{RIGHT MOUSE}";

                    return true;

                default:

                    formattedKey = null;

                    return false;
            }
        }
    }
}