using System.Windows;
using System.Windows.Interop;

namespace AutoClicker.Desktop.Windows;

public delegate void AddTextHandler(object sender, string str);

public partial class AddTextWindow : Window
{
    private readonly AddTextHandler textDelegate;

    public IntPtr Handle { get; }

    public AddTextWindow(AddTextHandler textDelegate)
    {
        InitializeComponent();

        Handle = new WindowInteropHelper(GetWindow(this)).EnsureHandle();

        this.textDelegate = textDelegate;
    }

    private void AddTextButton_Click(object sender, RoutedEventArgs e)
    {
        if (!string.IsNullOrEmpty(TxtBox.Text))
        {
            textDelegate(this, TxtBox.Text);

            Close();
        }
    }

    private void CloseWindow_Click(object sender, RoutedEventArgs e) =>
        Close();
}
