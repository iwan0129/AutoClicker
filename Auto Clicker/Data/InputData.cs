using System.Runtime.InteropServices;

namespace Auto_Clicker.Data
{
    internal class InputData
    {
        #region Public Constructors

        public InputData(object key, int data)
        {
            Key = key;

            Data = data;
        }

        public void SendInput()
        {
            INPUT[] inputData =
            {
                new INPUT(1),
                new INPUT(1)
            };

            inputData[1].Data.Keyboard.Flags = 2;

            inputData[0].Data.Keyboard.Vk = inputData[1].Data.Keyboard.Vk = (ushort)Data;

            NativeMethods.SendInput(inputData.Length, inputData, Marshal.SizeOf(typeof(INPUT)));
        }

        #endregion Public Constructors

        #region Public Properties

        public int Data { get; private set; }
        public object Key { get; private set; }

        #endregion Public Properties
    }
}