using Converters;
using System;
using System.Threading;

namespace Auto_Clicker.Tools
{
    public delegate void OnKeyPress(object sender, int vKey, KeyState keyState);

    public enum KeyState : short
    {
        None = 0,
        Pressed = 1,
        Held = 0x80
    }

    internal class KeyLogger : IDisposable
    {
        #region Private Fields

        private bool Disposed;

        #endregion Private Fields

        #region Public Constructors

        public KeyLogger()
        {
        }

        #endregion Public Constructors

        #region Private Destructors

        ~KeyLogger()
        {
            Dispose(false);
        }

        #endregion Private Destructors

        #region Public Events

        public event OnKeyPress OnKeyPressEvent;

        #endregion Public Events

        #region Public Properties

        public bool Running { get; private set; }

        #endregion Public Properties

        #region Private Methods

        private void Logger()
        {
            static bool IsPressedOrHeld(Short keyConverter, out KeyState keyState)
            {
                return (keyState = keyConverter.B0 == 1 
                    ? KeyState.Pressed 
                    : keyConverter.B1 == 0x80 
                    ? KeyState.Held 
                    : KeyState.None) != KeyState.None;
            }

            Short keyConverter = new Short();

            while (Running)
            {
                for (int key = 0; key <= 255; key++)
                {
                    keyConverter.Value = NativeMethods.GetAsyncKeyState(key);

                    if (IsPressedOrHeld(keyConverter, out KeyState keyState))
                    {
                        OnKeyPressEvent?.BeginInvoke(this, key, keyState, null, null);
                    }
                }

                Thread.Sleep(1);
            }
        }

        #endregion Private Methods

        #region Protected Methods

        protected virtual void Dispose(bool disposing)
        {
            if (!Disposed)
            {
                OnKeyPressEvent = null;

                if (disposing)
                {
                    Disposed = true;

                    Running = false;
                }
            }
        }

        #endregion Protected Methods

        #region Public Methods

        public void Dispose()
        {
            Dispose(true);

            GC.SuppressFinalize(this);
        }

        public void Start()
        {
            if (!Running)
            {
                Running = true;

                Thread logger = new Thread(Logger)
                {
                    IsBackground = true,
                    Priority = ThreadPriority.Lowest
                };

                logger.Start();
            }
        }

        public void Stop()
        {
            Running = false;
        }

        #endregion Public Methods
    }
}