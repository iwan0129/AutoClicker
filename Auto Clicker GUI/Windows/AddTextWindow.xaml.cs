using System;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;

namespace Auto_Clicker_GUI.Windows
{
    public delegate void AddTextDelegate(object sender, string str);

    public partial class AddTextWindow : Window, IDisposable
    {
        private bool disposed;

        private AddTextDelegate textDelegate;

        public IntPtr Handle { get; private set; }

        public AddTextWindow(AddTextDelegate textDelegate)
        {
            InitializeComponent();

            Handle = new WindowInteropHelper(GetWindow(this)).EnsureHandle();

            this.textDelegate = textDelegate;
        }

        ~AddTextWindow()
        {
            Dispose(false);
        }

        private void AddTextWin_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            Dispose();

            Dispatcher.CurrentDispatcher.BeginInvokeShutdown(DispatcherPriority.Normal);
        }

        protected virtual void Dispose(bool disposing)
        {
            if (!disposed)
            {
                disposed = true;

                if (disposing)
                {

                }

                Handle = IntPtr.Zero;

                textDelegate = null;
            }
        }

        public void Dispose()
        {
            Dispose(true);

            GC.SuppressFinalize(this);
        }

        private void AddTextButton_Click(object sender, RoutedEventArgs e)
        {
            if (!string.IsNullOrEmpty(TxtBox.Text))
            {
                textDelegate?.BeginInvoke(this, TxtBox.Text, null, null);

                Close();
            }
        }
    }
}
