using Auto_Clicker_GUI.Data;
using Auto_Clicker_GUI.Tools;
using Auto_Clicker_GUI.Utilities;
using Auto_Clicker_GUI.Windows;
using System;
using System.ComponentModel;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;

namespace Auto_Clicker_GUI
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        private readonly KeyLogger KeyLogger = new();

        private readonly InputList Inputs = new();

        private bool running = true;

        private AddTextWindow textWindow;

        private int StartKey { get; set; }

        private int InputDelay { get; set; }

        private bool Recording { get; set; }

        private bool Sending { get; set; }

        private bool CapturingHotkey { get; set; }

        public MainWindow()
        {
            InitializeComponent();

            KeyLogger.OnKeyPressEvent += KeyLogger_OnKeyPressEvent;

            KeyLogger.Start();

            RecordedKeysBox.ItemsSource = Inputs;

            Thread inputThread = new(InputSender)
            {
                IsBackground = true,
                Priority = ThreadPriority.BelowNormal
            };

            inputThread.Start();

            StartKey = SpecialKeys.VK_F2;

            StartKeyBox.Text = "F2";
        }

        private void AddedTextEvent(object sender, string text)
        {
            Dispatcher.BeginInvoke((Action)(() =>
            {
                foreach (InputData inputData in text.ParseToInputData())
                {
                    Inputs.Add(inputData);
                }

                RecordedKeysBox.Items.Refresh();
            }), DispatcherPriority.Background);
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
            while (running)
            {
                if (Sending)
                {
                    InputData[] inputs = Inputs.ToArray();

                    int length = inputs.Length - 1;

                    for (int offset = 0; offset < inputs.Length; offset++)
                    {
                        InputData input = inputs[offset];

                        if (!Sending)
                        {
                            break;
                        }

                        if (input.IsSpecialKey() && offset < length && !inputs[offset + 1].IsSpecialKey())
                        {
                            input.SendCombined(inputs[++offset]);
                        }
                        else
                        {
                            input.Send();
                        }

                        for (int i = 0; i < InputDelay; i++)
                        {
                            if (!Sending)
                            {
                                break;
                            }

                            Thread.Sleep(1);
                        }
                    }
                }

                Thread.Sleep(1);
            }
        }

        private void KeyLogger_OnKeyPressEvent(object sender, int vKey, KeyState keyState)
        {
            if (keyState == KeyState.Pressed)
            {
                if ((Recording || CapturingHotkey) && !vKey.EqualsOneOf(160, 162, 164))
                {
                    if (!CapturingHotkey)
                    {
                        Dispatcher.BeginInvoke((Action)(() =>
                        {
                            try
                            {
                                Inputs.Add(new(vKey));

                                RecordedKeysBox.Items.Refresh();
                            }
                            catch
                            {

                            }
                        }));
                    }
                    else if (!SpecialKeys.IsMouseButton(vKey))
                    {
                        StartKey = vKey;

                        Dispatcher.Invoke(() => StartKeyBox.Text = SpecialKeys.IsSpecialKey(vKey, out string formattedKey) ? formattedKey : ((char)vKey).ToString());
                    }
                }
                else if (vKey == StartKey)
                {
                    Dispatcher.Invoke(() => StartSendingButton.RaiseEvent(new(Button.ClickEvent)), DispatcherPriority.Render);
                }
            }
        }

        private void StartRecordButton_Click(object sender, RoutedEventArgs e)
        {
            Recording = !Recording;

            if (!Recording && Inputs[Inputs.Count - 1].VKey == SpecialKeys.VK_LMB)
            {
                Inputs.RemoveAt(Inputs.Count - 1);

                RecordedKeysBox.Items.Refresh();
            }

            StartRecordButton.Content = Recording
                ? "Stop Recording"
                : "Start Recording";
        }

        private void StartSendingButton_Click(object sender, RoutedEventArgs e)
        {
            Sending = !Sending;

            StartSendingButton.Content = Sending
                ? "Stop Sending"
                : "Start Sending";
        }

        private void InputDelayBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (!string.IsNullOrEmpty(InputDelayBox.Text))
            {
                int delay = int.Parse(InputDelayBox.Text);

                InputDelay = (DelayTypeBox?.SelectedIndex ?? 0) switch
                {
                    1 => delay * 1000,
                    2 => delay * 60000,
                    3 => delay * 3600000,
                    _ => delay
                };
            }
        }

        private void InputDelayBox_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            e.Handled = !char.IsNumber(e.Key.ToChar())
                && e.Key is not (Key.Back
                or Key.Left
                or Key.Right
                or Key.V
                or Key.A
                or Key.C
                or Key.NumPad0
                or Key.NumPad1
                or Key.NumPad2
                or Key.NumPad3
                or Key.NumPad4
                or Key.NumPad5
                or Key.NumPad6
                or Key.NumPad7
                or Key.NumPad8
                or Key.NumPad9)
                && Keyboard.Modifiers != ModifierKeys.Control;
        }

        private void InputDelayBox_LostFocus(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrEmpty(InputDelayBox.Text))
            {
                InputDelayBox.Text = "0";
            }
        }

        private void StartRecordButton_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            e.Handled = true;
        }

        private void ClearKeysButton_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            e.Handled = true;
        }

        private void StartSendingButton_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            e.Handled = true;
        }

        private void HotkeysMenu_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            e.Handled = true;
        }

        private void StartKeyBox_MouseEnter(object sender, MouseEventArgs e)
        {
            CapturingHotkey = true;
        }

        private void StartKeyBox_MouseLeave(object sender, MouseEventArgs e)
        {
            CapturingHotkey = false;
        }

        private void AddTextButton_Click(object sender, RoutedEventArgs e)
        {
            if ((textWindow?.Handle ?? IntPtr.Zero) != IntPtr.Zero)
            {
                NativeMethods.SetForegroundWindow(textWindow.Handle);
            }
            else if (!Recording)
            {
                Thread textWindowThread = new(() =>
                {
                    textWindow = new(AddedTextEvent);

                    textWindow.Show();

                    Dispatcher.Run();
                })
                {
                    IsBackground = true,
                    Priority = ThreadPriority.BelowNormal
                };

                textWindowThread.SetApartmentState(ApartmentState.STA);

                textWindowThread.Start();
            }
        }

        private void RemoveKeyButton_Click(object sender, RoutedEventArgs e)
        {
            int selectedIndex = RecordedKeysBox.SelectedIndex;

            if (selectedIndex != -1)
            {
                Inputs.RemoveAt(selectedIndex);

                RecordedKeysBox.Items.Refresh();
            }
        }

        private void RecordedKeysMenu_Opened(object sender, RoutedEventArgs e)
        {
            if (Recording)
            {
                RecordedKeysMenu.IsOpen = false;
            }
        }

        private void RecordedKeysBox_PreviewMouseUp(object sender, MouseButtonEventArgs e)
        {
            void PerformDrag(DataGrid dataGrid)
            {
                int index = RecordedKeysBox.SelectedIndex;

                int _index = Inputs.IndexOf(dataGrid.GetLastSelectedItem<InputData>());

                if (index >= 0 && _index != index)
                {
                    Inputs.Swap(index, _index);

                    RecordedKeysBox.Items.Refresh();

                    RecordedKeysBox.SelectedIndex = _index;
                }
            }

            if (!Recording && RecordedKeysBox.SelectedItems.Count > 1)
            {
                PerformDrag(RecordedKeysBox);
            }

            RecordedKeysBox.Focus();
        }

        private void MainWin_Closing(object sender, CancelEventArgs e)
        {
            running = false;
        }

        private void DelayTypeBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            InputDelay = (DelayTypeBox?.SelectedIndex ?? 0) switch
            {
                1 => InputDelay * 1000,
                2 => InputDelay * 60000,
                3 => InputDelay * 3600000,
                _ => InputDelay
            };
        }
    }
}