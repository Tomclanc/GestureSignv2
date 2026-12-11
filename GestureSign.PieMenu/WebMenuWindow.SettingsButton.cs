using System.Drawing;
using System.Runtime.InteropServices;

namespace GestureSign.PieMenu;

internal sealed partial class WebMenuWindow
{
    private nint _settingsWindow;
    private int _settingsButtonSize;

    // Keep the settings button at the monitor edge when the WebView has only the menu's surface.
    private bool CreateSettingsButton()
    {
        const uint layeredToolWindow = 0x00080000 | 0x00000080 | 0x08000000; // Layered, tool window, no activation.
        _settingsButtonSize = (int)Math.Round(50 * _scale);
        var margin = (int)Math.Round(10 * _scale);
        var x = _left + _width - margin - _settingsButtonSize;
        var y = _top + _height - margin - _settingsButtonSize;
        _settingsWindow = CreateWindowEx(layeredToolWindow, ClassName, "Settings", 0x80000000,
            x, y, _settingsButtonSize, _settingsButtonSize, _hwnd, 0, GetModuleHandle(null), 0);
        if (_settingsWindow == 0) return false;

        Windows.Add(_settingsWindow, this);
        if (!SetLayeredWindowAttributes(_settingsWindow, 0, 185, 2))
        {
            DestroySettingsButton();
            return false;
        }

        var corner = (int)Math.Round(20 * _scale);
        var region = CreateRoundRectRgn(0, 0, _settingsButtonSize + 1, _settingsButtonSize + 1, corner, corner);
        if (region != 0 && SetWindowRgn(_settingsWindow, region, false) == 0) DeleteObject(region);
        return true;
    }

    private void DestroySettingsButton()
    {
        if (_settingsWindow == 0) return;
        Windows.Remove(_settingsWindow);
        DestroyWindow(_settingsWindow);
        _settingsWindow = 0;
    }

    private void OpenSettings(Session session)
    {
        Close(restore: false);
        session.Settings();
    }

    private nint DispatchSettingsButton(nint hwnd, uint message, nint wp, nint lp)
    {
        switch (message)
        {
            case 0x0021: return 3; // WM_MOUSEACTIVATE / MA_NOACTIVATE
            case 0x0014: return 1; // The button paints its own background.
            case 0x000F:
                PaintSettingsButton(hwnd);
                return 0;
            case 0x0202: // WM_LBUTTONUP
                if (_shown && _session is { } session)
                    _queue.TryEnqueue(() =>
                    {
                        if (ReferenceEquals(_session, session)) OpenSettings(session);
                    });
                return 0;
            default:
                return DefWindowProc(hwnd, message, wp, lp);
        }
    }

    private unsafe void PaintSettingsButton(nint hwnd)
    {
        var dc = BeginPaint(hwnd, out var paint);
        if (dc == 0) return;
        try
        {
            var bounds = new PaintRect { Right = _settingsButtonSize, Bottom = _settingsButtonSize };
            FillRect(dc, ref bounds, GetStockObject(4)); // BLACK_BRUSH
            SetBkMode(dc, 1); // TRANSPARENT
            SetTextColor(dc, 0x00FFFFFF);
            var font = CreateFontW(-(int)Math.Round(24 * _scale), 0, 0, 0, 400,
                0, 0, 0, 1, 0, 0, 4, 0, "Segoe MDL2 Assets");
            if (font == 0) return;
            var previous = SelectObject(dc, font);
            DrawTextW(dc, "\uE713", 1, ref bounds, 0x25); // Center, vertical center, single line.
            SelectObject(dc, previous);
            DeleteObject(font);
        }
        finally { EndPaint(hwnd, ref paint); }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct PaintRect { internal int Left, Top, Right, Bottom; }

    [StructLayout(LayoutKind.Sequential)]
    private unsafe struct PaintState
    {
        internal nint DeviceContext;
        internal int Erase;
        internal PaintRect Update;
        internal int Restore, IncrementalUpdate;
        internal fixed byte Reserved[32];
    }

    [DllImport("user32.dll")] private static extern bool SetLayeredWindowAttributes(nint window, uint key, byte alpha, uint flags);
    [DllImport("user32.dll")] private static extern int SetWindowRgn(nint window, nint region, bool redraw);
    [DllImport("user32.dll")] private static extern nint BeginPaint(nint window, out PaintState paint);
    [DllImport("user32.dll")] private static extern bool EndPaint(nint window, ref PaintState paint);
    [DllImport("user32.dll")] private static extern int FillRect(nint dc, ref PaintRect bounds, nint brush);
    [DllImport("user32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern int DrawTextW(nint dc, string text, int length, ref PaintRect bounds, uint flags);
    [DllImport("gdi32.dll")] private static extern nint CreateRoundRectRgn(int left, int top, int right, int bottom, int width, int height);
    [DllImport("gdi32.dll")] private static extern nint GetStockObject(int index);
    [DllImport("gdi32.dll")] private static extern bool DeleteObject(nint handle);
    [DllImport("gdi32.dll")] private static extern nint SelectObject(nint dc, nint handle);
    [DllImport("gdi32.dll")] private static extern int SetBkMode(nint dc, int mode);
    [DllImport("gdi32.dll")] private static extern uint SetTextColor(nint dc, uint color);
    [DllImport("gdi32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern nint CreateFontW(int height, int width, int escape, int orientation, int weight,
        uint italic, uint underline, uint strikeOut, uint characterSet, uint outputPrecision,
        uint clipPrecision, uint quality, uint pitch, string face);
}
