using System.Runtime.InteropServices;
using System.Text;

namespace SunloginHelper.Services;

internal static class NativeMethods
{
    private const int SW_RESTORE = 9;
    private const int GWL_EXSTYLE = -20;
    private const long WS_EX_TOPMOST = 0x00000008L;
    private const uint MOUSEEVENTF_LEFTDOWN = 0x0002;
    private const uint MOUSEEVENTF_LEFTUP = 0x0004;
    private const uint KEYEVENTF_KEYUP = 0x0002;
    private const uint KEYEVENTF_UNICODE = 0x0004;
    private const uint INPUT_KEYBOARD = 1;
    private const ushort VK_CONTROL = 0x11;
    private const ushort VK_A = 0x41;
    private const ushort VK_BACK = 0x08;
    private const ushort VK_END = 0x23;
    private const uint GW_HWNDPREV = 0x0003;
    private const uint SWP_NOSIZE = 0x0001;
    private const uint SWP_NOMOVE = 0x0002;
    private const uint SWP_NOACTIVATE = 0x0010;
    private const uint SWP_SHOWWINDOW = 0x0040;

    private static readonly IntPtr HwndTopmost = new(-1);
    private static readonly IntPtr HwndNotopmost = new(-2);
    private static readonly IntPtr PerMonitorAwareV2 = new(-4);

    [StructLayout(LayoutKind.Sequential)]
    internal struct RECT
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct POINT
    {
        public int X;
        public int Y;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct KEYBDINPUT
    {
        public ushort wVk;
        public ushort wScan;
        public uint dwFlags;
        public uint time;
        public UIntPtr dwExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MOUSEINPUT
    {
        public int dx;
        public int dy;
        public uint mouseData;
        public uint dwFlags;
        public uint time;
        public UIntPtr dwExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct HARDWAREINPUT
    {
        public uint uMsg;
        public ushort wParamL;
        public ushort wParamH;
    }

    [StructLayout(LayoutKind.Explicit)]
    private struct InputUnion
    {
        [FieldOffset(0)] public MOUSEINPUT mi;
        [FieldOffset(0)] public KEYBDINPUT ki;
        [FieldOffset(0)] public HARDWAREINPUT hi;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct INPUT
    {
        public uint type;
        public InputUnion U;
    }

    private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

    internal delegate void WinEventProc(
        IntPtr hWinEventHook,
        uint eventType,
        IntPtr hWnd,
        int idObject,
        int idChild,
        uint dwEventThread,
        uint dwmsEventTime);

    internal const int OBJID_WINDOW = 0;

    [DllImport("user32.dll")]
    private static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);

    [DllImport("user32.dll")]
    internal static extern IntPtr SetWinEventHook(
        uint eventMin,
        uint eventMax,
        IntPtr hmodWinEventProc,
        WinEventProc lpfnWinEventProc,
        uint idProcess,
        uint idThread,
        uint dwflags);

    [DllImport("user32.dll")]
    internal static extern bool UnhookWinEvent(IntPtr hWinEventHook);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetWindowText(IntPtr hWnd, StringBuilder text, int maxCount);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetClassName(IntPtr hWnd, StringBuilder text, int maxCount);

    [DllImport("user32.dll")]
    private static extern bool GetWindowRect(IntPtr hWnd, out RECT rect);

    [DllImport("user32.dll")]
    private static extern bool IsWindow(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern IntPtr GetWindow(IntPtr hWnd, uint uCmd);

    [DllImport("user32.dll")]
    private static extern bool IsWindowVisible(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern bool IsIconic(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint processId);

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr hWnd, IntPtr processId);

    [DllImport("kernel32.dll")]
    private static extern uint GetCurrentThreadId();

    [DllImport("user32.dll")]
    private static extern bool AttachThreadInput(uint idAttach, uint idAttachTo, bool fAttach);

    [DllImport("user32.dll")]
    private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

    [DllImport("user32.dll")]
    private static extern bool BringWindowToTop(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    private static extern void keybd_event(byte bVk, byte bScan, uint dwFlags, UIntPtr dwExtraInfo);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);

    [DllImport("user32.dll")]
    private static extern UIntPtr GetMessageExtraInfo();

    [DllImport("user32.dll")]
    private static extern uint MapVirtualKey(uint uCode, uint uMapType);

    [DllImport("user32.dll")]
    private static extern void mouse_event(uint dwFlags, uint dx, uint dy, uint dwData, UIntPtr dwExtraInfo);

    [DllImport("user32.dll")]
    private static extern bool SetCursorPos(int x, int y);

    [DllImport("user32.dll")]
    private static extern bool GetCursorPos(out POINT point);

    [DllImport("user32.dll")]
    private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int x, int y, int cx, int cy, uint flags);

    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")]
    private static extern IntPtr GetWindowLongPtr64(IntPtr hWnd, int nIndex);

    [DllImport("user32.dll", EntryPoint = "GetWindowLongW")]
    private static extern int GetWindowLong32(IntPtr hWnd, int nIndex);

    [DllImport("user32.dll")]
    private static extern uint GetDpiForWindow(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern bool SetProcessDpiAwarenessContext(IntPtr context);

    public static void SetDpiAwareness()
    {
        try
        {
            SetProcessDpiAwarenessContext(PerMonitorAwareV2);
        }
        catch (DllNotFoundException)
        {
            // 旧版 Windows 不支持 Per-Monitor V2，使用 WPF 默认 DPI 处理。
        }
        catch (EntryPointNotFoundException)
        {
            // 同上。
        }
    }

    public static void EnumTopWindows(Action<IntPtr> action)
    {
        EnumWindows((hWnd, _) =>
        {
            action(hWnd);
            return true;
        }, IntPtr.Zero);
    }

    public static uint GetProcessId(IntPtr hWnd)
    {
        GetWindowThreadProcessId(hWnd, out uint pid);
        return pid;
    }

    public static string GetWindowText(IntPtr hWnd)
    {
        var sb = new StringBuilder(512);
        GetWindowText(hWnd, sb, sb.Capacity);
        return sb.ToString();
    }

    public static string GetClassName(IntPtr hWnd)
    {
        var sb = new StringBuilder(256);
        GetClassName(hWnd, sb, sb.Capacity);
        return sb.ToString();
    }

    public static RECT GetRect(IntPtr hWnd)
    {
        GetWindowRect(hWnd, out var rect);
        return rect;
    }

    public static bool IsVisible(IntPtr hWnd) => IsWindowVisible(hWnd);

    public static bool IsWindowAlive(IntPtr hWnd) => hWnd != IntPtr.Zero && IsWindow(hWnd);

    public static bool IsMinimized(IntPtr hWnd) => IsIconic(hWnd);

    public static uint GetDpi(IntPtr hWnd)
    {
        var dpi = GetDpiForWindow(hWnd);
        return dpi == 0 ? 96 : dpi;
    }

    public static bool IsTopmost(IntPtr hWnd)
    {
        var style = IntPtr.Size == 8
            ? GetWindowLongPtr64(hWnd, GWL_EXSTYLE).ToInt64()
            : GetWindowLong32(hWnd, GWL_EXSTYLE);
        return (style & WS_EX_TOPMOST) != 0;
    }

    public static void SetTopmost(IntPtr hWnd, bool topmost)
    {
        SetWindowPos(hWnd, topmost ? HwndTopmost : HwndNotopmost, 0, 0, 0, 0,
            SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE);
    }

    public static bool IsForeground(IntPtr hWnd) => GetForegroundWindow() == hWnd;

    public static bool IsProcessForeground(uint pid) =>
        pid != 0 && GetProcessId(GetForegroundWindow()) == pid;

    public static bool IsWindowAbove(IntPtr candidate, IntPtr reference)
    {
        if (candidate == IntPtr.Zero || reference == IntPtr.Zero)
            return false;

        var current = GetWindow(reference, GW_HWNDPREV);
        while (current != IntPtr.Zero)
        {
            if (current == candidate)
                return true;
            current = GetWindow(current, GW_HWNDPREV);
        }
        return false;
    }

    public static void BringToTop(IntPtr hWnd)
    {
        if (hWnd == IntPtr.Zero || !IsWindowVisible(hWnd))
            return;

        var flags = SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE | SWP_SHOWWINDOW;
        var topmost = IsTopmost(hWnd);
        SetWindowPos(hWnd, HwndTopmost, 0, 0, 0, 0, flags);
        SetWindowPos(hWnd, topmost ? HwndTopmost : HwndNotopmost, 0, 0, 0, 0, flags);
    }

    public static void ForceForeground(IntPtr hWnd)
    {
        if (hWnd == IntPtr.Zero || !IsWindowVisible(hWnd))
            return;

        var currentThread = GetCurrentThreadId();
        var foregroundThread = GetWindowThreadProcessId(GetForegroundWindow(), IntPtr.Zero);
        var targetThread = GetWindowThreadProcessId(hWnd, IntPtr.Zero);
        var attached = false;

        try
        {
            if (foregroundThread != 0 && foregroundThread != currentThread)
                attached |= AttachThreadInput(currentThread, foregroundThread, true);
            if (targetThread != 0 && targetThread != currentThread)
                attached |= AttachThreadInput(currentThread, targetThread, true);

            if (IsMinimized(hWnd))
                ShowWindow(hWnd, SW_RESTORE);
            BringWindowToTop(hWnd);
            SetForegroundWindow(hWnd);
        }
        finally
        {
            if (attached)
            {
                if (foregroundThread != 0 && foregroundThread != currentThread)
                    AttachThreadInput(currentThread, foregroundThread, false);
                if (targetThread != 0 && targetThread != currentThread)
                    AttachThreadInput(currentThread, targetThread, false);
            }
        }
    }

    public static void ClickAt(int x, int y)
    {
        SetCursorPos(x, y);
        Thread.Sleep(20);
        mouse_event(MOUSEEVENTF_LEFTDOWN, 0, 0, 0, UIntPtr.Zero);
        Thread.Sleep(15);
        mouse_event(MOUSEEVENTF_LEFTUP, 0, 0, 0, UIntPtr.Zero);
        Thread.Sleep(40);
    }

    public static POINT GetCursorPosition()
    {
        GetCursorPos(out var point);
        return point;
    }

    public static void RestoreCursor(POINT point) => SetCursorPos(point.X, point.Y);

    public static void ReplaceField(string value)
    {
        SendKey(VK_CONTROL, 0);
        SendKey(VK_A, 0);
        SendKey(VK_A, KEYEVENTF_KEYUP);
        SendKey(VK_CONTROL, KEYEVENTF_KEYUP);
        Thread.Sleep(40);

        if (string.IsNullOrEmpty(value))
        {
            SendKey(VK_BACK, 0);
            SendKey(VK_BACK, KEYEVENTF_KEYUP);
        }
        else
        {
            foreach (var c in value)
            {
                if (c is '\r' or '\n')
                    continue;
                SendUnicode(c);
                Thread.Sleep(10);
            }
        }
        SendKey(VK_END, 0);
        SendKey(VK_END, KEYEVENTF_KEYUP);
        Thread.Sleep(120);
    }

    private static void SendKey(ushort virtualKey, uint flags)
    {
        var scanCode = (byte)MapVirtualKey(virtualKey, 0);
        keybd_event((byte)virtualKey, scanCode, flags, GetMessageExtraInfo());
    }

    private static void SendUnicode(char character)
    {
        var size = Marshal.SizeOf(typeof(INPUT));
        var down = new INPUT
        {
            type = INPUT_KEYBOARD,
            U = new InputUnion
            {
                ki = new KEYBDINPUT
                {
                    wScan = character,
                    dwFlags = KEYEVENTF_UNICODE,
                    dwExtraInfo = GetMessageExtraInfo()
                }
            }
        };
        var up = new INPUT
        {
            type = INPUT_KEYBOARD,
            U = new InputUnion
            {
                ki = new KEYBDINPUT
                {
                    wScan = character,
                    dwFlags = KEYEVENTF_UNICODE | KEYEVENTF_KEYUP,
                    dwExtraInfo = GetMessageExtraInfo()
                }
            }
        };
        SendInput(2, new[] { down, up }, size);
    }
}
