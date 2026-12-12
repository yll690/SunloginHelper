using System.Windows;
using System.Windows.Input;

namespace SunloginHelper.Views;

public partial class ConfirmWindow : Window
{
    public ConfirmWindow(string message, string confirmText = "隐藏")
    {
        InitializeComponent();
        MessageText.Text = message;
        ConfirmButton.Content = confirmText;
    }

    private void Confirm_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = true;
        Close();
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }

    private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ButtonState == MouseButtonState.Pressed)
            DragMove();
    }
}
