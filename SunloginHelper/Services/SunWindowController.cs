using System.Diagnostics;
using System.Windows;
using SunloginHelper.Models;

namespace SunloginHelper.Services;

internal sealed class SunWindowController
{
    internal sealed record WindowInfo(
        IntPtr Handle,
        NativeMethods.RECT Rect,
        uint Dpi,
        bool IsTopmost,
        bool IsMinimized,
        bool IsVisible);

    private uint _cachedPid;
    private IntPtr _cachedHandle;

    public uint CachedPid => _cachedPid;

    public IntPtr CachedHandle => _cachedHandle;

    public void InvalidateCache()
    {
        _cachedHandle = IntPtr.Zero;
        _cachedPid = 0;
    }

    public IntPtr FindMainWindow()
    {
        if (_cachedHandle != IntPtr.Zero &&
            NativeMethods.IsWindowAlive(_cachedHandle) &&
            NativeMethods.IsVisible(_cachedHandle) &&
            IsMainWindowTitle(NativeMethods.GetWindowText(_cachedHandle)))
        {
            var pid = NativeMethods.GetProcessId(_cachedHandle);
            if (pid != 0 && pid == _cachedPid)
                return _cachedHandle;
        }

        InvalidateCache();
        var hWnd = FindMainWindowByEnumeration();
        if (hWnd != IntPtr.Zero)
        {
            _cachedHandle = hWnd;
            _cachedPid = NativeMethods.GetProcessId(hWnd);
        }
        return hWnd;
    }

    public static bool IsMainWindowTitle(string title) =>
        title == "向日葵远程控制" ||
        title.Equals("AweSun", StringComparison.OrdinalIgnoreCase) ||
        title.Equals("AweSun Remote", StringComparison.OrdinalIgnoreCase);

    private IntPtr FindMainWindowByEnumeration()
    {
        var pids = new HashSet<uint>();
        var mainHandles = new HashSet<IntPtr>();
        try
        {
            foreach (var process in Process.GetProcessesByName("AweSun"))
            {
                pids.Add((uint)process.Id);
                var mainHandle = process.MainWindowHandle;
                if (mainHandle != IntPtr.Zero)
                    mainHandles.Add(mainHandle);
            }
        }
        catch (Exception)
        {
            return IntPtr.Zero;
        }

        if (pids.Count == 0)
            return IntPtr.Zero;

        IntPtr found = IntPtr.Zero;
        IntPtr fallback = IntPtr.Zero;
        NativeMethods.EnumTopWindows(hWnd =>
        {
            var pid = NativeMethods.GetProcessId(hWnd);
            if (!pids.Contains(pid) || !NativeMethods.IsVisible(hWnd))
                return;

            var title = NativeMethods.GetWindowText(hWnd);
            if (!IsMainWindowTitle(title))
                return;

            if (mainHandles.Contains(hWnd))
            {
                if (found == IntPtr.Zero)
                    found = hWnd;
            }
            else if (fallback == IntPtr.Zero)
            {
                fallback = hWnd;
            }
        });

        return found != IntPtr.Zero ? found : fallback;
    }

    public WindowInfo GetInfo(IntPtr hWnd) => new(
        hWnd,
        NativeMethods.GetRect(hWnd),
        NativeMethods.GetDpi(hWnd),
        NativeMethods.IsTopmost(hWnd),
        NativeMethods.IsMinimized(hWnd),
        NativeMethods.IsVisible(hWnd));

    public static Rect ToDips(NativeMethods.RECT rect, uint dpi)
    {
        var scale = 96.0 / dpi;
        return new Rect(
            rect.Left * scale,
            rect.Top * scale,
            (rect.Right - rect.Left) * scale,
            (rect.Bottom - rect.Top) * scale);
    }

    public void SetTopmost(IntPtr helperHandle, bool topmost) =>
        NativeMethods.SetTopmost(helperHandle, topmost);

    public bool IsForeground(IntPtr hWnd) => NativeMethods.IsForeground(hWnd);

    public void BringToTop(IntPtr helperHandle) => NativeMethods.BringToTop(helperHandle);

    public async Task<ConnectOutcome> FillAndConnectAsync(
        IntPtr hWnd,
        NativeMethods.RECT rect,
        DeviceItem device,
        AppSettings settings,
        bool forceConnect = false)
    {
        NativeMethods.ForceForeground(hWnd);
        await Task.Delay(80);

        var cursor = NativeMethods.GetCursorPosition();
        try
        {
            if (settings.ClickRemoteAssistTab)
            {
                NativeMethods.ClickAt(rect.Left + settings.NavX, rect.Top + settings.NavY);
                await Task.Delay(100);
            }

            NativeMethods.ClickAt(rect.Left + settings.IdX, rect.Top + settings.IdY);
            NativeMethods.ReplaceField(device.DeviceId);
            await Task.Delay(60);

            NativeMethods.ClickAt(rect.Left + settings.CodeX, rect.Top + settings.CodeY);
            NativeMethods.ReplaceField(device.VerificationCode);
            await Task.Delay(60);

            if (string.IsNullOrWhiteSpace(device.VerificationCode))
                return ConnectOutcome.SkippedNoCode;
            if (!forceConnect && !settings.AutoConnect)
                return ConnectOutcome.Filled;

            NativeMethods.ClickAt(rect.Left + settings.ConnectX, rect.Top + settings.ConnectY);
            await Task.Delay(80);
            return ConnectOutcome.Connected;
        }
        finally
        {
            NativeMethods.RestoreCursor(cursor);
        }
    }
}

internal enum ConnectOutcome
{
    Connected,
    Filled,
    SkippedNoCode
}
