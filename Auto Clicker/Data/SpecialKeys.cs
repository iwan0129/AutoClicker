using Converters;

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

        public static int GetActiveSpecialKey()
        {
            static bool KeyIsHeld(int key)
            {
                return new Short(NativeMethods.GetAsyncKeyState(key)).B1 == 0x80;
            }

            if (KeyIsHeld(VK_SHIFT))
            {
                return VK_SHIFT;
            }
            else if (KeyIsHeld(VK_CONTROL))
            {
                return VK_CONTROL;
            }
            else if (KeyIsHeld(VK_MENU))
            {
                return VK_MENU;
            }

            return 0;
        }
    }
}