using Auto_Clicker.Data;
using Auto_Clicker.Tools;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Windows;

namespace Auto_Clicker
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        #region Private Fields

        private List<InputData> Inputs = new List<InputData>();
        private KeyLogger KeyLogger = new KeyLogger();
        private List<ProcessStruct> ProcessList = new List<ProcessStruct>();
        private ProcessManager ProcessManager = new ProcessManager();
        private bool Recording;

        private bool Running = true;

        private bool Sending;

        #endregion Private Fields

        #region Public Constructors

        public MainWindow()
        {
            InitializeComponent();

            KeyLogger.OnKeyPressEvent += KeyLogger_OnKeyPressEvent;

            KeyLogger.Start();

            RecordedKeysBox.ItemsSource = Inputs;

            Thread inputThread = new Thread(InputSender)
            {
                IsBackground = true,
                Priority = ThreadPriority.BelowNormal
            };

            inputThread.Start();

            ProcessManager.Start();

            ProcessManager.OnUpdatedProcs += ProcessManager_OnUpdatedProcs;

            ProcessBox.ItemsSource = ProcessList;
        }

        #endregion Public Constructors

        #region Private Methods

        private void ClearKeysButton_Click(object sender, RoutedEventArgs e)
        {
            if (Inputs.Count > 0)
            {
                Inputs.Clear();

                RecordedKeysBox.Items.Refresh();
            }
        }

        private void InputSender()
        {
            while (Running)
            {
                if (Sending)
                {
                    foreach (InputData input in Inputs.ToArray())
                    {
                        if (!Sending)
                        {
                            break;
                        }

                        input.SendInput();

                        Thread.Sleep(300);
                    }
                }

                Thread.Sleep(500);
            }
        }

        private void KeyLogger_OnKeyPressEvent(object sender, int vKey, KeyState keyState)
        {
            static bool IsSpecialKey(int vKey, out string formattedKey)
            {
                switch (vKey)
                {
                    case SpecialKeys.VK_RETURN:

                        formattedKey = "{ENTER}";

                        return true;

                    case SpecialKeys.VK_SHIFT:

                        formattedKey = "{SHIFT}";

                        return true;

                    case SpecialKeys.VK_TAB:

                        formattedKey = "{TAB}";

                        return true;

                    case SpecialKeys.VK_BACK:

                        formattedKey = "{BACKSPACE}";

                        return true;

                    case SpecialKeys.VK_MENU:

                        formattedKey = "{ALT}";

                        return true;

                    case SpecialKeys.VK_SPACE:

                        formattedKey = "{SPACE}";

                        return true;

                    default:

                        formattedKey = null;

                        return false;
                }
            }

            if (keyState == KeyState.Pressed && Recording && vKey != 160)
            {
                object key;

                if (IsSpecialKey(vKey, out string specialKey))
                {
                    key = specialKey;
                }
                else
                {
                    key = (char)vKey;
                }

                Inputs.Add(new InputData(key, vKey));

                Dispatcher.BeginInvoke((Action)(() => RecordedKeysBox.Items.Refresh()));
            }
        }

        private void ProcessBox_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        {
        }

        private void ProcessManager_OnUpdatedProcs(ICollection<ProcessStruct> procs)
        {
            IEnumerator<ProcessStruct> currProcs = ((IEnumerable<ProcessStruct>)ProcessList.Where(_proc => !procs.Contains(_proc)).ToArray()).GetEnumerator();

            IEnumerator<ProcessStruct> newProcs = procs.Where(_proc => !ProcessList.Contains(_proc)).GetEnumerator();

            bool nextProc;

            bool _nextProc;

            try
            {
                do
                {
                    nextProc = currProcs.MoveNext();

                    _nextProc = newProcs.MoveNext();

                    if (nextProc)
                    {
                        ProcessList.Remove(currProcs.Current);
                    }

                    if (_nextProc)
                    {
                        ProcessList.Add(newProcs.Current);
                    }
                } while (nextProc || _nextProc);

                Dispatcher.BeginInvoke((Action)(() => ProcessBox.Items.Refresh()));
            }
            finally
            {
                currProcs.Dispose();

                newProcs.Dispose();
            }
        }

        private void StartRecordButton_Click(object sender, RoutedEventArgs e)
        {
            Recording = !Recording;

            StartRecordButton.Content = Recording ? "Stop Recording" : "Start Recording";
        }

        private void StartSendingButton_Click(object sender, RoutedEventArgs e)
        {
            Sending = !Sending;

            StartSendingButton.Content = Sending ? "Stop Sending" : "Start Sending";
        }

        #endregion Private Methods
    }
}