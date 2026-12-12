using System.Globalization;
using System.Windows.Data;
using SunloginHelper.Services;
using Application = System.Windows.Application;
using StartupEventArgs = System.Windows.StartupEventArgs;

namespace SunloginHelper;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        NativeMethods.SetDpiAwareness();
        ShutdownMode = System.Windows.ShutdownMode.OnExplicitShutdown;
        base.OnStartup(e);

        MainWindow = new MainWindow();
        MainWindow.Show();
    }
}

public sealed class MaskedCodeConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        value is string text && !string.IsNullOrWhiteSpace(text) ? "******" : string.Empty;

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        System.Windows.Data.Binding.DoNothing;
}
