using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using FormsScreen = System.Windows.Forms.Screen;
using GestureSign.Common.Configuration;
using GestureSign.Common.Input;
using GestureSign.Common.Log;
using ManagedWinapi.Windows;

namespace GestureSign.Common.Applications
{
    public class ApplicationManager : IApplicationManager, INotifyCollectionChanged
    {
        #region Private Variables

        // Create variable to hold the only allowed instance of this class
        private static ApplicationManager _instance;
        private List<IApplication> _applications;
        IEnumerable<IApplication> _recognizedApplication;
        private Timer _timer;
        private IPointCapture _pointCapture;
        private Devices BindingDevice => _pointCapture?.SourceDevice ?? Devices.None;
        private ManagedWinapi.Hooks.MouseActions BindingButton =>
            (_pointCapture as IMouseGestureCapture)?.MouseGestureButton ?? ManagedWinapi.Hooks.MouseActions.None;
        private SystemWindow _recentClashPartyWindow;
        private DateTime _recentClashPartyWindowUtc;
        private SystemWindow _lastObservedForegroundWindow;
        private const int ClashPartyTargetGraceMilliseconds = 3000;
        private static readonly string[] BrowserExecutableAliases =
        {
            "MicrosoftEdge",
            "msedge",
            "msedge.exe",
            "msedgewebview2",
            "MicrosoftEdgeCP",
            "firefox",
            "chrome",
            "iexplore"
        };

        private static readonly string[] WindowsTerminalExecutableAliases =
        {
            "WindowsTerminal",
            "WindowsTerminal.exe",
            "wt",
            "wt.exe",
            "OpenConsole",
            "OpenConsole.exe"
        };

        private static readonly string[] WeChatExecutableAliases =
        {
            "WeChat",
            "WeChat.exe",
            "WeChatAppEx",
            "WeChatAppEx.exe"
        };
        #endregion

        #region Public Instance Properties

        public SystemWindow CaptureWindow { get; private set; }
        public IEnumerable<IApplication> RecognizedApplication { get { return _recognizedApplication; } }

        public List<IApplication> Applications
        {
            get
            {
                if (LoadingTask.IsCompleted)
                    return _applications != null ? _applications : _applications = new List<IApplication>();
                else
                    return new List<IApplication>();
            }
        }

        public static ApplicationManager Instance
        {
            get { return _instance ?? (_instance = new ApplicationManager()); }
        }

        public Task LoadingTask { get; }

        #endregion

        #region Constructors

        protected ApplicationManager()
        {
            // Load applications from disk, if file couldn't be loaded, create an empty applications list
            LoadingTask = LoadApplications();
            ObserveForegroundWindow(SystemWindow.ForegroundWindow);
        }

        #endregion

        #region Events

        protected void PointCapture_CaptureStarted(object sender, PointsCapturedEventArgs e)
        {
            var pointCapture = (IPointCapture)sender;
            if (pointCapture.Mode == CaptureMode.Training) return;

            if (VersionHelper.IsWindows8OrGreater() && !VersionHelper.IsWindows10OrGreater())
            {
                IntPtr hwndCharmBar = FindWindow("NativeHWNDHost", "Charm Bar");
                var window = SystemWindow.FromPointEx(SystemWindow.DesktopWindow.Rectangle.Right - 1, 1, true, true);

                if (window != null && window.HWnd.Equals(hwndCharmBar))
                {
                    e.Cancel = false;
                    e.BlockTouchInputThreshold = 0;
                    return;
                }
            }

            CaptureWindow = ResolveCaptureWindow(pointCapture, e.FirstCapturedPoints.FirstOrDefault());
            _recognizedApplication = GetApplicationFromWindow(CaptureWindow);

            int maxThreshold = 0, maxLimitNumber = 1;

            foreach (IApplication app in _recognizedApplication)
            {
                switch (app)
                {
                    case GlobalApp a:
                        maxLimitNumber = a.LimitNumberOfFingers > maxLimitNumber ? a.LimitNumberOfFingers : maxLimitNumber;
                        if ((AppConfig.IgnoreFullScreen || AppConfig.IgnoreFullScreenVideo) && IsFullScreenWindow(CaptureWindow))
                        {
                            Logging.LogMessage($"Gesture capture rejected by application filter. Reason=FullscreenIgnored, Application={a.Name}, Contacts={e.Points.Count}");
                            e.Cancel = true;
                            return;
                        }
                        break;
                    case UserApp a:
                        maxThreshold = a.BlockTouchInputThreshold > maxThreshold ? a.BlockTouchInputThreshold : maxThreshold;
                        maxLimitNumber = a.LimitNumberOfFingers > maxLimitNumber ? a.LimitNumberOfFingers : maxLimitNumber;
                        break;
                    case IgnoredApp a:
                        if (a.IsEnabled)
                        {
                            Logging.LogMessage($"Gesture capture rejected by application filter. Reason=IgnoredApplication, Application={a.Name}, Contacts={e.Points.Count}, Window={CaptureWindow?.HWnd}");
                            e.Cancel = true;
                            return;
                        }
                        break;
                    default:
                        return;
                }
            }
            e.RequiredContactCount = maxLimitNumber;
            var requiresMoreContacts = (pointCapture.SourceDevice & Devices.TouchDevice) != 0 &&
                                       e.Points.Count < maxLimitNumber;
            if (requiresMoreContacts && pointCapture.SourceDevice == Devices.TouchScreen)
            {
                // Touchscreen HID devices commonly report "simultaneous" fingers in
                // consecutive frames. Keep the first contact provisional so its
                // complete path is available when the remaining contacts arrive.
                Logging.LogMessage($"Gesture capture waiting for additional touchscreen contacts. Contacts={e.Points.Count}, Required={maxLimitNumber}, Applications={string.Join(",", _recognizedApplication.Select(app => app.Name))}");
            }
            else
            {
                e.Cancel = requiresMoreContacts;
                if (e.Cancel)
                    Logging.LogMessage($"Gesture capture rejected by application filter. Reason=FingerLimit, Contacts={e.Points.Count}, Required={maxLimitNumber}, Applications={string.Join(",", _recognizedApplication.Select(app => app.Name))}");
            }
            e.BlockTouchInputThreshold = maxThreshold;
        }

        protected void PointCapture_BeforePointsCaptured(object sender, PointsCapturedEventArgs e)
        {
            var pointCapture = (IPointCapture)sender;
            if (pointCapture.SourceDevice == Devices.TouchPad)
            {
                // The capture target is selected when the gesture starts. A
                // protected/UWP window (for example Microsoft Defender) may
                // temporarily lose foreground while the gesture is drawn; do
                // not replace a valid captured target with the shell window on
                // every subsequent point notification.
                if (CaptureWindow == null || IsDesktopShellSurface(CaptureWindow))
                    CaptureWindow = ResolveCaptureWindow(pointCapture, e.FirstCapturedPoints.FirstOrDefault());
                _recognizedApplication = GetApplicationFromWindow(CaptureWindow);
                return;
            }

            var appsToMatch = Applications.Where(a => a is UserApp && a.MatchActivated);
            if (appsToMatch.Any())
            {
                CaptureWindow = SystemWindow.ForegroundWindow;
                string className, title, fileName;
                GetWindowInfo(CaptureWindow, out className, out title, out fileName);
                var matchedForegroundApps = FindMatchApplications(appsToMatch, className, title, fileName);

                if (matchedForegroundApps.Length != 0)
                {
                    _recognizedApplication = matchedForegroundApps;
                    return;
                }
            }

            // Derive capture window from capture point
            CaptureWindow = ResolveCaptureWindow(pointCapture, e.FirstCapturedPoints.FirstOrDefault());
            _recognizedApplication = GetApplicationFromWindow(CaptureWindow);
            if (RecognizedOnlyGlobal(_recognizedApplication))
            {
                var foregroundWindow = SystemWindow.ForegroundWindow;
                var foregroundApplications = GetApplicationFromWindow(foregroundWindow, true)
                    .Where(app => !(app is GlobalApp))
                    .ToArray();
                if (foregroundApplications.Length != 0)
                {
                    CaptureWindow = foregroundWindow;
                    _recognizedApplication = foregroundApplications;
                }
            }
        }

        #endregion

        #region Custom Events

        public event NotifyCollectionChangedEventHandler CollectionChanged;
        public static event EventHandler ApplicationSaved;
        public static event EventHandler OnLoadApplicationsCompleted;

        #endregion

        #region Public Methods

        public void Load(IPointCapture pointCapture)
        {
            _pointCapture = pointCapture;
            // Shortcut method to control singleton instantiation
            // Consume Point Capture events
            if (pointCapture != null)
            {
                pointCapture.CaptureStarted += new PointsCapturedEventHandler(PointCapture_CaptureStarted);
                pointCapture.BeforePointsCaptured += new PointsCapturedEventHandler(PointCapture_BeforePointsCaptured);
            }
        }

        public void AddApplication(IApplication application)
        {
            Applications.Add(application);
            CollectionChanged?.Invoke(this, new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Add, application));
        }

        public void AddApplicationRange(List<IApplication> applications)
        {
            Applications.AddRange(applications);
            CollectionChanged?.Invoke(this, new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Add, applications));
        }

        public void RemoveApplication(IApplication application)
        {
            Applications.Remove(application);
            CollectionChanged?.Invoke(this, new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Remove, application));
        }

        public void ReplaceApplication(IApplication oldApplication, IApplication newApplication)
        {
            Applications.Remove(oldApplication);
            Applications.Add(newApplication);
            CollectionChanged?.Invoke(this, new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Replace, newApplication, oldApplication));
        }

        public void RemoveAllApplication()
        {
            Applications.Clear();
            CollectionChanged?.Invoke(this, new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Reset));
        }

        public void RemoveIgnoredApplications(string applicationName)
        {
            Applications.RemoveAll(app => app is IgnoredApp && app.Name == applicationName);
        }

        public bool SaveApplications()
        {
            TrimActions(Applications);

            if (_timer == null)
            {
                _timer = new Timer(new TimerCallback(SaveFile), true, 200, Timeout.Infinite);
            }
            else _timer.Change(200, Timeout.Infinite);
            return true;
        }

        private void SaveFile(object state)
        {
            // Save application list
            bool flag = FileManager.SaveObject(
                 Applications, Path.Combine(AppConfig.ApplicationDataPath, Constants.ActionFileName), true);
            if (flag) { ApplicationSaved.Invoke(this, EventArgs.Empty); }

        }

        public Task LoadApplications()
        {
            Action<bool> loadCompleted =
                result =>
                {
                    if (!result)
                        if (!LoadBackup())
                            if (!LoadLegacy())
                                if (!LoadDefaults())
                                    _applications = new List<IApplication>();
                    NormalizeBuiltInApplications();
                    OnLoadApplicationsCompleted?.Invoke(this, EventArgs.Empty);
                };

            return Task.Run(() =>
            {
                // Load application list from file
                _applications =
                    FileManager.LoadObject<List<IApplication>>(
                        Path.Combine(AppConfig.ApplicationDataPath, Constants.ActionFileName), true, true);
                return _applications != null;
            }).ContinueWith(antecendent => loadCompleted(antecendent.Result));
        }

        private bool LoadDefaults()
        {
            string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Defaults", Constants.ActionFileName);

            _applications = FileManager.LoadObject<List<IApplication>>(path, false, true);
            // Ensure we got an object back
            if (_applications == null)
                return false; // No object, failed

            return true; // Success
        }

        private bool LoadBackup()
        {
            var directory = new DirectoryInfo(AppConfig.BackupPath);
            if (directory.Exists)
            {
                var actionfiles = directory.EnumerateFiles("*" + Constants.ActionExtension).OrderByDescending(f => f.LastWriteTime);
                foreach (var file in actionfiles)
                {
                    _applications = FileManager.LoadObject<List<IApplication>>(file.FullName, false, true);
                    if (_applications != null) return true;
                }
            }
            return false;
        }

        public SystemWindow GetWindowFromPoint(Point point)
        {
            // Trust native hit testing. A window rectangle can cover the desktop
            // even when the window is cloaked, click-through, or behind the shell.
            // Enumerating such rectangles here incorrectly selects IslandWindow
            // and causes ordinary desktop gestures to be rejected as fullscreen.
            return SystemWindow.FromPointEx(point.X, point.Y, true, true);
        }

        public SystemWindow GetTouchPadTarget(Point point)
        {
            var hit = GetWindowFromPoint(point);
            return SelectTouchPadTarget(hit?.TopLevelWindow ?? hit, SystemWindow.ForegroundWindow);
        }

        // Built-in two-finger triggers use the same exclusions and action lookup
        // as drawing, without overriding a rejected capture through ForceCapture.
        public List<IAction> PrepareTouchPadTipTap(SystemWindow target, string gestureName, int contactCount = 2)
        {
            if (target == null || target.HWnd == IntPtr.Zero) return new List<IAction>();
            var apps = GetApplicationFromWindow(target);
            var global = GetGlobalApplication() as GlobalApp;
            if (apps.Any(a => a is IgnoredApp && a.IsEnabled) ||
                ((AppConfig.IgnoreFullScreen || AppConfig.IgnoreFullScreenVideo) && IsFullScreenWindow(target)) ||
                apps.OfType<UserApp>().Any(a => a.LimitNumberOfFingers > contactCount) ||
                (global != null && global.LimitNumberOfFingers > contactCount))
            {
                Logging.LogMessage($"TipTap rejected by application filter. TargetHwnd={target.HWnd}");
                return new List<IAction>();
            }
            var actions = GetDefinedActionForInput(gestureName, apps, true, Devices.TouchPad, ManagedWinapi.Hooks.MouseActions.None)
                .Where(a => (a.IgnoredDevices & Devices.TouchPad) == 0).ToList();
            if (actions.Count != 0)
            {
                CaptureWindow = target;
                _recognizedApplication = apps;
            }
            return actions;
        }

        public void ObserveForegroundWindow(SystemWindow window)
        {
            if (window == null || window.HWnd == IntPtr.Zero)
                return;

            // Electron applications may hide their browser window as soon as a
            // global mouse gesture begins. Preserve the previous Clash Party HWND
            // when WinEvent reports that the foreground changed to the shell.
            if (IsDesktopShellSurface(window) && IsClashPartyWindow(_lastObservedForegroundWindow))
            {
                _recentClashPartyWindow = _lastObservedForegroundWindow;
                _recentClashPartyWindowUtc = DateTime.UtcNow;
                Logging.LogMessage($"Clash Party foreground target cached. Hwnd={_recentClashPartyWindow.HWnd}, Reason=ForegroundChangedToShell");
            }

            _lastObservedForegroundWindow = window;
        }

        private static bool IsShellHitTestSurface(SystemWindow window)
        {
            if (window == null)
                return false;

            try
            {
                var className = window.ClassName;
                return string.Equals(className, "Progman", StringComparison.OrdinalIgnoreCase) ||
                       string.Equals(className, "WorkerW", StringComparison.OrdinalIgnoreCase) ||
                       string.Equals(className, "SHELLDLL_DefView", StringComparison.OrdinalIgnoreCase) ||
                       string.Equals(className, "Shell_TrayWnd", StringComparison.OrdinalIgnoreCase) ||
                       string.Equals(className, "Shell_SecondaryTrayWnd", StringComparison.OrdinalIgnoreCase);
            }
            catch
            {
                return false;
            }
        }

        public IApplication[] GetApplicationFromWindow(SystemWindow window, bool userApplicationOnly = false)
        {
            if (Applications == null || window == null)
            {
                return new[] { GetGlobalApplication() };
            }

            string className, title, fileName;
            GetWindowInfo(window, out className, out title, out fileName);

            IApplication[] definedApplications = userApplicationOnly
                ? FindMatchApplications(Applications.Where(a => a is UserApp), className, title, fileName)
                : FindMatchApplications(Applications.Where(a => !(a is GlobalApp)), className, title, fileName);
            // Try to find any user or ignored applications that match the given system window
            // If not user or ignored application could be found, return the global application
            return definedApplications.Length != 0
                ? definedApplications
                : userApplicationOnly ? new IApplication[0] : new IApplication[] { GetGlobalApplication() };
        }

        public IEnumerable<IApplication> GetApplicationFromPoint(Point testPoint)
        {
            var systemWindow = GetWindowFromPoint(testPoint);
            return GetApplicationFromWindow(systemWindow);
        }

        public IEnumerable<IAction> GetRecognizedDefinedAction(string GestureName)
        {
            return GetDefinedAction(GestureName, _recognizedApplication, true);
        }

        public List<IAction> GetRecognizedDefinedAction(Func<IAction, bool> predicate)
        {
            if (_recognizedApplication == null)
            {
                return new List<IAction>();
            }
            var recognizedApplications = _recognizedApplication.ToList();
            var recognizedActions = recognizedApplications
                .Where(app => !(app is IgnoredApp) && !(app is GlobalApp) && app.Actions != null)
                .SelectMany(app => app.Actions)
                .Where(a => IsActionExecutable(a) && MatchesGestureHotkey(a) && MouseGestureBinding.Matches(a, BindingDevice, BindingButton) && predicate(a))
                .ToList();

            var globalActions = GetGlobalApplication()?.Actions;
            if (globalActions != null)
            {
                // Match final action lookup semantics: an application-specific action
                // overrides global only for the same gesture. Other global gestures
                // must remain available to real-time preview.
                recognizedActions.AddRange(globalActions.Where(a =>
                    IsActionExecutable(a) &&
                    MatchesGestureHotkey(a) &&
                    MouseGestureBinding.Matches(a, BindingDevice, BindingButton) &&
                    predicate(a) &&
                    !HasDefinedGestureAction(recognizedApplications, a.GestureName)));
            }

            var ignoredNames = GetIgnoredGestureNames();
            return MouseGestureBinding.Select(recognizedActions.Where(a => !ignoredNames.Contains(a.GestureName)), BindingDevice, BindingButton);
        }

        public IEnumerable<IAction> GetDefinedAction(string gestureName, IEnumerable<IApplication> application, bool useGlobal)
        {
            return GetDefinedActionForInput(gestureName, application, useGlobal, BindingDevice, BindingButton);
        }

        private IEnumerable<IAction> GetDefinedActionForInput(string gestureName, IEnumerable<IApplication> application, bool useGlobal,
            Devices device, ManagedWinapi.Hooks.MouseActions button)
        {
            if (GetIgnoredGestureNames().Contains(gestureName))
            {
                Logging.LogMessage($"Gesture ignored by gesture rule. Gesture={gestureName}");
                return Enumerable.Empty<IAction>();
            }
            if (application == null)
            {
                return Enumerable.Empty<IAction>();
            }
            // Attempt to retrieve an action on the application passed in
            var recognizedApplications = application.ToList();
            var finalAction =
                recognizedApplications.Where(app => !(app is IgnoredApp) && app.Actions != null).SelectMany(app => app.Actions.Where(a => IsActionExecutable(a) && GestureNameEquals(a.GestureName, gestureName) && MatchesGestureHotkey(a))).ToList();
            finalAction = MouseGestureBinding.Select(finalAction, device, button);
            // Rules for a different starting button must not block global fallback.
            if (finalAction.Count == 0 && useGlobal)
                finalAction = GetGlobalApplication().Actions.Where(a => IsActionExecutable(a) && GestureNameEquals(a.GestureName, gestureName) && MatchesGestureHotkey(a)).ToList();
            finalAction = MouseGestureBinding.Select(finalAction, device, button);

            Logging.LogMessage($"Gesture action lookup context. Gesture={gestureName}, Device={device}, StartButton={button}, Applications={DescribeApplications(recognizedApplications)}, Actions={finalAction.Count}");
            // Return whatever the result was
            return finalAction;
        }

        private static bool IsActionExecutable(IAction action)
        {
            return action != null &&
                   action.IsEnabled &&
                   action.Commands != null &&
                   action.Commands.Any(command => command != null && command.IsEnabled);
        }

        private bool HasDefinedGestureAction(IEnumerable<IApplication> applications, string gestureName)
        {
            return applications.Any(app =>
                !(app is IgnoredApp) &&
                !(app is GlobalApp) &&
                app.Actions != null &&
                app.Actions.Any(action => action != null &&
                                          IsActionExecutable(action) &&
                                          GestureNameEquals(action.GestureName, gestureName) &&
                                          MouseGestureBinding.Matches(action, BindingDevice, BindingButton) &&
                                          MatchesGestureHotkey(action)));
        }

        private static bool GestureNameEquals(string actionGestureName, string gestureName)
        {
            return string.Equals(actionGestureName, gestureName, StringComparison.OrdinalIgnoreCase);
        }

        private static bool MatchesGestureHotkey(IAction action)
        {
            if (action == null || action.Hotkey == null || action.Hotkey.KeyCode == 0)
                return true;

            if ((action.Hotkey.ModifierKeyCodes?.Length ?? 0) != 0 && !action.Hotkey.ModifierKeyCodes.All(IsKeyDown))
                return false;

            if (action.Hotkey.ModifierKeys != 0 && !IsModifierKeysDown(action.Hotkey.ModifierKeys))
                return false;

            return IsKeyDown(action.Hotkey.KeyCode);
        }

        private static bool IsModifierKeysDown(int modifierKeys)
        {
            return (!HasModifier(modifierKeys, 1) || IsKeyDown(18))
                && (!HasModifier(modifierKeys, 2) || IsKeyDown(17))
                && (!HasModifier(modifierKeys, 4) || IsKeyDown(16))
                && (!HasModifier(modifierKeys, 8) || IsKeyDown(91) || IsKeyDown(92));
        }

        private static bool HasModifier(int modifierKeys, int modifier)
        {
            return (modifierKeys & modifier) == modifier;
        }

        private static bool IsKeyDown(int keyCode)
        {
            return (GetAsyncKeyState(keyCode) & 0x8000) != 0;
        }

        public IApplication GetExistingUserApplication(string ApplicationName)
        {
            return Applications.FirstOrDefault(a => a is UserApp && a.Name == ApplicationName.Trim());
        }

        public bool IsGlobalAction(string ActionName)
        {
            return Applications.Exists(a => a is GlobalApp && a.Actions.Any(ac => ac.Name == ActionName.Trim()));
        }

        public bool ApplicationExists(string ApplicationName)
        {
            return Applications.Exists(a => a.Name == ApplicationName.Trim());
        }

        public IApplication[] GetAvailableUserApplications()
        {
            return Applications.Where(a => a is UserApp).OrderBy(a => a.Name).ToArray();
        }

        public IEnumerable<IgnoredApp> GetIgnoredApplications()
        {
            return Applications.Where(a => a is IgnoredApp).OrderBy(a => a.Name).Cast<IgnoredApp>();
        }

        public IApplication GetGlobalApplication()
        {
            var apps = Applications;
            GlobalApp globalApp = apps.FirstOrDefault(a => a is GlobalApp) as GlobalApp;
            if (globalApp == null)
            {
                globalApp = new GlobalApp() { Group = String.Empty };
                apps.Add(globalApp);
                return globalApp;
            }
            else return globalApp;
        }

        public IApplication[] FindMatchApplications<TApplication>(MatchUsing matchUsing, string matchString, string excludedApplication = null) where TApplication : IApplication
        {
            return Applications.FindAll(
                    a => a is TApplication &&
                        matchString.Equals(a.MatchString, StringComparison.CurrentCultureIgnoreCase) &&
                        matchUsing == a.MatchUsing &&
                        excludedApplication != a.Name).ToArray();
        }

        public List<IAction> PrepareDesktopEdgeWheel(string gestureName)
        {
            var target = SystemWindow.ForegroundWindow;
            if (target == null || target.HWnd == IntPtr.Zero) return new List<IAction>();
            var apps = GetApplicationFromWindow(target);
            if (apps.Any(a => a is IgnoredApp && a.IsEnabled) ||
                ((AppConfig.IgnoreFullScreen || AppConfig.IgnoreFullScreenVideo) && IsFullScreenWindow(target)))
                return new List<IAction>();
            var actions = GetDefinedActionForInput(gestureName, apps, true, Devices.Mouse, ManagedWinapi.Hooks.MouseActions.None)
                .Where(a => (a.IgnoredDevices & Devices.Mouse) == 0).ToList();
            if (actions.Count > 0) { CaptureWindow = target; _recognizedApplication = apps; }
            return actions;
        }

        /// <summary>
        /// True when the point is over the taskbar of any monitor. Hit testing
        /// uses the top-level window so taskbar children (tray, task buttons,
        /// Start menu area) all resolve to the shell window class.
        /// </summary>
        public bool IsTaskbarPoint(Point point)
        {
            try
            {
                // FromPointEx resolves to the top-level window, so taskbar
                // children map to Shell_TrayWnd / Shell_SecondaryTrayWnd.
                var window = GetWindowFromPoint(point);
                if (window == null || window.HWnd == IntPtr.Zero)
                    return false;
                return IsTaskbarClass(window.ClassName);
            }
            catch
            {
                return false;
            }
        }

        private static bool IsTaskbarClass(string className)
            => string.Equals(className, "Shell_TrayWnd", StringComparison.OrdinalIgnoreCase) ||
               string.Equals(className, "Shell_SecondaryTrayWnd", StringComparison.OrdinalIgnoreCase);

        /// <summary>
        /// Action lookup for taskbar wheel gestures. Deliberately mirrors
        /// <see cref="PrepareDesktopEdgeWheel"/> so the two features stay
        /// independent but share the same ignored-app / fullscreen filters.
        /// </summary>
        public List<IAction> PrepareTaskbarWheel(string gestureName)
        {
            var target = SystemWindow.ForegroundWindow;
            if (target == null || target.HWnd == IntPtr.Zero) return new List<IAction>();
            var apps = GetApplicationFromWindow(target);
            if (apps.Any(a => a is IgnoredApp && a.IsEnabled) ||
                ((AppConfig.IgnoreFullScreen || AppConfig.IgnoreFullScreenVideo) && IsFullScreenWindow(target)))
                return new List<IAction>();
            var actions = GetDefinedActionForInput(gestureName, apps, true, Devices.Mouse, ManagedWinapi.Hooks.MouseActions.None)
                .Where(a => (a.IgnoredDevices & Devices.Mouse) == 0).ToList();
            if (actions.Count > 0) { CaptureWindow = target; _recognizedApplication = apps; }
            return actions;
        }

        /// <summary>
        /// Resolves the middle-button radial menu for the window under the pointer.
        /// Each slot is looked up independently: an application group action wins,
        /// otherwise the global action of that slot is used. Returns an empty map
        /// when the target is ignored, fullscreen-excluded or has no slots, so the
        /// caller can leave the native middle button untouched.
        /// Returns null when the menu must not open (switched off, ignored or
        /// fullscreen-excluded target); an empty map still opens an empty menu.
        /// </summary>
        public Dictionary<string, IAction> PrepareRadialMenu(Point point)
        {
            if (!AppConfig.RadialMenuEnabled)
                return null;
            var result = new Dictionary<string, IAction>(StringComparer.OrdinalIgnoreCase);
            var hit = GetWindowFromPoint(point);
            var target = hit?.TopLevelWindow ?? hit;
            if (target == null || target.HWnd == IntPtr.Zero || Applications == null)
            {
                Logging.LogMessage("Radial menu skipped. Reason=NoTargetWindow");
                return null;
            }

            var apps = GetApplicationFromWindow(target);
            if (apps.Any(a => a is IgnoredApp && a.IsEnabled))
            {
                Logging.LogMessage($"Radial menu skipped. Reason=IgnoredApplication, Applications={DescribeApplications(apps.ToList())}");
                return null;
            }
            if ((AppConfig.IgnoreFullScreen || AppConfig.IgnoreFullScreenVideo) && IsFullScreenWindow(target))
            {
                Logging.LogMessage("Radial menu skipped. Reason=FullscreenIgnored");
                return null;
            }

            // Preferred model: RadialMenus.json (action library + per-app menus).
            var config = LoadRadialMenuConfig();
            if (config != null)
                return PrepareRadialMenuFromConfig(config, target, apps);

            bool Usable(IAction a) => IsActionExecutable(a) &&
                                      RadialMenuSlots.IsRadialMenuGesture(a.GestureName) &&
                                      (a.IgnoredDevices & Devices.Mouse) == 0 &&
                                      MatchesGestureHotkey(a);

            var appActions = apps
                .Where(a => !(a is IgnoredApp) && !(a is GlobalApp) && a.Actions != null)
                .SelectMany(a => a.Actions)
                .Where(Usable)
                .ToList();
            var globalActions = GetGlobalApplication()?.Actions?.Where(Usable).ToList() ?? new List<IAction>();
            var ignoredNames = GetIgnoredGestureNames();

            for (var ring = 0; ring < AppConfig.RadialMenuRingCount; ring++)
            {
                for (var index = 0; index < RadialMenuSlots.SlotsPerRing; index++)
                {
                    var name = RadialMenuSlots.Name(ring, index);
                    if (ignoredNames.Contains(name))
                        continue;
                    var action = appActions.FirstOrDefault(a => GestureNameEquals(a.GestureName, name)) ??
                                 globalActions.FirstOrDefault(a => GestureNameEquals(a.GestureName, name));
                    if (action != null)
                        result[name] = action;
                }
            }

            CaptureWindow = target;
            _recognizedApplication = apps;
            Logging.LogMessage($"Radial menu lookup. Applications={DescribeApplications(apps.ToList())}, Slots={result.Count}");
            return result;
        }

        private GestureSign.Foundation.RadialMenus.RadialMenuConfig _radialMenuConfig;
        private DateTime _radialMenuConfigWriteTimeUtc;

        /// <summary>
        /// Icons chosen for the slots of the last prepared radial menu (slot gesture
        /// name to a glyph character or an image/program path).
        /// </summary>
        public IReadOnlyDictionary<string, string> RadialMenuIconOverrides { get; private set; } = new Dictionary<string, string>();

        /// <summary>
        /// Drops the parsed RadialMenus.json and the icon choices taken from it, so the
        /// next menu reads the file again even when its timestamp did not change.
        /// </summary>
        public void InvalidateRadialMenuConfig()
        {
            _radialMenuConfig = null;
            _radialMenuConfigWriteTimeUtc = default;
            RadialMenuIconOverrides = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        }

        /// <summary>Loads RadialMenus.json, re-reading it only when the file changed.</summary>
        public GestureSign.Foundation.RadialMenus.RadialMenuConfig LoadRadialMenuConfig()
        {
            try
            {
                var path = GestureSign.Foundation.RadialMenus.RadialMenuConfig.PathIn(AppConfig.ApplicationDataPath);
                if (!File.Exists(path))
                {
                    _radialMenuConfig = null;
                    return null;
                }
                var writeTime = File.GetLastWriteTimeUtc(path);
                if (_radialMenuConfig == null || writeTime != _radialMenuConfigWriteTimeUtc)
                {
                    _radialMenuConfig = GestureSign.Foundation.RadialMenus.RadialMenuConfig.Load(path);
                    _radialMenuConfigWriteTimeUtc = writeTime;
                    Logging.LogMessage($"Radial menu configuration loaded. Actions={_radialMenuConfig?.Actions.Count ?? 0}, Menus={_radialMenuConfig?.Menus.Count ?? 0}");
                }
                return _radialMenuConfig;
            }
            catch (Exception ex)
            {
                // A broken file must not take the middle button away; fall back to the legacy slots.
                Logging.LogException(ex);
                return null;
            }
        }

        private Dictionary<string, IAction> PrepareRadialMenuFromConfig(GestureSign.Foundation.RadialMenus.RadialMenuConfig config, SystemWindow target, IApplication[] apps)
        {
            GetWindowInfo(target, out var className, out _, out var fileName);
            var menu = config.FindMenu(Path.GetFileName(fileName ?? string.Empty), className);
            if (menu.Disabled)
            {
                Logging.LogMessage($"Radial menu skipped. Reason=DisabledForApplication, Menu={menu.Name ?? menu.Scope.ToString()}");
                return null;
            }

            var result = BuildRadialSlots(config, menu);

            CaptureWindow = target;
            _recognizedApplication = apps;
            Logging.LogMessage($"Radial menu lookup. Menu={menu.Name ?? menu.Scope.ToString()}, Process={fileName}, Class={className}, Slots={result.Count}");
            return result;
        }

        /// <summary>Slots of one radial menu: actions, and folder slots that open a submenu.</summary>
        private Dictionary<string, IAction> BuildRadialSlots(GestureSign.Foundation.RadialMenus.RadialMenuConfig config, GestureSign.Foundation.RadialMenus.RadialMenuDefinition menu)
        {
            var result = new Dictionary<string, IAction>(StringComparer.OrdinalIgnoreCase);
            var icons = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var pair in config.ResolveSlots(menu, AppConfig.RadialMenuRingCount))
            {
                if (!GestureSign.Foundation.RadialMenus.RadialMenuConfig.TryParseSlotKey(pair.Key, out var ring, out var index))
                    continue;
                var source = pair.Value;
                var action = new Action
                {
                    Name = source.Name,
                    GestureName = RadialMenuSlots.Name(ring, index),
                    IsEnabled = true,
                    ActivateWindow = source.ActivateWindow,
                    Commands = source.Commands.Select(c => (ICommand)new Command
                    {
                        Name = c.Name,
                        PluginClass = c.PluginClass,
                        PluginFilename = c.PluginFilename,
                        CommandSettings = c.CommandSettings,
                        IsEnabled = c.IsEnabled
                    }).ToList()
                };
                if (IsActionExecutable(action))
                {
                    result[action.GestureName] = action;
                    if (!string.IsNullOrWhiteSpace(source.Icon))
                        icons[action.GestureName] = source.Icon;
                }
            }
            foreach (var pair in config.ResolveSubmenus(menu, AppConfig.RadialMenuRingCount))
            {
                if (!GestureSign.Foundation.RadialMenus.RadialMenuConfig.TryParseSlotKey(pair.Key, out var ring, out var index))
                    continue;
                var name = RadialMenuSlots.Name(ring, index);
                result[name] = new RadialMenuFolderAction
                {
                    Name = string.IsNullOrWhiteSpace(pair.Value.Name) ? "..." : pair.Value.Name,
                    GestureName = name,
                    IsEnabled = true,
                    SubmenuId = pair.Value.Id
                };
                if (!string.IsNullOrWhiteSpace(pair.Value.IconPath))
                    icons[name] = pair.Value.IconPath;
            }
            RadialMenuIconOverrides = icons;
            return result;
        }

        /// <summary>Slots of a submenu opened from a folder slot, or null when it no longer exists.</summary>
        public Dictionary<string, IAction> PrepareRadialSubmenu(string submenuId)
        {
            var config = LoadRadialMenuConfig();
            var menu = config?.FindMenuById(submenuId);
            if (menu == null)
                return null;
            var result = BuildRadialSlots(config, menu);
            Logging.LogMessage($"Radial submenu opened. Menu={menu.Name}, Slots={result.Count}");
            return result;
        }

        public SystemWindow GetForegroundApplications()
        {
            CaptureWindow = SystemWindow.ForegroundWindow;
            _recognizedApplication = GetApplicationFromWindow(CaptureWindow);
            return CaptureWindow;
        }

        public static string GetNextCommandName(string name, IAction action, int number = 1)
        {
            if (action == null) throw new ArgumentNullException(nameof(action));

            var newName = number == 1 ? name : $"{name}({number})";
            if (action.Commands.Any(a => a.Name == newName))
                return GetNextCommandName(name, action, ++number);
            return newName;
        }

        public IApplication AddApplication<TApp>(TApp app, string executablefilePath) where TApp : IApplication
        {
            var versionInfo = System.Diagnostics.FileVersionInfo.GetVersionInfo(executablefilePath);
            app.Name = string.IsNullOrWhiteSpace(versionInfo.ProductName) ? Path.GetFileNameWithoutExtension(executablefilePath) : versionInfo.ProductName;
            app.MatchUsing = MatchUsing.ExecutableFilename;
            app.MatchString = Path.GetFileName(executablefilePath);

            var matchApplications = FindMatchApplications<TApp>(app.MatchUsing, app.MatchString);
            if (matchApplications.Length != 0)
            {
                return matchApplications[0];
            }
            var existingApp = Applications.Find(a => a.Name == app.Name && a is TApp);
            if (existingApp != null)
            {
                return existingApp;
            }
            AddApplication(app);
            SaveApplications();
            return app;
        }

        public static SystemWindow GetRealWindow(SystemWindow window)
        {
            try
            {
                if (VersionHelper.IsWindows10OrGreater() && "ApplicationFrameWindow".Equals(window.ClassName))
                {
                    var realWindow = window.AllDescendantWindows.FirstOrDefault(w => "Windows.UI.Core.CoreWindow".Equals(w.ClassName));
                    if (realWindow != null)
                        return realWindow;

                    realWindow = window.AllDescendantWindows
                        .FirstOrDefault(w => !IsApplicationFrameHostExecutable(GetWindowExecutableFileName(w)));
                    if (realWindow != null)
                        return realWindow;
                }
                return window;
            }
            catch (Exception)
            {
                return window;
            }
        }

        public static SystemWindow GetWindowInfo(SystemWindow window, out string className, out string title, out string fileName)
        {
            var realWindow = GetRealWindow(window);
            className = fileName = null;

            if (VersionHelper.OsVersion >= new Version(10, 0, 17134))
            {
                title = window.Title;
            }
            else
                title = realWindow.Title;

            try
            {
                className = realWindow.ClassName;
            }
            catch { }

            try
            {
                fileName = GetWindowExecutableFileName(realWindow);
                if (string.IsNullOrWhiteSpace(fileName) && !ReferenceEquals(realWindow, window))
                    fileName = GetWindowExecutableFileName(window);
            }
            catch { }
            return realWindow;
        }

        internal static string GetWindowExecutableFileName(SystemWindow window)
        {
            if (window == null)
                return string.Empty;

            if (IsExplorerWindow(window))
                return "explorer.exe";

            try
            {
                var filePath = window.GetProcessFilePath();
                if (!string.IsNullOrWhiteSpace(filePath))
                    return Path.GetFileName(filePath);
            }
            catch { }

            try
            {
                var processName = window.Process?.ProcessName;
                if (!string.IsNullOrWhiteSpace(processName))
                    return processName.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)
                        ? processName
                        : processName + ".exe";
            }
            catch { }

            return string.Empty;
        }

        private static bool IsExplorerWindow(SystemWindow window)
        {
            try
            {
                var className = window.ClassName;
                if (IsExplorerWindowClass(className))
                    return true;

                return window.AllDescendantWindows.Any(child => IsExplorerWindowClass(child.ClassName));
            }
            catch
            {
                return false;
            }
        }

        private static bool IsExplorerWindowClass(string className)
        {
            return string.Equals(className, "CabinetWClass", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(className, "ExploreWClass", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(className, "Progman", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(className, "WorkerW", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(className, "SHELLDLL_DefView", StringComparison.OrdinalIgnoreCase);
        }

        private SystemWindow ResolveCaptureWindow(IPointCapture pointCapture, Point capturePoint)
        {
            var pointWindow = GetWindowFromPoint(capturePoint);

            // Touchpad gestures target the window under the cursor at gesture
            // start. Selecting the foreground here defeats activate-before-action
            // whenever the pointer is over an inactive browser window.
            if (pointCapture.SourceDevice == Devices.TouchPad)
            {
                var foreground = SystemWindow.ForegroundWindow;
                var pointerTarget = pointWindow?.TopLevelWindow ?? pointWindow;
                var target = SelectTouchPadTarget(pointerTarget, foreground);
                Logging.LogMessage($"TouchPad capture target selected. Point={capturePoint.X},{capturePoint.Y}, PointerHwnd={pointerTarget?.HWnd}, PointerClass={pointerTarget?.ClassName}, ForegroundHwnd={foreground?.HWnd}, TargetHwnd={target?.HWnd}, TargetClass={target?.ClassName}, Source={(target == pointerTarget ? "Pointer" : "ForegroundFallback")}");
                return target;
            }
            // Some fullscreen games render through a child, transparent, or desktop-like
            // surface. In that case WindowFromPoint can resolve to Progman/WorkerW and the
            // fullscreen exclusion never sees the game. Prefer the foreground fullscreen
            // window for touchscreen input, but only for a shell hit so ordinary desktop
            // interaction keeps targeting the desktop.
            if (pointCapture.SourceDevice == Devices.TouchScreen &&
                IsDesktopShellSurface(pointWindow))
            {
                var foregroundWindow = SystemWindow.ForegroundWindow;
                if (IsFullScreenWindow(foregroundWindow))
                {
                    Logging.LogMessage($"Gesture capture target corrected. Reason=TouchScreenFullscreenShellHit, PointHwnd={pointWindow?.HWnd}, ForegroundHwnd={foregroundWindow?.HWnd}");
                    return foregroundWindow;
                }
            }

            // Clash Party can expose a click-through/elevated Electron surface to a
            // normal mouse-hook process, making WindowFromPoint report Progman even
            // while Clash Party is the active window. Keep this fallback deliberately
            // narrow so drawing on the desktop cannot close an arbitrary foreground app.
            if (pointCapture.SourceDevice == Devices.Mouse &&
                IsDesktopShellSurface(pointWindow))
            {
                var foregroundWindow = SystemWindow.ForegroundWindow;
                if (IsClashPartyWindow(foregroundWindow))
                {
                    _recentClashPartyWindow = foregroundWindow;
                    _recentClashPartyWindowUtc = DateTime.UtcNow;
                    Logging.LogMessage($"Gesture capture target corrected. Reason=ClashPartyShellHit, PointHwnd={pointWindow?.HWnd}, ForegroundHwnd={foregroundWindow.HWnd}");
                    return foregroundWindow;
                }

                var recentAge = DateTime.UtcNow - _recentClashPartyWindowUtc;
                if (_recentClashPartyWindow != null &&
                    recentAge.TotalMilliseconds >= 0 &&
                    recentAge.TotalMilliseconds <= ClashPartyTargetGraceMilliseconds &&
                    IsClashPartyWindow(_recentClashPartyWindow))
                {
                    Logging.LogMessage($"Gesture capture target corrected. Reason=ClashPartyRecentShellHit, PointHwnd={pointWindow?.HWnd}, CachedHwnd={_recentClashPartyWindow.HWnd}, AgeMs={recentAge.TotalMilliseconds:0}");
                    return _recentClashPartyWindow;
                }

                if (recentAge.TotalMilliseconds > ClashPartyTargetGraceMilliseconds)
                    _recentClashPartyWindow = null;
            }

            return pointWindow;
        }

        private static SystemWindow SelectTouchPadTarget(SystemWindow pointerTarget, SystemWindow foreground)
        {
            // Desktop is a real target, even while another app is foreground.
            // Keep the foreground fallback only for taskbars or a missing hit.
            return pointerTarget != null &&
                (IsDesktopShellSurface(pointerTarget) || !IsShellHitTestSurface(pointerTarget))
                ? pointerTarget : foreground;
        }

        private static bool IsDesktopShellSurface(SystemWindow window)
        {
            if (window == null)
                return false;

            try
            {
                var className = window.ClassName;
                return string.Equals(className, "Progman", StringComparison.OrdinalIgnoreCase) ||
                       string.Equals(className, "WorkerW", StringComparison.OrdinalIgnoreCase) ||
                       string.Equals(className, "SHELLDLL_DefView", StringComparison.OrdinalIgnoreCase);
            }
            catch
            {
                return false;
            }
        }

        private static bool IsClashPartyWindow(SystemWindow window)
        {
            if (window == null || window.HWnd == IntPtr.Zero)
                return false;

            try
            {
                var processName = window.Process?.ProcessName;
                if (string.Equals(processName, "Clash Party", StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            catch { }

            try
            {
                return string.Equals(window.Title?.Trim(), "Clash Party", StringComparison.OrdinalIgnoreCase);
            }
            catch
            {
                return false;
            }
        }

        #endregion

        #region Private Methods

        private HashSet<string> GetIgnoredGestureNames()
        {
            var rules = Applications.OfType<IgnoredApp>().Where(a => a.IsEnabled && !string.IsNullOrWhiteSpace(a.IgnoredGesture)).ToList();
            var names = rules.Where(a => a.MatchUsing == MatchUsing.All).Select(a => a.IgnoredGesture).ToHashSet(StringComparer.OrdinalIgnoreCase);
            if (CaptureWindow != null && rules.Any(a => a.MatchUsing != MatchUsing.All))
            {
                GetWindowInfo(CaptureWindow, out var className, out var title, out var fileName);
                names.UnionWith(FindMatchApplications(rules, className, title, fileName, true).Cast<IgnoredApp>().Select(a => a.IgnoredGesture));
            }
            return names;
        }

        private IApplication[] FindMatchApplications(IEnumerable<IApplication> applications, string className, string title, string fileName, bool includeGestureRules = false)
        {
            var byFileName = new List<IApplication>();
            var byTitle = new List<IApplication>();
            var byClass = new List<IApplication>();
            foreach (var app in applications)
            {
                if (!app.IsEnabled || !includeGestureRules && app is IgnoredApp rule && !string.IsNullOrWhiteSpace(rule.IgnoredGesture))
                    continue;

                switch (app.MatchUsing)
                {
                    case MatchUsing.WindowClass:
                        byClass.Add(app);
                        break;
                    case (MatchUsing)3:
                        byClass.Add(app);
                        break;
                    case MatchUsing.WindowTitle:
                        byTitle.Add(app);
                        break;
                    case MatchUsing.ExecutableFilename:
                        byFileName.Add(app);
                        break;
                    case MatchUsing.All:
                        break;
                    default:
                        throw new ArgumentOutOfRangeException();
                }
            }
            List<IApplication> result = new List<IApplication>();
            if (byClass.Count != 0)
            {
                try
                {
                    result.AddRange(byClass.Where(a => a.MatchString != null && CompareString(a.MatchString, className, a.IsRegEx)));
                }
                catch
                {
                    // ignored
                }
            }
            if (byTitle.Count != 0)
            {
                try
                {
                    result.AddRange(byTitle.Where(a => a.MatchString != null && CompareString(a.MatchString, title, a.IsRegEx)));
                }
                catch
                {
                    // ignored
                }
            }
            if (byFileName.Count != 0)
            {
                try
                {
                    result.AddRange(byFileName.Where(a => a.MatchString != null && CompareExecutableFileName(a.MatchString, fileName, a.IsRegEx)));
                }
                catch
                {
                    // ignored
                }
            }
            return result.ToArray();
        }

        private static bool CompareString(string compareMatchString, string windowMatchString, bool useRegEx)
        {
            if (string.IsNullOrWhiteSpace(compareMatchString)) return false;
            if (string.IsNullOrEmpty(windowMatchString)) return false;
            return useRegEx
                ? Regex.IsMatch(windowMatchString, compareMatchString, RegexOptions.Singleline | RegexOptions.IgnoreCase)
                : string.Equals(windowMatchString.Trim(), compareMatchString.Trim(), StringComparison.CurrentCultureIgnoreCase);
        }

        private static bool RecognizedOnlyGlobal(IEnumerable<IApplication> applications)
        {
            return applications == null || !applications.Any(app => !(app is GlobalApp));
        }

        private static string DescribeApplications(IEnumerable<IApplication> applications)
        {
            if (applications == null)
                return "(null)";

            var names = applications.Select(app => $"{app.Name ?? app.GetType().Name}[{app.MatchUsing}:{app.MatchString}]").ToArray();
            return names.Length == 0 ? "(empty)" : string.Join(",", names);
        }

        private void NormalizeBuiltInApplications()
        {
            if (_applications == null)
                return;

            foreach (var app in _applications.Where(IsBrowserApplication))
                EnsureBrowserExecutableAliases(app);

            foreach (var app in _applications.Where(IsWeChatApplication))
                EnsureExecutableAliases(app, WeChatExecutableAliases);
        }

        private static bool IsBrowserApplication(IApplication app)
        {
            var matchString = app.MatchString ?? string.Empty;
            var name = app.Name ?? string.Empty;
            return app is UserApp &&
                (string.Equals(name, "浏览器", StringComparison.OrdinalIgnoreCase) ||
                 name.StartsWith("Browsers(", StringComparison.OrdinalIgnoreCase) ||
                 matchString.IndexOf("firefox", StringComparison.OrdinalIgnoreCase) >= 0 &&
                 matchString.IndexOf("chrome", StringComparison.OrdinalIgnoreCase) >= 0);
        }

        private static void EnsureBrowserExecutableAliases(IApplication app)
            => EnsureExecutableAliases(app, BrowserExecutableAliases);

        private static bool IsWeChatApplication(IApplication app)
        {
            if (!(app is UserApp))
                return false;

            var matchString = app.MatchString ?? string.Empty;
            var name = app.Name ?? string.Empty;
            return name.IndexOf("微信", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   name.IndexOf("WeChat", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   matchString.IndexOf("WeChat", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   matchString.IndexOf("WeChatAppEx", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static void EnsureExecutableAliases(IApplication app, IEnumerable<string> requiredAliases)
        {
            var aliases = SplitExecutableMatchCandidates(app.MatchString).ToList();
            var aliasSet = new HashSet<string>(aliases, StringComparer.OrdinalIgnoreCase);
            foreach (var alias in requiredAliases)
            {
                if (aliasSet.Contains(alias))
                    continue;

                aliases.Add(alias);
                aliasSet.Add(alias);
            }

            app.MatchString = string.Join("|", aliases);
            app.IsRegEx = true;
        }

        internal static bool CompareExecutableFileName(string compareMatchString, string windowFileName, bool useRegEx)
        {
            if (string.IsNullOrWhiteSpace(compareMatchString)) return false;
            if (string.IsNullOrWhiteSpace(windowFileName)) return false;

            var fileName = Path.GetFileName(windowFileName.Trim());
            var baseName = Path.GetFileNameWithoutExtension(fileName);

            if (useRegEx)
            {
                return Regex.IsMatch(fileName, compareMatchString, RegexOptions.Singleline | RegexOptions.IgnoreCase)
                    || (!string.IsNullOrEmpty(baseName) && Regex.IsMatch(baseName, compareMatchString, RegexOptions.Singleline | RegexOptions.IgnoreCase));
            }

            foreach (var candidate in SplitExecutableMatchCandidates(compareMatchString))
            {
                if (IsWindowsTerminalExecutable(candidate) && IsWindowsTerminalExecutable(fileName))
                    return true;

                if (string.Equals(fileName, candidate, StringComparison.CurrentCultureIgnoreCase))
                    return true;

                if (!string.IsNullOrEmpty(baseName) && string.Equals(baseName, candidate, StringComparison.CurrentCultureIgnoreCase))
                    return true;

                if (!candidate.EndsWith(".exe", StringComparison.CurrentCultureIgnoreCase) &&
                    string.Equals(fileName, candidate + ".exe", StringComparison.CurrentCultureIgnoreCase))
                    return true;
            }

            return false;
        }

        private static bool IsApplicationFrameHostExecutable(string fileName)
        {
            return string.Equals(fileName, "ApplicationFrameHost.exe", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(fileName, "ApplicationFrameHost", StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsWindowsTerminalExecutable(string fileName)
        {
            if (string.IsNullOrWhiteSpace(fileName))
                return false;

            var normalized = Path.GetFileName(fileName.Trim());
            return WindowsTerminalExecutableAliases.Any(alias =>
                string.Equals(normalized, alias, StringComparison.OrdinalIgnoreCase));
        }

        private static IEnumerable<string> SplitExecutableMatchCandidates(string compareMatchString)
        {
            return (compareMatchString ?? string.Empty)
                .Split(new[] { '|', ';', ',' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(candidate => candidate.Trim())
                .Where(candidate => candidate.Length != 0);
        }

#pragma warning disable CS0618
        private bool LoadLegacy()
        {
            var legacyApps = FileManager.LoadObject<List<LegacyApplicationBase>>(Path.Combine(AppConfig.ApplicationDataPath, "Actions.act"), true, true);
            if (legacyApps == null) return false;
            _applications = new List<IApplication>();
            foreach (var app in legacyApps)
            {
                var legacyUserApp = app as UserApplication;
                if (legacyUserApp != null)
                {
                    var newApp = new UserApp()
                    {
                        Actions = ConvertLegacyActions(legacyUserApp.Actions),
                        BlockTouchInputThreshold = legacyUserApp.BlockTouchInputThreshold,
                        LimitNumberOfFingers = legacyUserApp.LimitNumberOfFingers,
                        Group = legacyUserApp.Group,
                        IsRegEx = legacyUserApp.IsRegEx,
                        MatchString = legacyUserApp.MatchString,
                        MatchUsing = legacyUserApp.MatchUsing,
                        Name = legacyUserApp.Name
                    };
                    _applications.Add(newApp);
                    continue;
                }

                var legacyIgnoredApp = app as IgnoredApplication;
                if (legacyIgnoredApp != null)
                {
                    var temp = legacyIgnoredApp.Name.Split(new[] { '$' }, StringSplitOptions.RemoveEmptyEntries);
                    var newName = temp.Length > 1 ? temp[1] : legacyIgnoredApp.Name;
                    var newApp = new IgnoredApp(newName, legacyIgnoredApp.MatchUsing, legacyIgnoredApp.MatchString, legacyIgnoredApp.IsRegEx, legacyIgnoredApp.IsEnabled);
                    _applications.Add(newApp);
                    continue;
                }

                var legacyGlobalApp = app as GlobalApplication;
                if (legacyGlobalApp != null)
                {
                    IApplication newApp = new GlobalApp()
                    {
                        Actions = ConvertLegacyActions(legacyGlobalApp.Actions)
                    };
                    _applications.Add(newApp);
                    continue;
                }
            }

            return true;
        }

        private List<IAction> ConvertLegacyActions(List<GestureSign.Applications.Action> legacyActions)
        {
            if (legacyActions == null) return null;
            List<IAction> newActions = new List<IAction>();
            foreach (var grouping in legacyActions.GroupBy(a => a.GestureName))
            {
                IAction newAction = new Action()
                {
                    ActivateWindow = grouping.First().ActivateWindow,
                    Condition = grouping.First().Condition,
                    GestureName = grouping.Key,
                    IsEnabled = grouping.Any(legacyAction => legacyAction.IsEnabled),
                    Name = grouping.First().Name,
                };
                foreach (var legacyAction in grouping)
                {
                    newAction.AddCommand(new Command
                    {
                        CommandSettings = legacyAction.ActionSettings,
                        IsEnabled = legacyAction.IsEnabled,
                        Name = legacyAction.Name,
                        PluginClass = legacyAction.PluginClass,
                        PluginFilename = legacyAction.PluginFilename
                    });
                }
                newActions.Add(newAction);
            }
            return newActions;
        }
#pragma warning restore CS0618  

        private bool IsFullScreenWindow(SystemWindow window)
        {
            if (window == null || window.HWnd == IntPtr.Zero)
                return false;

            SystemWindow deskWindow = SystemWindow.DesktopWindow;
            SystemWindow sw = window;

            // get the window with the largest area
            RECT rect = sw.Rectangle;
            int area = rect.Height * rect.Width;
            while (sw.ParentSymmetric != null)
            {
                sw = sw.ParentSymmetric;
                RECT parentRect = sw.Rectangle;
                int parentArea = parentRect.Height * parentRect.Width;
                if (parentArea > area)
                {
                    area = parentArea;
                    rect = parentRect;
                }
            }

            if (sw.HWnd == IntPtr.Zero || sw == deskWindow || sw == SystemWindow.ShellWindow || IsDesktopShellSurface(sw))
                return false;

            // Compare against the monitor occupied by the window rather than the
            // virtual desktop. The previous virtual-desktop comparison missed normal
            // borderless fullscreen games whenever more than one monitor was attached.
            var monitorBounds = FormsScreen.FromHandle(sw.HWnd).Bounds;
            const int fullscreenTolerance = 1;
            bool coversMonitor = rect.Left <= monitorBounds.Left + fullscreenTolerance &&
                                 rect.Top <= monitorBounds.Top + fullscreenTolerance &&
                                 rect.Right >= monitorBounds.Right - fullscreenTolerance &&
                                 rect.Bottom >= monitorBounds.Bottom - fullscreenTolerance;

            if (coversMonitor)
            {
                switch (sw.ClassName)
                {
                    case "WorkerW":
                    case "Progman":
                    case "CanvasWindow":
                    case "ImmersiveLauncher":
                        return false;
                    default:
                        return true;
                }
            }

            return false;
        }

        private void TrimActions(IEnumerable<IApplication> applications)
        {
            foreach (var app in applications)
            {
                if (app.Actions == null) continue;
                var emptyActions = app.Actions.Where(a => a.Commands == null || !a.Commands.Any()).ToList();
                emptyActions.ForEach(a => app.RemoveAction(a));
            }
        }

        #endregion

        #region P/Invoke
        [DllImport("user32.dll", EntryPoint = "FindWindow")]
        private static extern IntPtr FindWindow(string lpClassName, string lpWindowName);

        [DllImport("user32.dll")]
        private static extern short GetAsyncKeyState(int vKey);

        #endregion
    }
}
