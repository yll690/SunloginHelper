using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Threading;
using SunloginHelper.Models;
using SunloginHelper.Services;
using SunloginHelper.Views;
using WinForms = System.Windows.Forms;
using MessageBox = System.Windows.MessageBox;
using MessageBoxButton = System.Windows.MessageBoxButton;
using MessageBoxImage = System.Windows.MessageBoxImage;
using System.Windows.Media;
using Brush = System.Windows.Media.Brush;
using Brushes = System.Windows.Media.Brushes;
using Application = System.Windows.Application;

namespace SunloginHelper;

public partial class MainWindow : Window
{
    private const uint EVENT_SYSTEM_FOREGROUND = 0x0003;
    private const uint EVENT_SYSTEM_MINIMIZESTART = 0x0016;
    private const uint EVENT_SYSTEM_MINIMIZEEND = 0x0017;
    private const uint EVENT_OBJECT_CREATE = 0x8000;
    private const uint EVENT_OBJECT_DESTROY = 0x8001;
    private const uint EVENT_OBJECT_SHOW = 0x8002;
    private const uint EVENT_OBJECT_HIDE = 0x8003;
    private const uint EVENT_OBJECT_LOCATIONCHANGE = 0x800B;
    private const uint WINEVENT_OUTOFCONTEXT = 0x0000;
    private const uint WINEVENT_SKIPOWNPROCESS = 0x0002;

    private readonly AppSettings _settings = SettingsStore.Load();
    private readonly ObservableCollection<DeviceItem> _devices;
    private readonly SunWindowController _controller = new();
    private readonly SunHistoryReader _historyReader = new();
    private readonly DispatcherTimer _snapTimer;
    private readonly DispatcherTimer _historyDebounceTimer;
    private readonly List<FileSystemWatcher> _historyWatchers = new();
    private readonly object _sunStateLock = new();
    private readonly WinForms.NotifyIcon _tray;
    private readonly ICollectionView _deviceView;
    private readonly Brush _okBrush;
    private readonly Brush _warnBrush;
    private readonly Brush _idleBrush;

    private IntPtr HelperHandle => new WindowInteropHelper(this).Handle;

    private bool _connecting;
    private bool _hiddenByUser;
    private bool _exiting;
    private bool _updatingFastCode;
    private bool _importing;
    private bool _sunWasForeground;
    private string _sunStatus = "正在检测向日葵…";
    private string _actionStatus = "就绪";
    private NativeMethods.WinEventProc? _winEventProc;
    private IntPtr[] _winEventHooks = Array.Empty<IntPtr>();
    private uint _hookedPid;
    private IntPtr _hookTargetHandle;
    private Brush? _lastStatusDot;
    private bool? _lastSunTopmost;

    public MainWindow()
    {
        InitializeComponent();

        _devices = new ObservableCollection<DeviceItem>(DeviceStore.Load());
        DeviceGrid.ItemsSource = _devices;
        _deviceView = CollectionViewSource.GetDefaultView(_devices);
        _deviceView.Filter = FilterDevice;
        _deviceView.SortDescriptions.Add(
            new SortDescription(nameof(DeviceItem.LastConnectedSortKey), ListSortDirection.Descending));

        _okBrush = FindResource("OkBrush") as Brush ?? Brushes.Green;
        _warnBrush = FindResource("AccentBrush") as Brush ?? Brushes.OrangeRed;
        _idleBrush = FindResource("SubTextBrush") as Brush ?? Brushes.Gray;

        _snapTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _snapTimer.Tick += (_, _) => UpdateSnapState();

        _historyDebounceTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
        _historyDebounceTimer.Tick += (_, _) =>
        {
            _historyDebounceTimer.Stop();
            ImportHistory(showMessage: false);
        };

        _winEventProc = OnWinEvent;

        _tray = new WinForms.NotifyIcon
        {
            Icon = SystemIcons.Application,
            Text = "向日葵远程辅助",
            Visible = true
        };
        _tray.DoubleClick += (_, _) => ToggleVisibility();
        var menu = new WinForms.ContextMenuStrip();
        menu.Items.Add("显示 / 隐藏", null, (_, _) => ToggleVisibility());
        menu.Items.Add("退出", null, (_, _) => ExitApplication());
        _tray.ContextMenuStrip = menu;

        Loaded += MainWindow_Loaded;
        Activated += MainWindow_Activated;
        PreviewMouseDown += MainWindow_PreviewMouseDown;
        SizeChanged += MainWindow_SizeChanged;
        Closing += MainWindow_Closing;
        RefreshCount();
        UpdateStatus();
    }

    private void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        Width = Math.Max(420, _settings.HelperWidth);
        if (_settings.ImportOnStartup)
        {
            ImportHistory(showMessage: false);
            StartHistoryWatchers();
        }
        _snapTimer.Start();
        UpdateSnapState();
        Dispatcher.BeginInvoke(new Action(UpdateSnapState), DispatcherPriority.Loaded);
    }

    private void MainWindow_Activated(object? sender, EventArgs e) => RaiseSunWindow();

    private void MainWindow_PreviewMouseDown(object sender, MouseButtonEventArgs e) => RaiseSunWindow();

    private void RaiseSunWindow()
    {
        Dispatcher.BeginInvoke(new Action(() =>
        {
            if (_exiting || _hiddenByUser || !IsVisible)
                return;
            var sunHandle = _controller.CachedHandle;
            if (sunHandle != IntPtr.Zero && NativeMethods.IsWindowAlive(sunHandle))
                _controller.BringToTop(sunHandle);
        }), DispatcherPriority.Background);
    }

    private void RaiseHelperWindow()
    {
        Dispatcher.BeginInvoke(new Action(() =>
        {
            if (_exiting || _hiddenByUser || !IsVisible)
                return;
            // 回调执行时前台可能已切到远程会话窗口，重新确认再置前。
            var sunHandle = _controller.CachedHandle;
            if (sunHandle == IntPtr.Zero || !_controller.IsForeground(sunHandle))
                return;
            var handle = HelperHandle;
            if (handle != IntPtr.Zero && NativeMethods.IsWindowAlive(handle))
                _controller.BringToTop(handle);
        }), DispatcherPriority.Background);
    }

    private void MainWindow_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        if (!_exiting && Math.Abs(ActualWidth - _settings.HelperWidth) > 1)
            _settings.HelperWidth = (int)Math.Round(ActualWidth);
    }

    private bool FilterDevice(object obj)
    {
        if (obj is not DeviceItem device || device.IsHidden)
            return false;
        var keyword = SearchBox.Text.Trim();
        if (keyword.Length == 0)
            return true;
        return device.Name.Contains(keyword, StringComparison.OrdinalIgnoreCase)
               || device.DeviceId.Contains(keyword, StringComparison.OrdinalIgnoreCase)
               || device.VerificationCode.Contains(keyword, StringComparison.OrdinalIgnoreCase)
               || device.Note.Contains(keyword, StringComparison.OrdinalIgnoreCase);
    }

    private void UpdateSnapState()
    {
        var hWnd = _controller.FindMainWindow();
        if (hWnd == IntPtr.Zero)
        {
            _sunWasForeground = false;
            _lastSunTopmost = null;
            SetStatusDot(_idleBrush);
            SetSunStatus("向日葵窗口已关闭，辅助窗口已隐藏");
            if (!_hiddenByUser)
                Hide();
            lock (_sunStateLock)
                _hookTargetHandle = IntPtr.Zero;
            EnsureWinEventHook();
            return;
        }

        lock (_sunStateLock)
            _hookTargetHandle = hWnd;
        EnsureWinEventHook();

        var info = _controller.GetInfo(hWnd);
        if (info.IsMinimized || !info.IsVisible)
        {
            _sunWasForeground = false;
            _lastSunTopmost = null;
            SetStatusDot(_warnBrush);
            SetSunStatus("向日葵已最小化，辅助窗口已隐藏");
            if (!_hiddenByUser)
                Hide();
            return;
        }

        SetStatusDot(_okBrush);
        SetSunStatus(_settings.SnapEnabled ? "向日葵运行中 · 已吸附" : "向日葵运行中 · 未开启吸附");

        var sunForeground = _controller.IsForeground(hWnd);
        var sunForegroundChanged = sunForeground && !_sunWasForeground;
        _sunWasForeground = sunForeground;

        if (_hiddenByUser)
            return;
        if (!IsVisible)
            Show();
        if (sunForegroundChanged ||
            (sunForeground && IsVisible && !NativeMethods.IsWindowAbove(HelperHandle, hWnd)))
            RaiseHelperWindow();
        if (!_settings.SnapEnabled || !IsLoaded)
            return;

        var rect = SunWindowController.ToDips(info.Rect, info.Dpi);
        var work = SystemParameters.WorkArea;
        var width = Math.Max(420, ActualWidth);
        var height = Math.Max(420, Math.Min(rect.Height, work.Height));

        if (Math.Abs(Height - height) > 1)
            Height = height;

        var left = rect.Right + _settings.WindowGap;
        if (left + width > work.Right)
            left = rect.Left - width - _settings.WindowGap;
        left = Math.Max(work.Left, Math.Min(left, work.Right - width));

        var top = Math.Max(work.Top, Math.Min(rect.Top, work.Bottom - height));
        if (Math.Abs(Left - left) > 1 || Math.Abs(Top - top) > 1)
        {
            Left = left;
            Top = top;
        }

        if (_lastSunTopmost != info.IsTopmost)
        {
            _controller.SetTopmost(HelperHandle, info.IsTopmost);
            _lastSunTopmost = info.IsTopmost;
        }
    }

    private void EnsureWinEventHook()
    {
        uint pid;
        lock (_sunStateLock)
            pid = _controller.CachedPid;
        if (pid == _hookedPid && _winEventHooks.Length > 0 && _winEventHooks[0] != IntPtr.Zero)
            return;
        InstallWinEventHook(pid);
    }

    private void InstallWinEventHook(uint pid)
    {
        UninstallWinEventHook();
        lock (_sunStateLock)
            _hookedPid = pid;
        if (pid == 0 || _winEventProc is null)
            return;

        var flags = WINEVENT_OUTOFCONTEXT | WINEVENT_SKIPOWNPROCESS;
        _winEventHooks = new[]
        {
            NativeMethods.SetWinEventHook(EVENT_SYSTEM_FOREGROUND, EVENT_SYSTEM_MINIMIZEEND,
                IntPtr.Zero, _winEventProc, pid, 0, flags),
            NativeMethods.SetWinEventHook(EVENT_OBJECT_CREATE, EVENT_OBJECT_HIDE,
                IntPtr.Zero, _winEventProc, pid, 0, flags),
            NativeMethods.SetWinEventHook(EVENT_OBJECT_LOCATIONCHANGE, EVENT_OBJECT_LOCATIONCHANGE,
                IntPtr.Zero, _winEventProc, pid, 0, flags),
            NativeMethods.SetWinEventHook(EVENT_SYSTEM_FOREGROUND, EVENT_SYSTEM_FOREGROUND,
                IntPtr.Zero, _winEventProc, 0, 0, flags)
        };
    }

    private void UninstallWinEventHook()
    {
        foreach (var hook in _winEventHooks)
        {
            if (hook != IntPtr.Zero)
                NativeMethods.UnhookWinEvent(hook);
        }
        _winEventHooks = Array.Empty<IntPtr>();
        lock (_sunStateLock)
        {
            _hookedPid = 0;
            _hookTargetHandle = IntPtr.Zero;
        }
    }

    private void OnWinEvent(
        IntPtr hWinEventHook,
        uint eventType,
        IntPtr hWnd,
        int idObject,
        int idChild,
        uint dwEventThread,
        uint dwmsEventTime)
    {
        if (idObject != NativeMethods.OBJID_WINDOW || hWnd == IntPtr.Zero)
            return;

        uint pid;
        IntPtr target;
        lock (_sunStateLock)
        {
            pid = _hookedPid;
            target = _hookTargetHandle;
        }
        if (pid == 0)
            return;

        var eventPid = NativeMethods.GetProcessId(hWnd);
        if (eventPid != pid && hWnd != target)
            return;
        if (hWnd != target && !SunWindowController.IsMainWindowTitle(NativeMethods.GetWindowText(hWnd)))
            return;

        var invalidate = eventType == EVENT_OBJECT_DESTROY && hWnd == target;
        Dispatcher.BeginInvoke(new Action(() =>
        {
            if (_exiting)
                return;
            if (invalidate)
                _controller.InvalidateCache();
            UpdateSnapState();
        }));
    }

    private void ConnectSelectedAsync()
    {
        if (DeviceGrid.SelectedItem is DeviceItem device)
            _ = ConnectDeviceAsync(device);
    }

    private async Task ConnectDeviceAsync(DeviceItem device, bool forceConnect = false)
    {
        if (_connecting)
            return;
        if (string.IsNullOrWhiteSpace(device.DeviceId))
        {
            MessageBox.Show("请先填写识别码。", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var hWnd = _controller.FindMainWindow();
        if (hWnd == IntPtr.Zero)
        {
            MessageBox.Show("未检测到向日葵主窗口，请先启动向日葵客户端。", "无法连接",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        _connecting = true;
        try
        {
            SetActionStatus($"正在连接 {device.Name}…");
            var info = _controller.GetInfo(hWnd);
            var outcome = await _controller.FillAndConnectAsync(hWnd, info.Rect, device, _settings, forceConnect);
            if (outcome == ConnectOutcome.Connected)
            {
                device.LastConnectedAt = DateTime.Now;
                DeviceStore.Save(_devices);
                _deviceView.Refresh();
            }
            SetActionStatus(outcome switch
            {
                ConnectOutcome.Connected => $"已填入并点击连接：{device.DeviceId}",
                ConnectOutcome.SkippedNoCode => $"已填入识别码，验证码为空未连接：{device.DeviceId}",
                _ => $"已填入：{device.DeviceId}（未开启自动连接）"
            });
        }
        catch (Exception ex)
        {
            SetActionStatus("连接失败");
            try
            {
                File.AppendAllText(AppPaths.ErrorLog, $"{DateTime.Now:o}\n{ex}\n\n");
            }
            catch (Exception)
            {
                // 日志写入失败时仍提示用户。
            }
            MessageBox.Show(ex.Message, "连接失败", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            _connecting = false;
        }
    }

    private void ImportHistory(bool showMessage)
    {
        if (_importing)
            return;
        _importing = true;
        try
        {
            var items = _historyReader.Read();
            var changed = DeviceStore.MergeHistory(_devices, items, _settings.FillMissingFromHistory);
            if (changed > 0)
            {
                DeviceStore.Save(_devices);
                _deviceView.Refresh();
                RefreshCount();
            }

            if (showMessage)
            {
                SetActionStatus(items.Count == 0
                    ? "未读取到向日葵历史记录"
                    : $"读取 {items.Count} 条历史，更新 {changed} 处");
            }
        }
        catch (Exception ex)
        {
            SetActionStatus("历史读取失败");
            if (showMessage)
                MessageBox.Show(ex.Message, "读取历史失败", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            _importing = false;
        }
    }

    private void StartHistoryWatchers()
    {
        if (_historyWatchers.Count > 0)
            return;

        var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        AddHistoryWatcher(Path.Combine(appData, "Oray", "AweSun", "accounts"), "*", includeSubdirectories: true);
        AddHistoryWatcher(Path.Combine(appData, "Oray", "AweSun", "log"), "shell*.log", includeSubdirectories: false);
        AddHistoryWatcher(Path.Combine(appData, "Oray", "AweSunRemote"), "config.ini", includeSubdirectories: false);
    }

    private void AddHistoryWatcher(string path, string filter, bool includeSubdirectories)
    {
        if (!Directory.Exists(path))
            return;

        try
        {
            var watcher = new FileSystemWatcher(path, filter)
            {
                IncludeSubdirectories = includeSubdirectories,
                NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.FileName |
                               NotifyFilters.DirectoryName | NotifyFilters.Size,
                InternalBufferSize = 64 * 1024
            };
            watcher.Changed += OnHistoryFileChanged;
            watcher.Created += OnHistoryFileChanged;
            watcher.Deleted += OnHistoryFileChanged;
            watcher.Renamed += OnHistoryFileChanged;
            watcher.Error += OnHistoryWatcherError;
            watcher.EnableRaisingEvents = true;
            _historyWatchers.Add(watcher);
        }
        catch (Exception)
        {
            // 目录不可监控时忽略，历史数据仍可在启动时读取。
        }
    }

    private void OnHistoryWatcherError(object sender, ErrorEventArgs e)
    {
        Dispatcher.BeginInvoke(new Action(() =>
        {
            StopHistoryWatchers();
            StartHistoryWatchers();
        }));
    }

    private void OnHistoryFileChanged(object sender, FileSystemEventArgs e)
    {
        if (_exiting)
            return;
        Dispatcher.BeginInvoke(new Action(() =>
        {
            if (_exiting)
                return;
            _historyDebounceTimer.Stop();
            _historyDebounceTimer.Start();
        }));
    }

    private void StopHistoryWatchers()
    {
        foreach (var watcher in _historyWatchers)
        {
            watcher.EnableRaisingEvents = false;
            watcher.Dispose();
        }
        _historyWatchers.Clear();
        _historyDebounceTimer.Stop();
    }

    private void RefreshCount() => CountText.Text = $"{_devices.Count} 台设备";

    private void SetSunStatus(string text)
    {
        if (_sunStatus == text)
            return;
        _sunStatus = text;
        UpdateStatus();
    }

    private void SetActionStatus(string text)
    {
        if (_actionStatus == text)
            return;
        _actionStatus = text;
        UpdateStatus();
    }

    private void UpdateStatus()
    {
        var text = $"{_sunStatus} · {_actionStatus}";
        if (StatusText.Text != text)
            StatusText.Text = text;
    }

    private void SetStatusDot(Brush brush)
    {
        if (ReferenceEquals(_lastStatusDot, brush))
            return;
        _lastStatusDot = brush;
        StatusDot.Fill = brush;
    }

    private void ToggleVisibility()
    {
        if (IsVisible)
        {
            Hide();
            _hiddenByUser = true;
        }
        else
        {
            _hiddenByUser = false;
            Show();
            Activate();
            UpdateSnapState();
        }
    }

    private void ExitApplication()
    {
        if (_exiting)
            return;
        _exiting = true;

        _snapTimer.Stop();
        StopHistoryWatchers();
        UninstallWinEventHook();
        DeviceStore.Save(_devices);
        SettingsStore.Save(_settings);
        _tray.Visible = false;
        _tray.Dispose();
        Application.Current.Shutdown();
    }

    private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ButtonState == MouseButtonState.Pressed && !_settings.SnapEnabled)
            DragMove();
    }

    private void BtnMinimize_Click(object sender, RoutedEventArgs e)
    {
        Hide();
        _hiddenByUser = true;
    }

    private void BtnClose_Click(object sender, RoutedEventArgs e) => ExitApplication();

    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e) => _deviceView.Refresh();

    private void Add_Click(object sender, RoutedEventArgs e)
    {
        var device = new DeviceItem();
        var dialog = new DeviceEditWindow(device) { Owner = this };
        if (dialog.ShowDialog() != true)
            return;
        if (_devices.Any(d => d.DeviceId == device.DeviceId))
        {
            MessageBox.Show("该识别码已存在。", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }
        _devices.Add(device);
        DeviceStore.Save(_devices);
        _deviceView.Refresh();
        RefreshCount();
        SetActionStatus($"已添加 {device.Name}");
    }

    private void Edit_Click(object sender, RoutedEventArgs e)
    {
        if (DeviceGrid.SelectedItem is not DeviceItem device)
        {
            MessageBox.Show("请先选择一台设备。", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var originalId = device.DeviceId;
        var dialog = new DeviceEditWindow(device) { Owner = this };
        if (dialog.ShowDialog() != true)
            return;
        if (device.DeviceId != originalId && _devices.Any(d => d.DeviceId == device.DeviceId))
        {
            MessageBox.Show("该识别码已存在。", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
            device.DeviceId = originalId;
            return;
        }
        DeviceStore.Save(_devices);
        _deviceView.Refresh();
        SetActionStatus($"已更新 {device.Name}");
    }

    private void Hide_Click(object sender, RoutedEventArgs e)
    {
        if (DeviceGrid.SelectedItem is not DeviceItem device)
        {
            MessageBox.Show("请先选择一台设备。", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var label = string.IsNullOrWhiteSpace(device.Name) ? device.DeviceId : device.Name;
        var dialog = new ConfirmWindow(
            $"确定隐藏设备“{label}”（{device.DeviceId}）吗？\n下次远控时间变化后会自动重新显示。")
        {
            Owner = this
        };
        if (dialog.ShowDialog() != true)
            return;

        device.IsHidden = true;
        DeviceStore.Save(_devices);
        _deviceView.Refresh();
        RefreshCount();
        SetActionStatus($"已隐藏 {label}");
    }

    private void FastCodeBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (_updatingFastCode)
            return;

        var box = (System.Windows.Controls.TextBox)sender;
        var text = box.Text;
        var cleaned = string.Concat(text.Where(c => !char.IsWhiteSpace(c)));
        if (cleaned == text)
            return;

        var caret = box.CaretIndex;
        var removedBeforeCaret = text.Take(caret).Count(char.IsWhiteSpace);
        _updatingFastCode = true;
        box.Text = cleaned;
        box.CaretIndex = Math.Max(0, caret - removedBeforeCaret);
        _updatingFastCode = false;
    }

    private async void ManualInput_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key != Key.Enter)
            return;
        e.Handled = true;
        await ConnectFromInputsAsync();
    }

    private void DeviceGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (DeviceGrid.SelectedItem is not DeviceItem device)
            return;
        SetInputFields(device.DeviceId, device.VerificationCode);
    }

    private void SetInputFields(string deviceId, string code)
    {
        FastCodeBox.Text = deviceId ?? string.Empty;
        VerifyCodeBox.Text = code ?? string.Empty;
    }

    private async void ConnectTyped_Click(object sender, RoutedEventArgs e)
    {
        await ConnectFromInputsAsync();
    }

    private async Task ConnectFromInputsAsync()
    {
        if (_connecting)
            return;

        var deviceId = FastCodeBox.Text.Trim();
        var code = VerifyCodeBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(deviceId))
        {
            MessageBox.Show("请先填写识别码。", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
            FastCodeBox.Focus();
            return;
        }

        var device = UpsertTypedDevice(deviceId, code, forceCreate: true);
        if (device is null)
            return;
        DeviceStore.Save(_devices);
        _deviceView.Refresh();
        RefreshCount();

        await ConnectDeviceAsync(device, forceConnect: true);
    }

    private DeviceItem? UpsertTypedDevice(string deviceId, string code, bool forceCreate = false)
    {
        var existing = _devices.FirstOrDefault(d => d.DeviceId == deviceId);
        if (existing is not null)
        {
            if (existing.VerificationCode != code)
            {
                existing.VerificationCode = code;
                if (existing.Source == "向日葵历史")
                    existing.Source = "手动+历史";
            }
            return existing;
        }

        if (!forceCreate && (deviceId.Length < 6 || string.IsNullOrWhiteSpace(code)))
            return null;

        var device = new DeviceItem
        {
            Name = $"设备 {deviceId}",
            DeviceId = deviceId,
            VerificationCode = code,
            Source = "手动"
        };
        _devices.Add(device);
        return device;
    }

    private void Settings_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new SettingsWindow(_settings) { Owner = this };
        if (dialog.ShowDialog() == true)
        {
            SettingsStore.Save(_settings);
            Width = Math.Max(420, _settings.HelperWidth);
            if (_settings.ImportOnStartup)
            {
                ImportHistory(showMessage: false);
                StartHistoryWatchers();
            }
            else
            {
                StopHistoryWatchers();
            }
            SetActionStatus("设置已保存");
        }
    }

    private void DeviceGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (DeviceGrid.SelectedItem is DeviceItem)
            ConnectSelectedAsync();
    }

    private void DeviceGrid_ContextMenuOpening(object sender, ContextMenuEventArgs e)
    {
        var element = e.OriginalSource as DependencyObject;
        while (element is not null && element is not DataGridRow)
            element = VisualTreeHelper.GetParent(element);

        if (element is DataGridRow row)
        {
            row.IsSelected = true;
            DeviceGrid.SelectedItem = row.Item;
        }
        else
        {
            e.Handled = true;
        }
    }

    private void MainWindow_Closing(object? sender, CancelEventArgs e)
    {
        e.Cancel = true;
        ExitApplication();
    }
}
