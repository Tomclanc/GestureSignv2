using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Threading;
using System.Windows.Forms;
using GestureSign.Common;
using GestureSign.Common.Configuration;
using GestureSign.Common.Input;
using GestureSign.Common.InterProcessCommunication;
using GestureSign.Common.Localization;
using GestureSign.Common.Log;
using GestureSign.Common.UI;
using GestureSign.Daemon.Input;
using GestureSign.Foundation.Intent;
using Microsoft.Win32;

namespace GestureSign.Daemon
{
    public class TrayManager : ILoadable, ITrayManager
    {
        private const string TrayTooltipText = "GestureSign V2";

        #region Private Variables

        private static readonly Lazy<TrayManager> _Instance = new Lazy<TrayManager>(() => new TrayManager());

        #endregion

        #region Controls Initialization

        private NotifyIcon _trayIcon;
        private TrayIconRecovery _trayIconRecovery;
        private ContextMenuStrip _trayMenu;
        private ToolStripMenuItem _disableGesturesMenuItem;
        private ToolStripMenuItem _settingsMenuItem;
        private ToolStripMenuItem _restartMenuItem;
        private ToolStripMenuItem _exitGestureSignMenuItem;
        private Icon _currentTrayIcon;
        private TouchFriendlyTrayMenu _touchTrayMenu;
        private CustomNamedPipeServer _recognitionStateServer;
        private readonly GitHubUpdateChecker _updateChecker = new GitHubUpdateChecker();
        private string _updateReleaseUrl;
        private string _loadedCultureName;
        private static DateTime _lastSettingsStartUtc = DateTime.MinValue;
        private static readonly object _settingsStartLock = new object();
        private static int _exitStarted;
        private static int _restartStarted;

        #endregion

        #region Private Methods

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool DestroyIcon(IntPtr hIcon);

        private void SetupTrayIconAndTrayMenu()
        {
            _trayIcon = new NotifyIcon();
            _trayMenu = new ContextMenuStrip();
            // This menu may never be shown. Create its handle on the UI thread now,
            // so background notification callbacks can always marshal to the message loop.
            _ = _trayMenu.Handle;
            _trayMenu.BeginInvoke(new Action(() => Logging.LogMessage("Tray notification dispatcher ready.")));
            _disableGesturesMenuItem = new ToolStripMenuItem();
            _settingsMenuItem = new ToolStripMenuItem();
            _restartMenuItem = new ToolStripMenuItem();
            _exitGestureSignMenuItem = new ToolStripMenuItem();

            _trayIcon.ContextMenuStrip = null;
            _trayIcon.Text = TrayTooltipText;
            _trayIcon.DoubleClick += (o, e) => { TrayIcon_Click(o, (MouseEventArgs)e); };
            _trayIcon.Click += (o, e) => { TrayIcon_Click(o, (MouseEventArgs)e); };
            _trayIcon.MouseUp += TrayIcon_MouseUp;
            _trayIcon.BalloonTipClicked += (o, e) => { if (_aiNotificationVisible) StartSettings("--intent-review"); else OpenPendingUpdateRelease(); };
            SetTrayIcon(TrayIconState.Normal);

            _trayMenu.Items.AddRange(new ToolStripItem[] { _disableGesturesMenuItem, new ToolStripSeparator(), _settingsMenuItem, _restartMenuItem, new ToolStripSeparator(), _exitGestureSignMenuItem });
            _trayMenu.Name = "TrayMenu";
            _trayMenu.ShowCheckMargin = false;
            _trayMenu.ShowImageMargin = false;
            _trayMenu.Padding = Padding.Empty;
            // Let the shell/WinForms native menu renderer handle DPI, font
            // rasterization and popup corners, like CC Switch's Tauri menu.
            // Custom GDI painting is intentionally used only by the optional
            // touch-friendly left-click surface.
            _trayMenu.AutoSize = true;
            _trayMenu.Font = SystemFonts.MenuFont;
            _trayMenu.Opened += (o, e) => ApplyRoundedRegion();
            _trayMenu.SizeChanged += (o, e) => ApplyRoundedRegion();

            _disableGesturesMenuItem.Checked = false;
            _disableGesturesMenuItem.Name = "DisableGesturesMenuItem";
            _disableGesturesMenuItem.Text = LocalizationProvider.Instance.GetTextValue("TrayMenu.Disable");
            _disableGesturesMenuItem.Click += (o, e) => { ToggleDisableGestures(); };

            _settingsMenuItem.Name = "Settings";
            _settingsMenuItem.Text = LocalizationProvider.Instance.GetTextValue("TrayMenu.Settings");
            _settingsMenuItem.Click += (o, e) =>
            {
                StartSettings();
            };

            _restartMenuItem.Name = "RestartGestureSign";
            _restartMenuItem.Text = LocalizationProvider.Instance.GetTextValue("TrayMenu.Restart");
            _restartMenuItem.Click += async (o, e) =>
            {
                await RestartGestureSignAsync();
            };

            _exitGestureSignMenuItem.Name = "ExitGestureSign";
            _exitGestureSignMenuItem.Text = LocalizationProvider.Instance.GetTextValue("TrayMenu.Exit");
            _exitGestureSignMenuItem.Click += async (o, e) =>
            {
                await ExitGestureSignAsync();
            };

            ApplyTrayMenuTheme();
            RebuildTouchTrayMenu();
        }

        private enum TrayIconState
        {
            Normal,
            Disabled,
            Training
        }

        private void SetTrayIcon(TrayIconState state)
        {
            Icon oldIcon = _currentTrayIcon;
            switch (state)
            {
                case TrayIconState.Disabled:
                    _currentTrayIcon = CreateStatusIcon(Color.FromArgb(220, 38, 38), true);
                    _trayIcon.Text = TrayTooltipText;
                    break;
                case TrayIconState.Training:
                    _currentTrayIcon = CreateStatusIcon(Color.FromArgb(37, 99, 235), false);
                    _trayIcon.Text = TrayTooltipText;
                    break;
                default:
                    _currentTrayIcon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
                    if (_currentTrayIcon == null)
                        _currentTrayIcon = CreateStatusIcon(Color.FromArgb(0, 120, 212), false);
                    _trayIcon.Text = TrayTooltipText;
                    break;
            }
            _trayIcon.Icon = _currentTrayIcon;

            if (oldIcon != null)
                oldIcon.Dispose();
        }

        private static Icon CreateStatusIcon(Color fillColor, bool drawStopMark)
        {
            using (Bitmap bitmap = new Bitmap(32, 32))
            using (Graphics graphics = Graphics.FromImage(bitmap))
            using (Brush fill = new SolidBrush(fillColor))
            using (Pen outline = new Pen(Color.FromArgb(245, 255, 255, 255), 3))
            using (Pen mark = new Pen(Color.White, 4))
            {
                graphics.SmoothingMode = SmoothingMode.AntiAlias;
                graphics.Clear(Color.Transparent);
                graphics.FillEllipse(fill, 3, 3, 26, 26);
                graphics.DrawEllipse(outline, 3, 3, 26, 26);

                if (drawStopMark)
                    graphics.DrawLine(mark, 11, 21, 21, 11);
                else
                    graphics.DrawString("G", SystemFonts.CaptionFont, Brushes.White, 8, 6);

                IntPtr iconHandle = bitmap.GetHicon();
                try
                {
                    using (Icon icon = Icon.FromHandle(iconHandle))
                        return (Icon)icon.Clone();
                }
                finally
                {
                    DestroyIcon(iconHandle);
                }
            }
        }

        private void ApplyRoundedRegion()
        {
            if (_trayMenu == null || _trayMenu.Width <= 0 || _trayMenu.Height <= 0)
                return;

            Region oldRegion = _trayMenu.Region;
            _trayMenu.Region = new Region(CreateRoundedRectanglePath(new Rectangle(Point.Empty, _trayMenu.Size), 8));
            if (oldRegion != null)
                oldRegion.Dispose();
        }

        private static GraphicsPath CreateRoundedRectanglePath(Rectangle bounds, int radius)
        {
            // Keep the path used for painting and the Region used for clipping
            // on the same pixel grid.  Mixing inclusive and exclusive bounds
            // causes the lower-right corner to be clipped on high-DPI screens.
            var rect = new Rectangle(
                bounds.X + 1,
                bounds.Y + 1,
                Math.Max(1, bounds.Width - 2),
                Math.Max(1, bounds.Height - 2));
            var clampedRadius = Math.Max(1, Math.Min(radius, Math.Min(rect.Width, rect.Height) / 2));
            int diameter = clampedRadius * 2;
            Rectangle arc = new Rectangle(rect.Location, new Size(diameter, diameter));
            GraphicsPath path = new GraphicsPath();

            path.AddArc(arc, 180, 90);
            arc.X = rect.Right - diameter;
            path.AddArc(arc, 270, 90);
            arc.Y = rect.Bottom - diameter;
            path.AddArc(arc, 0, 90);
            arc.X = rect.Left;
            path.AddArc(arc, 90, 90);
            path.CloseFigure();

            return path;
        }

        private void ApplyTrayMenuTheme()
        {
            if (_trayMenu == null)
                return;

            bool lightTheme = IsLightTheme();
            Color backColor = lightTheme ? Color.FromArgb(250, 250, 250) : Color.FromArgb(32, 32, 32);
            Color foreColor = lightTheme ? Color.FromArgb(24, 24, 24) : Color.FromArgb(242, 242, 242);
            Color selectedColor = lightTheme ? Color.FromArgb(232, 240, 254) : Color.FromArgb(63, 63, 63);
            Color borderColor = lightTheme ? Color.FromArgb(210, 210, 210) : Color.FromArgb(64, 64, 64);

            _trayMenu.BackColor = backColor;
            _trayMenu.ForeColor = foreColor;
            // Use the platform renderer for the native right-click menu. It
            // supplies the same DPI-aware text and popup metrics as the
            // Win32/Tauri menu used by CC Switch.
            _trayMenu.Renderer = new ToolStripSystemRenderer();

            foreach (ToolStripItem item in _trayMenu.Items)
            {
                item.BackColor = backColor;
                item.ForeColor = foreColor;
            }

            ApplyTouchTrayMenuTheme();
        }

        private void ApplyTouchTrayMenuTheme()
        {
            if (_touchTrayMenu == null || _touchTrayMenu.IsDisposed)
                return;

            bool lightTheme = IsLightTheme();
            Color backColor = lightTheme ? Color.FromArgb(250, 250, 250) : Color.FromArgb(32, 32, 32);
            Color foreColor = lightTheme ? Color.FromArgb(24, 24, 24) : Color.FromArgb(242, 242, 242);
            Color selectedColor = lightTheme ? Color.FromArgb(232, 240, 254) : Color.FromArgb(63, 63, 63);
            Color borderColor = lightTheme ? Color.FromArgb(210, 210, 210) : Color.FromArgb(64, 64, 64);
            _touchTrayMenu.ApplyTheme(backColor, foreColor, selectedColor, borderColor);
        }

        private static bool IsLightTheme()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
                {
                    object value = key == null ? null : key.GetValue("AppsUseLightTheme");
                    if (value is int)
                        return (int)value != 0;
                }
            }
            catch
            {
            }

            return true;
        }

        private sealed class ThemedToolStripRenderer : ToolStripProfessionalRenderer
        {
            private readonly Color _backColor;
            private readonly Color _foreColor;
            private readonly Color _selectedColor;
            private readonly Color _borderColor;

            public ThemedToolStripRenderer(Color backColor, Color foreColor, Color selectedColor, Color borderColor)
            {
                _backColor = backColor;
                _foreColor = foreColor;
                _selectedColor = selectedColor;
                _borderColor = borderColor;
            }

            protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
            {
                e.Graphics.Clear(_backColor);
            }

            protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
            {
                using (Pen pen = new Pen(_borderColor))
                using (GraphicsPath path = CreateRoundedRectanglePath(new Rectangle(Point.Empty, e.ToolStrip.Size), 8))
                    e.Graphics.DrawPath(pen, path);
            }

            protected override void OnRenderImageMargin(ToolStripRenderEventArgs e)
            {
            }

            protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
            {
                Rectangle bounds = new Rectangle(Point.Empty, e.Item.Size);
                using (Brush brush = new SolidBrush(e.Item.Selected ? _selectedColor : _backColor))
                    e.Graphics.FillRectangle(brush, bounds);
            }

            protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
            {
                int y = e.Item.Height / 2;
                using (Pen pen = new Pen(_borderColor))
                    e.Graphics.DrawLine(pen, 8, y, e.Item.Width - 8, y);
            }

            protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
            {
                e.TextColor = _foreColor;
                base.OnRenderItemText(e);
            }
        }

        private sealed class TouchFriendlyTrayMenu : Form
        {
            private const int WM_POINTERDOWN = 0x0246;
            private const int WM_POINTERUP = 0x0247;
            private const uint PT_TOUCH = 0x00000002;
            private const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;
            private const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;
            private const int DWMWA_SYSTEMBACKDROP_TYPE = 38;
            private const int DWMSBT_MAINWINDOW = 2;
            private const int DWMWCP_ROUND = 2;
            private const int CornerRadius = 10;
            private const int ItemHeight = 44;
            private const int MinimumMenuWidth = 228;
            private const int RowSideMargins = 16;
            private const int TextInset = 14;
            private const TextFormatFlags MenuTextFlags = TextFormatFlags.NoPadding |
                                                         TextFormatFlags.NoPrefix |
                                                         TextFormatFlags.SingleLine;
            private readonly Action _disableGestures;
            private readonly Action _openSettings;
            private readonly Func<Task> _restartGestureSign;
            private readonly Func<Task> _exitGestureSign;
            private readonly Font _menuFont;
            private readonly System.Windows.Forms.Timer _showTimer;
            private readonly Rectangle[] _itemBounds = new Rectangle[4];
            private bool _lightTheme = true;
            private Color _normalBackColor;
            private Color _selectedBackColor;
            private Color _borderColor;
            private Color _accentLineColor;
            private Color _foreColor;
            private int _hoverIndex = -1;
            private string _disableText = "";
            private string _controlPanelText = "";
            private string _restartText = "";
            private string _exitText = "";
            private bool _rightToLeft;
            private int _pressedTouchPointerId = -1;
            private int _pressedTouchItemIndex = -1;
            private Point _pendingShowLocation;
            private DateTime _ignoreDeactivateUntilUtc = DateTime.MinValue;
            private bool _openingReactivationAttempted;

            [DllImport("dwmapi.dll")]
            private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int attributeValue, int attributeSize);

            [DllImport("user32.dll")]
            private static extern bool GetPointerType(uint pointerId, out uint pointerType);

            public TouchFriendlyTrayMenu(Action disableGestures, Action openSettings, Func<Task> restartGestureSign, Func<Task> exitGestureSign)
            {
                _disableGestures = disableGestures;
                _openSettings = openSettings;
                _restartGestureSign = restartGestureSign;
                _exitGestureSign = exitGestureSign;
                _menuFont = new Font("Microsoft YaHei UI", 10f, FontStyle.Regular, GraphicsUnit.Point);
                _showTimer = new System.Windows.Forms.Timer { Interval = 120 };
                _showTimer.Tick += (o, e) =>
                {
                    _showTimer.Stop();
                    ShowPendingMenu();
                };

                FormBorderStyle = FormBorderStyle.None;
                ShowInTaskbar = false;
                StartPosition = FormStartPosition.Manual;
                TopMost = true;
                // The daemon is PerMonitorV2 aware. Do not let WinForms scale
                // this already pixel-sized popup a second time (the old Dpi
                // autoscaling made it oversized and softened the text).
                AutoScaleMode = AutoScaleMode.None;
                DoubleBuffered = true;
                Padding = new Padding(8);
                Width = MinimumMenuWidth;
                // One row per menu item, plus the same bottom margin the three-item
                // menu always had (the rounded border needs a little air below the text).
                Height = Padding.Top + 1 + ItemHeight * _itemBounds.Length + 23;
                BackColor = Color.FromArgb(245, 248, 252);
                SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
                Deactivate += TouchFriendlyTrayMenu_Deactivate;
            }

            public void UpdateItems(string disableText, string controlPanelText, string restartText, string exitText, bool rightToLeft)
            {
                _disableText = disableText;
                _controlPanelText = controlPanelText;
                _restartText = restartText;
                _exitText = exitText;
                _rightToLeft = rightToLeft;
                Invalidate();
            }

            public void ApplyTheme(Color backColor, Color foreColor, Color selectedColor, Color borderColor)
            {
                _lightTheme = IsLightTheme();
                // Keep the surface slightly translucent so the Windows 11
                // Mica backdrop can show through the menu rather than being
                // covered by an opaque GDI fill.
                _normalBackColor = _lightTheme
                    ? Color.FromArgb(205, 247, 250, 255)
                    : Color.FromArgb(218, 31, 35, 43);
                _selectedBackColor = _lightTheme
                    ? Color.FromArgb(228, 255, 255, 255)
                    : Color.FromArgb(228, 58, 64, 76);
                _borderColor = _lightTheme
                    ? Color.FromArgb(140, 126, 142, 170)
                    : Color.FromArgb(150, 91, 101, 120);
                _accentLineColor = _lightTheme
                    ? Color.FromArgb(96, 120, 137, 166)
                    : Color.FromArgb(118, 118, 130, 150);
                _foreColor = _lightTheme
                    ? Color.FromArgb(24, 24, 24)
                    : Color.FromArgb(246, 246, 246);
                // A top-level WinForms popup cannot use BackColor.Transparent
                // (it throws ArgumentException during startup). Let DWM own
                // the Mica composition and keep a real fallback color for the
                // WinForms surface itself.
                BackColor = _lightTheme
                    ? Color.FromArgb(247, 250, 255)
                    : Color.FromArgb(31, 35, 43);

                ApplyBackdrop();
                Invalidate();
            }

            public void ShowNearCursor()
            {
                PointCapture.Instance.BeginTouchScreenPassthrough();
                _pendingShowLocation = Cursor.Position;

                // NotifyIcon raises its click callback before the shell has
                // completely finished promoting the touch-up to a mouse-up.
                // Showing synchronously lets that trailing shell activation
                // immediately deactivate and hide this form. Defer the show
                // until the opening contact has fully completed.
                _showTimer.Stop();
                _showTimer.Start();
            }

            private void ShowPendingMenu()
            {
                PositionMenu();
                _ignoreDeactivateUntilUtc = DateTime.UtcNow.AddMilliseconds(500);
                _openingReactivationAttempted = false;
                if (!Visible)
                    Show();
                Activate();
                BringToFront();
                Logging.LogMessage($"Touch tray menu shown. Location={Left},{Top}");
            }

            private void PositionMenu()
            {
                var screen = Screen.FromPoint(_pendingShowLocation).WorkingArea;
                // Move to the target monitor before measuring, so the font uses
                // the same DPI for measuring and painting.
                Location = _pendingShowLocation;
                using (var graphics = CreateGraphics())
                {
                    var textWidth = new[] { _disableText, _controlPanelText, _restartText, _exitText }
                        .Max(text => TextRenderer.MeasureText(graphics, text, _menuFont, Size.Empty, MenuTextFlags).Width);
                    var preferredWidth = textWidth + Padding.Horizontal + RowSideMargins + TextInset * 2 + 1;
                    Width = Math.Min(screen.Width, Math.Max(MinimumMenuWidth, preferredWidth));
                }

                var anchorX = _rightToLeft ? _pendingShowLocation.X - Width : _pendingShowLocation.X;
                var x = Math.Max(screen.Left, Math.Min(anchorX, screen.Right - Width));
                var y = Math.Max(screen.Top, Math.Min(_pendingShowLocation.Y, screen.Bottom - Height));
                Location = new Point(x, y);
            }

            private void TouchFriendlyTrayMenu_Deactivate(object sender, EventArgs e)
            {
                // Precision-touchpad taps can briefly move activation to the
                // shell/notify-icon window while the click is being promoted
                // to mouse input. If the pointer is still over this menu, keep
                // it alive so the subsequent mouse-up can activate the item.
                var cursor = Cursor.Position;
                if (ClientRectangle.Contains(PointToClient(cursor)))
                {
                    Logging.LogMessage("Touch tray menu deactivation ignored. Reason=PointerOverMenu");
                    BeginInvoke(new Action(() =>
                    {
                        if (Visible)
                        {
                            Activate();
                            BringToFront();
                        }
                    }));
                    return;
                }

                if (DateTime.UtcNow < _ignoreDeactivateUntilUtc)
                {
                    // A final taskbar activation can still race the delayed
                    // show on slower devices. Restore focus once instead of
                    // interpreting the opening finger's release as dismissal.
                    if (!_openingReactivationAttempted)
                    {
                        _openingReactivationAttempted = true;
                        BeginInvoke(new Action(() =>
                        {
                            if (Visible)
                            {
                                Activate();
                                BringToFront();
                            }
                        }));
                    }
                    Logging.LogMessage("Touch tray menu deactivation ignored during opening grace period.");
                    return;
                }

                Logging.LogMessage("Touch tray menu hidden. Reason=Deactivate");
                Hide();
            }

            protected override void OnVisibleChanged(EventArgs e)
            {
                base.OnVisibleChanged(e);
                if (Visible)
                    PointCapture.Instance.BeginTouchScreenPassthrough();
                else
                    PointCapture.Instance.EndTouchScreenPassthrough();
            }

            protected override CreateParams CreateParams
            {
                get
                {
                    const int CS_DROPSHADOW = 0x00020000;
                    var createParams = base.CreateParams;
                    createParams.ClassStyle |= CS_DROPSHADOW;
                    return createParams;
                }
            }

            protected override void OnPaintBackground(PaintEventArgs e)
            {
                e.Graphics.Clear(BackColor);
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                base.OnPaint(e);
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                e.Graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.SystemDefault;

                var bounds = new Rectangle(0, 0, Width, Height);
                using (GraphicsPath path = CreateRoundedRectanglePath(bounds, CornerRadius))
                using (Brush fill = new SolidBrush(_normalBackColor))
                using (Pen pen = new Pen(_borderColor))
                using (Pen highlight = new Pen(Color.FromArgb(_lightTheme ? 130 : 55, Color.White)))
                {
                    e.Graphics.FillPath(fill, path);
                    e.Graphics.DrawPath(highlight, path);
                    e.Graphics.DrawPath(pen, path);
                }

                UpdateItemBounds();

                for (var index = 0; index < _itemBounds.Length; index++)
                {
                    if (index == _hoverIndex)
                    {
                        using (GraphicsPath hoverPath = CreateRoundedRectanglePath(_itemBounds[index], 8))
                        using (Brush hoverBrush = new SolidBrush(_selectedBackColor))
                            e.Graphics.FillPath(hoverBrush, hoverPath);
                    }
                }

                using (Pen separator = new Pen(Color.FromArgb(_lightTheme ? 100 : 130, _accentLineColor)))
                {
                    var left = Padding.Left + 8;
                    var right = Width - Padding.Right - 8;
                    // Grouping: enable/disable alone, then settings and restart, then exit.
                    e.Graphics.DrawLine(separator, left, _itemBounds[0].Bottom, right, _itemBounds[0].Bottom);
                    e.Graphics.DrawLine(separator, left, _itemBounds[2].Bottom, right, _itemBounds[2].Bottom);
                }

                DrawMenuText(e.Graphics, _disableText, _itemBounds[0]);
                DrawMenuText(e.Graphics, _controlPanelText, _itemBounds[1]);
                DrawMenuText(e.Graphics, _restartText, _itemBounds[2]);
                DrawMenuText(e.Graphics, _exitText, _itemBounds[3]);
            }

            protected override void OnHandleCreated(EventArgs e)
            {
                base.OnHandleCreated(e);
                PointCapture.Instance.RegisterTouchScreenPassthroughWindow(Handle);
                ApplyBackdrop();
            }

            protected override void OnHandleDestroyed(EventArgs e)
            {
                PointCapture.Instance.UnregisterTouchScreenPassthroughWindow(Handle);
                base.OnHandleDestroyed(e);
            }

            protected override void WndProc(ref Message message)
            {
                if ((message.Msg == WM_POINTERDOWN || message.Msg == WM_POINTERUP) && TryHandleTouchPointerMessage(ref message))
                    return;

                base.WndProc(ref message);
            }

            protected override void OnSizeChanged(EventArgs e)
            {
                base.OnSizeChanged(e);
                // Windows 11 already clips borderless windows to the DWM
                // rounded frame. Applying a GDI Region as well creates the
                // jagged, uneven edge visible on high-DPI displays. Keep a
                // Region only as a fallback for older Windows versions.
                if (Environment.OSVersion.Version.Build < 22000)
                {
                    Region oldRegion = Region;
                    Region = new Region(CreateRoundedRectanglePath(new Rectangle(Point.Empty, Size), CornerRadius));
                    if (oldRegion != null)
                        oldRegion.Dispose();
                }
                else if (Region != null)
                {
                    Region oldRegion = Region;
                    Region = null;
                    oldRegion.Dispose();
                }
            }

            protected override void OnMouseMove(MouseEventArgs e)
            {
                base.OnMouseMove(e);
                var hoverIndex = HitTest(e.Location);
                if (hoverIndex == _hoverIndex)
                    return;

                _hoverIndex = hoverIndex;
                Invalidate();
            }

            protected override void OnMouseDown(MouseEventArgs e)
            {
                // Explicitly reactivate on touchpad-promoted mouse clicks.
                // This avoids a transient shell activation leaving the custom
                // menu inactive even though the pointer is inside an item.
                if (ClientRectangle.Contains(e.Location))
                {
                    Activate();
                    BringToFront();
                }
                base.OnMouseDown(e);
            }

            protected override void OnMouseLeave(EventArgs e)
            {
                base.OnMouseLeave(e);
                if (_hoverIndex == -1)
                    return;

                _hoverIndex = -1;
                Invalidate();
            }

            protected override async void OnMouseUp(MouseEventArgs e)
            {
                base.OnMouseUp(e);
                if (e.Button != MouseButtons.Left)
                    return;

                var itemIndex = HitTest(e.Location);
                if (itemIndex < 0)
                    return;

                await InvokeItemAsync(itemIndex);
            }

            private bool TryHandleTouchPointerMessage(ref Message message)
            {
                var pointerId = unchecked((int)(message.WParam.ToInt64() & 0xffff));
                if (!GetPointerType((uint)pointerId, out var pointerType) || pointerType != PT_TOUCH)
                    return false;

                var packedPosition = message.LParam.ToInt64();
                var screenPoint = new Point(
                    unchecked((short)(packedPosition & 0xffff)),
                    unchecked((short)((packedPosition >> 16) & 0xffff)));
                var itemIndex = HitTest(PointToClient(screenPoint));

                if (message.Msg == WM_POINTERDOWN)
                {
                    _pressedTouchPointerId = pointerId;
                    _pressedTouchItemIndex = itemIndex;
                    _hoverIndex = itemIndex;
                    Invalidate();
                    Logging.LogMessage($"Touch tray pointer down. Pointer={pointerId}, Item={itemIndex}");
                }
                else
                {
                    var activateIndex = pointerId == _pressedTouchPointerId && itemIndex == _pressedTouchItemIndex
                        ? itemIndex
                        : -1;
                    _pressedTouchPointerId = -1;
                    _pressedTouchItemIndex = -1;
                    _hoverIndex = -1;
                    Invalidate();

                    if (activateIndex >= 0)
                    {
                        Logging.LogMessage($"Touch tray pointer up. Pointer={pointerId}, Item={activateIndex}, Action=Invoke");
                        _ = InvokeItemAsync(activateIndex);
                    }
                    else
                    {
                        Logging.LogMessage($"Touch tray pointer up. Pointer={pointerId}, Item={itemIndex}, Action=Ignore");
                    }
                }

                message.Result = IntPtr.Zero;
                return true;
            }

            private async Task InvokeItemAsync(int itemIndex)
            {
                Logging.LogMessage($"Touch tray item invoked. Item={itemIndex}");
                Hide();
                switch (itemIndex)
                {
                    case 0:
                        _disableGestures();
                        break;
                    case 1:
                        _openSettings();
                        break;
                    case 2:
                        await _restartGestureSign();
                        break;
                    case 3:
                        await _exitGestureSign();
                        break;
                }
            }

            protected override void Dispose(bool disposing)
            {
                if (disposing)
                {
                    _showTimer.Dispose();
                    _menuFont.Dispose();
                }
                base.Dispose(disposing);
            }

            private void UpdateItemBounds()
            {
                var x = Padding.Left + 4;
                var width = Width - Padding.Horizontal - RowSideMargins;
                var y = Padding.Top + 1;

                for (var index = 0; index < _itemBounds.Length; index++)
                {
                    _itemBounds[index] = new Rectangle(x, y, width, ItemHeight);
                    y += ItemHeight;
                }
            }

            private int HitTest(Point point)
            {
                UpdateItemBounds();
                for (var index = 0; index < _itemBounds.Length; index++)
                {
                    if (_itemBounds[index].Contains(point))
                        return index;
                }

                return -1;
            }

            private void DrawMenuText(Graphics graphics, string text, Rectangle bounds)
            {
                var textBounds = new Rectangle(bounds.Left + TextInset, bounds.Top, bounds.Width - TextInset * 2, bounds.Height);
                var alignment = _rightToLeft ? TextFormatFlags.Right | TextFormatFlags.RightToLeft : TextFormatFlags.Left;
                TextRenderer.DrawText(
                    graphics,
                    text ?? string.Empty,
                    _menuFont,
                    textBounds,
                    _foreColor,
                    MenuTextFlags | alignment | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            }

            private void ApplyBackdrop()
            {
                if (!IsHandleCreated || Environment.OSVersion.Version.Build < 22000)
                    return;

                try
                {
                    int darkMode = _lightTheme ? 0 : 1;
                    DwmSetWindowAttribute(Handle, DWMWA_USE_IMMERSIVE_DARK_MODE, ref darkMode, sizeof(int));

                    int cornerPreference = DWMWCP_ROUND;
                    DwmSetWindowAttribute(Handle, DWMWA_WINDOW_CORNER_PREFERENCE, ref cornerPreference, sizeof(int));

                    // Windows 11 Mica material. The menu's translucent fills
                    // above let the material remain visible while preserving
                    // readable text and hover feedback.
                    int backdrop = DWMSBT_MAINWINDOW;
                    DwmSetWindowAttribute(Handle, DWMWA_SYSTEMBACKDROP_TYPE, ref backdrop, sizeof(int));
                }
                catch
                {
                }
            }
        }

        private void TrayIcon_Click(object sender, MouseEventArgs e)
        {
            switch (e.Button)
            {
                case MouseButtons.Left:
                    if (e.Clicks == 2 && PointCapture.Instance.Mode != CaptureMode.Training)
                        StartSettings();
                    else if (e.Clicks == 1)
                        ShowTouchTrayMenu();
                    break;
                case MouseButtons.Right:
                    break;
                case MouseButtons.Middle:
                    ToggleDisableGestures();
                    break;
            }
        }

        private void TrayIcon_MouseUp(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Right)
                // Use the same touch-friendly popup for mouse and touchpad
                // right-clicks. The native menu is crisp but its hit targets
                // are too small for a precision-touchpad tap.
                ShowTouchTrayMenu();
        }

        private void ShowNativeTrayMenu()
        {
            if (_trayMenu == null || _trayMenu.IsDisposed)
                return;

            // Refresh the text immediately before showing. This also covers a
            // language change made while the daemon was already running.
            ReloadLocalizationIfNeeded();
            _trayMenu.Show(Cursor.Position);
        }

        private void ShowTouchTrayMenu()
        {
            if (_touchTrayMenu == null || _touchTrayMenu.IsDisposed)
                RebuildTouchTrayMenu();

            if (_touchTrayMenu == null)
                return;

            ReloadLocalizationIfNeeded();
            _touchTrayMenu.ShowNearCursor();
        }

        private void RebuildTouchTrayMenu()
        {
            if (_touchTrayMenu != null && !_touchTrayMenu.IsDisposed)
                _touchTrayMenu.Dispose();

            _touchTrayMenu = new TouchFriendlyTrayMenu(
                ToggleDisableGestures,
                StartSettings,
                async () => await RestartGestureSignAsync(),
                async () => await ExitGestureSignAsync());
            ApplyTouchTrayMenuTheme();
        }

        #endregion

        #region Constructors

        protected TrayManager()
        {
            PointCapture.Instance.ModeChanged += CaptureMode_Changed;
            GestureSign.CorePlugins.MouseActions.DragLock.Changed += held =>
            {
                if (_trayMenu.IsDisposed) return;
                _trayMenu.BeginInvoke(new Action(() =>
                {
                    var chinese = System.Globalization.CultureInfo.CurrentUICulture.Name.StartsWith("zh");
                    _trayIcon.Text = held ? (chinese ? "拖动已锁定 · Esc 释放" : "Drag locked - Esc to release") : "GestureSign V2";
                    if (held) _trayIcon.ShowBalloonTip(3000, "GestureSign V2", chinese ? "拖动已锁定；再次触发或按 Esc 释放。" : "Drag locked. Trigger again or press Esc to release.", ToolTipIcon.Info);
                }));
            };
            Application.ApplicationExit += Application_ApplicationExit;
            SystemEvents.UserPreferenceChanged += SystemEvents_UserPreferenceChanged;
        }

        #endregion

        #region Public Properties

        public static TrayManager Instance
        {
            get { return _Instance.Value; }
        }

        public bool TrayIconVisible
        {
            get { return _trayIcon.Visible; }
            set { _trayIcon.Visible = value; }
        }

        public void Load()
        {
            SetupTrayIconAndTrayMenu();
            _trayIconRecovery = new TrayIconRecovery(_trayIcon, _trayMenu, () => AppConfig.ShowTrayIcon);
            _trayIconRecovery.Schedule();
            _recognitionStateServer = new CustomNamedPipeServer(
                Constants.Daemon + "RecognitionState",
                IpcCommands.SynRecognitionState,
                () => PointCapture.Instance.Mode == CaptureMode.UserDisabled);
            _updateChecker.UpdateAvailable += UpdateChecker_UpdateAvailable;
            ApplyConfiguration();

            AppConfig.ConfigChanged += (o, ea) =>
            {
                ApplyConfiguration();
            };
        }

        public void ApplyConfiguration()
        {
            if (_trayIcon == null || _trayMenu.IsDisposed)
                return;

            if (_trayMenu.InvokeRequired)
            {
                _trayMenu.BeginInvoke(new Action(ApplyConfiguration));
                return;
            }

            ReloadLocalizationIfNeeded();

            if (_trayIcon.Icon == null)
                SetTrayIcon(TrayIconState.Normal);

            _trayIcon.Visible = AppConfig.ShowTrayIcon;
            DaemonDiagnostics.RecordTray(_trayIcon.Visible);
            _updateChecker.Configure();
        }

        private DateTime _lastAiToast = DateTime.MinValue;
        private DateTime _firstPendingAiVeto;
        private int _pendingAiVetoCount;
        private bool _aiNotificationVisible;
        private System.Windows.Forms.Timer _aiToastTimer;
        private NotifyIcon _aiToastIcon;
        private System.Windows.Forms.Timer _aiToastHideTimer;
        public void ShowAiVeto(string reason)
        {
            if (_trayMenu == null || _trayMenu.IsDisposed) return;
            try
            {
                _trayMenu.BeginInvoke(new Action(() =>
                {
                    if (!IntentNotificationSettings.ReadEnabled())
                    {
                        _pendingAiVetoCount = 0;
                        _aiToastTimer?.Stop();
                        return;
                    }
                    if (_pendingAiVetoCount++ == 0) _firstPendingAiVeto = DateTime.UtcNow;
                    if (_aiToastTimer == null)
                    {
                        _aiToastTimer = new System.Windows.Forms.Timer { Interval = 1000 };
                        _aiToastTimer.Tick += (_, _) => FlushAiVetoNotification();
                    }
                    _aiToastTimer.Start();
                    FlushAiVetoNotification();
                }));
            }
            catch (Exception ex) { Logging.LogException(ex); }
        }

        private void FlushAiVetoNotification()
        {
            if (!IntentNotificationSettings.ReadEnabled()) _pendingAiVetoCount = 0;
            if (_pendingAiVetoCount == 0) { _aiToastTimer?.Stop(); return; }
            var now = DateTime.UtcNow;
            if ((now - _lastAiToast).TotalSeconds < 30) return;
            int count = _pendingAiVetoCount;
            int seconds = Math.Max(1, (int)Math.Ceiling((now - _firstPendingAiVeto).TotalSeconds));
            _pendingAiVetoCount = 0;
            _aiToastTimer?.Stop();
            _lastAiToast = now;
            _aiNotificationVisible = true;
            _updateReleaseUrl = null;
            // NotifyIcon cannot deliver balloons when it is not registered with the shell.
            // A transient notification icon keeps delivery independent of ShowTrayIcon.
            if (_aiToastIcon == null)
            {
                _aiToastIcon = new NotifyIcon { Text = TrayTooltipText };
                _aiToastHideTimer = new System.Windows.Forms.Timer { Interval = 20000 };
                _aiToastHideTimer.Tick += (_, _) =>
                {
                    _aiToastHideTimer.Stop();
                    _aiToastIcon.Visible = false;
                };
                _aiToastIcon.BalloonTipShown += (_, _) => Logging.LogMessage("AI veto notification: Windows reported balloon shown.");
                _aiToastIcon.BalloonTipClosed += (_, _) =>
                {
                    Logging.LogMessage("AI veto notification: Windows reported balloon closed.");
                    _aiToastHideTimer.Stop();
                    _aiToastIcon.Visible = false;
                };
                _aiToastIcon.BalloonTipClicked += (_, _) => StartSettings("--intent-review");
            }
            _aiToastIcon.Icon = _currentTrayIcon;
            _aiToastIcon.Visible = true;
            _aiToastIcon.BalloonTipTitle = "GestureSign V2";
            _aiToastIcon.BalloonTipText = count == 1
                ? GestureSign.Foundation.Localization.IntentLocalization.Format(AppConfig.CultureName, "AI blocked one drawing gesture. Click to review or correct the decision.")
                : GestureSign.Foundation.Localization.IntentLocalization.Format(AppConfig.CultureName, "AI blocked {1} drawing gestures in the last {0} seconds. Click to review or correct the decisions.", seconds, count);
            _aiToastIcon.BalloonTipIcon = ToolTipIcon.Info;
            _aiToastIcon.ShowBalloonTip(4000);
            _aiToastHideTimer.Stop();
            _aiToastHideTimer.Start();
            System.Media.SystemSounds.Asterisk.Play();
            Logging.LogMessage($"AI veto notification submitted to Windows. Count={count}");
        }

        private void UpdateChecker_UpdateAvailable(object sender, UpdateAvailableEventArgs e)
        {
            if (_trayMenu == null || _trayMenu.IsDisposed)
                return;

            try
            {
                _trayMenu.BeginInvoke(new Action(() =>
                {
                    _aiNotificationVisible = false;
                    _updateReleaseUrl = e.ReleaseUrl;
                    _trayIcon.BalloonTipTitle = LocalizationProvider.Instance.GetTextValue("Messages.UpdateTitle");
                    _trayIcon.BalloonTipText = String.Format(
                        CultureInfo.CurrentCulture,
                        LocalizationProvider.Instance.GetTextValue("Messages.UpdateText"),
                        e.Version);
                    _trayIcon.BalloonTipIcon = ToolTipIcon.Info;
                    _trayIcon.ShowBalloonTip(10000);
                }));
            }
            catch (Exception ex)
            {
                Logging.LogException(ex);
            }
        }

        private void OpenPendingUpdateRelease()
        {
            if (String.IsNullOrWhiteSpace(_updateReleaseUrl))
                return;

            try
            {
                Process.Start(new ProcessStartInfo(_updateReleaseUrl) { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                Logging.LogException(ex);
            }
        }

        private void ReloadLocalizationIfNeeded()
        {
            string cultureName = String.IsNullOrEmpty(AppConfig.CultureName)
                ? System.Globalization.CultureInfo.CurrentUICulture.Name
                : AppConfig.CultureName;
            bool cultureChanged = !String.Equals(_loadedCultureName, cultureName, StringComparison.OrdinalIgnoreCase);
            var localization = LocalizationProvider.Instance;
            if (cultureChanged)
            {
                localization.ReloadCulture();
                if (!localization.LoadFromFile("Daemon"))
                    localization.LoadFromResource(Properties.Resources.en);
                _loadedCultureName = cultureName;
            }

            bool recognitionDisabled = PointCapture.Instance.Mode == CaptureMode.UserDisabled;
            _disableGesturesMenuItem.Text = localization.GetTextValue(
                recognitionDisabled ? "TrayMenu.Enable" : "TrayMenu.Disable");
            _settingsMenuItem.Text = localization.GetTextValue("TrayMenu.Settings");
            _restartMenuItem.Text = localization.GetTextValue("TrayMenu.Restart");
            _exitGestureSignMenuItem.Text = localization.GetTextValue("TrayMenu.Exit");

            if (_touchTrayMenu != null && !_touchTrayMenu.IsDisposed)
                _touchTrayMenu.UpdateItems(
                    _disableGesturesMenuItem.Text,
                    _settingsMenuItem.Text,
                    _restartMenuItem.Text,
                    _exitGestureSignMenuItem.Text,
                    localization.IsRightToLeft);
        }

        public static void StartSettings() => StartSettings("");

        private static void StartSettings(string arguments)
        {
            lock (_settingsStartLock)
            {
                DateTime now = DateTime.UtcNow;
                if ((now - _lastSettingsStartUtc).TotalMilliseconds < 1200)
                    return;
                _lastSettingsStartUtc = now;
            }

            string path = FindSettingsPath();
            if (File.Exists(path))
            {
                using (Process settings = new Process())
                {
                    try
                    {
                        settings.StartInfo.FileName = path;
                        settings.StartInfo.Arguments = arguments;
                        settings.StartInfo.WorkingDirectory = Path.GetDirectoryName(path);
                        settings.Start();
                    }
                    catch (Exception exception)
                    {
                        Logging.LogException(exception);
                        MessageBox.Show(exception.ToString(),
                            LocalizationProvider.Instance.GetTextValue("Messages.Error"), MessageBoxButtons.OK,
                            MessageBoxIcon.Warning);
                    }
                }
            }
            else
            {
                MessageBox.Show(string.Format(LocalizationProvider.Instance.GetTextValue("Messages.ComponentNotFoundMessage"), path),
                    LocalizationProvider.Instance.GetTextValue("Messages.Error"), MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        internal static string FindSettingsPath()
        {
            string baseDirectory = AppDomain.CurrentDomain.BaseDirectory;
            string[] candidates =
            {
                Path.Combine(baseDirectory, "GestureSignV2.WinUI.exe"),
                Path.GetFullPath(Path.Combine(baseDirectory, "..", "GestureSignV2.WinUI.exe")),
                Path.GetFullPath(Path.Combine(baseDirectory, "..", "GestureSignV2.exe")),
                Path.GetFullPath(Path.Combine(baseDirectory, "..", "GestureSign.WinUI.exe")),
                Path.Combine(baseDirectory, "GestureSign.WinUI.exe"),
                Path.Combine(baseDirectory, "GestureSign-WinUI-Preview", "GestureSign.WinUI.exe"),
                Path.GetFullPath(Path.Combine(baseDirectory, "..", "publish", "GestureSign-WinUI-Preview", "GestureSign.WinUI.exe"))
            };

            return candidates.FirstOrDefault(File.Exists) ?? candidates[0];
        }

        internal static Task ExitGestureSignAsync()
        {
            if (Interlocked.Exchange(ref _exitStarted, 1) != 0)
                return Task.CompletedTask;

            Logging.LogMessage("ExitGestureSignAsync started.");
            return ShutdownAsync(restart: false);
        }

        /// <summary>
        /// Starts another daemon that takes over once this one is gone, then shuts this one down.
        /// The settings window is left alone: it talks to whichever daemon is listening.
        /// </summary>
        internal static async Task RestartGestureSignAsync()
        {
            if (Volatile.Read(ref _exitStarted) != 0 || Interlocked.Exchange(ref _restartStarted, 1) != 0)
                return;

            Logging.LogMessage("RestartGestureSignAsync started.");

            try
            {
                string executable = Application.ExecutablePath;
                // The replacement waits for the instance mutex this process holds, so the
                // tray icon and the hooks come back without a second copy staying alive.
                Process.Start(new ProcessStartInfo
                {
                    FileName = executable,
                    Arguments = Constants.RestartArgument,
                    WorkingDirectory = Path.GetDirectoryName(executable) ?? AppDomain.CurrentDomain.BaseDirectory,
                    UseShellExecute = false
                })?.Dispose();
            }
            catch (Exception exception)
            {
                // Nothing could be started: keep this instance (and its tray icon) alive.
                Logging.LogException(exception);
                Interlocked.Exchange(ref _restartStarted, 0);
                return;
            }

            await ShutdownAsync(restart: true);
        }

        private static async Task ShutdownAsync(bool restart)
        {
            // Release the low-level mouse/keyboard hooks before any potentially
            // blocking cleanup (Kando shutdown, IPC delay, or process waits).
            // Keeping a WH_MOUSE_LL hook alive while the tray process is winding
            // down makes pointer movement pass through a busy message loop and
            // causes a noticeable cursor hitch during exit.
            try
            {
                PointCapture.Instance.Dispose();
                Logging.LogMessage("Input hooks released before exit cleanup.");
            }
            catch (Exception exception)
            {
                Logging.LogException(exception);
            }

            if (!restart)
            {
                // Process enumeration and module inspection can briefly block when
                // Kando has renderer children. Run that cleanup off the UI thread
                // so the tray window can exit with no perceptible delay.
                _ = Task.Run(() =>
                {
                    try
                    {
                        KandoLauncher.Stop();
                    }
                    catch (Exception exception)
                    {
                        Logging.LogException(exception);
                    }
                });

                try
                {
                    await NamedPipe.SendMessageAsync(IpcCommands.Exit, Constants.Settings, wait: false);
                }
                catch (Exception exception)
                {
                    Logging.LogException(exception);
                }

                await Task.Delay(25);
                CloseOtherGestureSignProcesses();
            }

            Application.DoEvents();
            Logging.LogMessage($"Shutdown calling Application.Exit. Restart={restart}");
            Application.Exit();
        }

        private static void CloseOtherGestureSignProcesses()
        {
            int currentProcessId = Process.GetCurrentProcess().Id;

            foreach (Process process in Process.GetProcesses())
            {
                using (process)
                {
                    try
                    {
                        if (process.Id == currentProcessId || !IsGestureSignProcess(process))
                            continue;

                        // Do not wait synchronously for another instance: its
                        // window can take seconds to tear down, which used to
                        // make this tray process feel slower than ordinary
                        // apps such as WeChat. Request a graceful close and
                        // fall back to an asynchronous tree kill only when the
                        // window cannot be closed.
                        if (!process.CloseMainWindow() && !process.HasExited)
                        {
                            try
                            {
                                process.Kill(entireProcessTree: true);
                            }
                            catch (MissingMethodException)
                            {
                                process.Kill();
                            }
                        }
                    }
                    catch (Exception exception)
                    {
                        Logging.LogException(exception);
                    }
                }
            }
        }

        private static bool IsGestureSignProcess(Process process)
        {
            string processName = process.ProcessName ?? string.Empty;
            if (IsGestureSignProcessName(processName))
                return true;

            try
            {
                string modulePath = process.MainModule == null ? string.Empty : process.MainModule.FileName;
                string fileName = Path.GetFileName(modulePath);
                if (IsGestureSignProcessName(fileName))
                    return true;

                string baseDirectory = AppDomain.CurrentDomain.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                string moduleDirectory = Path.GetDirectoryName(modulePath);
                return !string.IsNullOrEmpty(moduleDirectory)
                       && string.Equals(
                           moduleDirectory.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar),
                           baseDirectory,
                           StringComparison.OrdinalIgnoreCase);
            }
            catch
            {
                return false;
            }
        }

        private static bool IsGestureSignProcessName(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
                return false;

            string fileNameWithoutExtension = Path.GetFileNameWithoutExtension(name);
            return fileNameWithoutExtension.Equals("GestureSignV2", StringComparison.OrdinalIgnoreCase)
                   || fileNameWithoutExtension.StartsWith(Constants.ProductName, StringComparison.OrdinalIgnoreCase)
                   || fileNameWithoutExtension.StartsWith("GestureSign2", StringComparison.OrdinalIgnoreCase);
        }

        #endregion

        #region Events

        void Application_ApplicationExit(object sender, EventArgs e)
        {
            _trayIconRecovery?.Dispose();
            if (_trayIcon != null) _trayIcon.Visible = false;
            if (_currentTrayIcon != null) _currentTrayIcon.Dispose();
            if (_touchTrayMenu != null && !_touchTrayMenu.IsDisposed) _touchTrayMenu.Dispose();
            _recognitionStateServer?.Dispose();
            _aiToastTimer?.Dispose();
            _aiToastHideTimer?.Dispose();
            _aiToastIcon?.Dispose();
            _updateChecker.Dispose();
            SystemEvents.UserPreferenceChanged -= SystemEvents_UserPreferenceChanged;
        }

        private void SystemEvents_UserPreferenceChanged(object sender, UserPreferenceChangedEventArgs e)
        {
            if (e.Category == UserPreferenceCategory.General)
                ApplyTrayMenuTheme();
        }

        protected void CaptureMode_Changed(object sender, ModeChangedEventArgs e)
        {
            if (e.Mode == CaptureMode.UserDisabled)
            {
                _disableGesturesMenuItem.Checked = true;
                SetTrayIcon(TrayIconState.Disabled);
            }
            else
            {
                _disableGesturesMenuItem.Checked = false;
                SetTrayIcon(e.Mode == CaptureMode.Training ? TrayIconState.Training : TrayIconState.Normal);
            }

            ReloadLocalizationIfNeeded();
        }

        #endregion

        #region Public Methods

        public void ToggleDisableGestures()
        {
            PointCapture.Instance.ToggleUserDisablePointCapture();
        }

        #endregion
    }
}
