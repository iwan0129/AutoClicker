using Auto_Clicker.Data;
using Auto_Clicker.Tools;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Controls;

namespace Auto_Clicker
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        private ProcessManager ProcessManager = new ProcessManager();
        private KeyLogger KeyLogger = new KeyLogger();
        private List<InputData> Inputs = new List<InputData>();
        private List<ProcessStruct> ProcessList = new List<ProcessStruct>();

        private bool Recording;
        private bool Running = true;
        private bool Sending;

        private ProcessStruct SelectedProcess { get; set; }
        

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
                NativeMethods.GetWindowThreadProcessId(NativeMethods.GetForegroundWindow(), out uint pID);

                if (Sending && pID == SelectedProcess.Id)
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
            if (keyState == KeyState.Pressed && Recording && vKey != 160)
            {
                object key;

                if (SpecialKeys.IsSpecialKey(vKey, out string specialKey))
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

        private void ProcessBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            SelectedProcess = (ProcessStruct)ProcessBox.SelectedItem;
        }

        private void ProcessManager_OnUpdatedProcs(ICollection<ProcessStruct> procs)
        {
            void UpdateList()
            {
                using IEnumerator<ProcessStruct> currProcs = ((IEnumerable<ProcessStruct>)ProcessList.Where(_proc => !procs.Contains(_proc)).ToArray()).GetEnumerator();

                using IEnumerator<ProcessStruct> newProcs = procs.Where(_proc => !ProcessList.Contains(_proc)).GetEnumerator();

                bool nextProc;

                bool _nextProc;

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
            }

            UpdateList();

            ProcessList.Sort((p1, p2) => string.Compare(p1.Name, p2.Name));

            Dispatcher.Invoke(() => ProcessBox.Items.Refresh());
        }

        private void StartRecordButton_Click(object sender, RoutedEventArgs e)
        {
            Recording = !Recording;

            if (!Recording && Inputs[Inputs.Count - 1].Data == SpecialKeys.VK_LMB)
            {
                Inputs.RemoveAt(Inputs.Count - 1);

                RecordedKeysBox.Items.Refresh();
            }

            StartRecordButton.Content = Recording ? "Stop Recording" : "Start Recording";
        }

        private void StartSendingButton_Click(object sender, RoutedEventArgs e)
        {
            Sending = !Sending;

            StartSendingButton.Content = Sending ? "Stop Sending" : "Start Sending";
        }
    }
}