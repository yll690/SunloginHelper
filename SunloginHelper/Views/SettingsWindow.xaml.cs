using System.Windows;
using System.Windows.Input;
using SunloginHelper.Services;
using TextBox = System.Windows.Controls.TextBox;
using MessageBox = System.Windows.MessageBox;
using MessageBoxButton = System.Windows.MessageBoxButton;
using MessageBoxImage = System.Windows.MessageBoxImage;

namespace SunloginHelper.Views;

public partial class SettingsWindow : Window
{
    private readonly AppSettings _source;
    private readonly AppSettings _settings;

    public SettingsWindow(AppSettings source)
    {
        InitializeComponent();
        _source = source;
        _settings = source.Clone();
        LoadValues();
    }

    private void LoadValues()
    {
        IdXBox.Text = _settings.IdX.ToString();
        IdYBox.Text = _settings.IdY.ToString();
        CodeXBox.Text = _settings.CodeX.ToString();
        CodeYBox.Text = _settings.CodeY.ToString();
        ConnectXBox.Text = _settings.ConnectX.ToString();
        ConnectYBox.Text = _settings.ConnectY.ToString();
        NavXBox.Text = _settings.NavX.ToString();
        NavYBox.Text = _settings.NavY.ToString();
        GapBox.Text = _settings.WindowGap.ToString();
        WidthBox.Text = _settings.HelperWidth.ToString();
        AutoConnectBox.IsChecked = _settings.AutoConnect;
        ClickTabBox.IsChecked = _settings.ClickRemoteAssistTab;
        SnapBox.IsChecked = _settings.SnapEnabled;
        ImportBox.IsChecked = _settings.ImportOnStartup;
        FillMissingBox.IsChecked = _settings.FillMissingFromHistory;
        StartupBox.IsChecked = StartupManager.IsEnabled();
    }

    private static bool TryReadInt(TextBox box, out int value)
    {
        if (!int.TryParse(box.Text.Trim(), out value))
        {
            MessageBox.Show($"{box.Name} 需要填写整数。", "输入错误", MessageBoxButton.OK, MessageBoxImage.Information);
            box.Focus();
            return false;
        }
        return true;
    }

    private void Ok_Click(object sender, RoutedEventArgs e)
    {
        if (!TryReadInt(IdXBox, out var idX) ||
            !TryReadInt(IdYBox, out var idY) ||
            !TryReadInt(CodeXBox, out var codeX) ||
            !TryReadInt(CodeYBox, out var codeY) ||
            !TryReadInt(ConnectXBox, out var connectX) ||
            !TryReadInt(ConnectYBox, out var connectY) ||
            !TryReadInt(NavXBox, out var navX) ||
            !TryReadInt(NavYBox, out var navY) ||
            !TryReadInt(GapBox, out var gap) ||
            !TryReadInt(WidthBox, out var width))
            return;

        _settings.IdX = idX;
        _settings.IdY = idY;
        _settings.CodeX = codeX;
        _settings.CodeY = codeY;
        _settings.ConnectX = connectX;
        _settings.ConnectY = connectY;
        _settings.NavX = navX;
        _settings.NavY = navY;
        _settings.WindowGap = Math.Max(0, gap);
        _settings.HelperWidth = Math.Max(420, width);
        _settings.AutoConnect = AutoConnectBox.IsChecked == true;
        _settings.ClickRemoteAssistTab = ClickTabBox.IsChecked == true;
        _settings.SnapEnabled = SnapBox.IsChecked == true;
        _settings.ImportOnStartup = ImportBox.IsChecked == true;
        _settings.FillMissingFromHistory = FillMissingBox.IsChecked == true;

        _source.ApplyFrom(_settings);
        StartupManager.SetEnabled(StartupBox.IsChecked == true);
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
