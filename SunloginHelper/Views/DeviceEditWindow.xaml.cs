using System.Windows;
using System.Windows.Input;
using SunloginHelper.Models;
using MessageBox = System.Windows.MessageBox;
using MessageBoxButton = System.Windows.MessageBoxButton;
using MessageBoxImage = System.Windows.MessageBoxImage;

namespace SunloginHelper.Views;

public partial class DeviceEditWindow : Window
{
    private readonly DeviceItem _target;
    private readonly DeviceItem _edit;

    public DeviceItem Device => _target;

    public DeviceEditWindow(DeviceItem device)
    {
        InitializeComponent();
        _target = device;
        _edit = device.Clone();
        DataContext = _edit;
    }

    private void Ok_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(_edit.DeviceId))
        {
            MessageBox.Show("识别码不能为空。", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
            DeviceIdBox.Focus();
            return;
        }

        _edit.DeviceId = _edit.DeviceId.Trim();
        if (string.IsNullOrWhiteSpace(_edit.Name))
            _edit.Name = $"设备 {_edit.DeviceId}";

        _target.Name = _edit.Name;
        _target.DeviceId = _edit.DeviceId;
        _target.VerificationCode = _edit.VerificationCode.Trim();
        _target.Note = _edit.Note;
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
