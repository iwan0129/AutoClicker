using Auto_Clicker.Data;
using Auto_Clicker.Tools;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Auto_Clicker
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        private readonly ProcessManager ProcessManager = new ProcessManager();
        private readonly KeyLogger KeyLogger = new KeyLogger();
        private readonly List<InputData> Inputs = new List<InputData>();
        private readonly List<ProcessStruct> ProcessList = new List<ProcessStruct>();

        private readonly bool Running = true;

        private ProcessStruct SelectedProcess { get; set; }

        private bool Recording { get; set; }

        private bool Sending { get; set; }

        private bool CapturingHotkey { get; set; }

        private int StartKey { get; set; }

        private int InputDelay { get; set; }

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

            StartKey = SpecialKeys.VK_F7;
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

                        Thread.Sleep(InputDelay);
                    }
                }

                Thread.Sleep(500);
            }
        }

        private void KeyLogger_OnKeyPressEvent(object sender, int vKey, KeyState keyState)
        {
            if (keyState == KeyState.Pressed)
            {
                if ((Recording || CapturingHotkey) && vKey != 160)
                {
                    object key;

                    if (!CapturingHotkey)
                    {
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
                    else
                    {
                        if (SpecialKeys.IsMouseButton(vKey))
                        {
                            return;
                        }
                        else if (SpecialKeys.IsSpecialKey(vKey, out string specialKey))
                        {
                            key = specialKey;
                        }
                        else
                        {
                            key = (char)vKey;
                        }

                        StartKey = vKey;

                        Dispatcher.Invoke(() => StartKeyBox.Text = key.ToString());

                    }
                }
                else if (vKey == StartKey)
                {
                    Dispatcher.Invoke(() => StartSendingButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)));
                }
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
                using IEnumerator<ProcessStruct> currProcs = ProcessList.Where(_proc => !procs.Contains(_proc)).ToList().GetEnumerator();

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

        private void StartKeyBox_LostFocus(object sender, RoutedEventArgs e)
        {
            CapturingHotkey = false;
        }

        private void StartKeyBox_GotFocus(object sender, RoutedEventArgs e)
        {
            CapturingHotkey = true;
        }

        private void InputDelayBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (!string.IsNullOrEmpty(InputDelayBox.Text))
            {
                InputDelay = int.Parse(InputDelayBox.Text);
            }
        }

        private void InputDelayBox_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (!char.IsNumber(e.Key.ToChar()) && e.Key != Key.Back)
            {
                e.Handled = true;
            }
        }

        private void InputDelayBox_LostFocus(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrEmpty(InputDelayBox.Text))
            {
                InputDelayBox.Text = "0";
            }
        }
    }
}