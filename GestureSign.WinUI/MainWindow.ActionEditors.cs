using System.Text.Json.Nodes;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;

namespace GestureSign.WinUI;

public sealed partial class MainWindow
{
    private async Task AddApplicationAsync(bool ignored)
    {
        if (ignored)
        {
            await EditApplicationExclusionAsync(null);
            return;
        }

        var name = new TextBox { PlaceholderText = T("程序名称", "App Name"), Text = T("新程序", "New application") };
        var matchText = new TextBox { PlaceholderText = T("窗口标题、类名或 exe", "Window title, class name or executable"), Margin = new Thickness(0, 8, 0, 0) };
        var group = new TextBox { PlaceholderText = T("分组，可留空", "Group (optional)"), Margin = new Thickness(0, 8, 0, 0) };
        var matchUsing = new ComboBox { Margin = new Thickness(0, 8, 0, 0), SelectedIndex = 1 };
        matchUsing.Items.Add(T("窗口标题", "Window Title"));
        matchUsing.Items.Add(T("可执行文件", "Executable"));
        matchUsing.Items.Add(T("窗口类", "Window Class"));
        var regex = new CheckBox { Content = T("使用正则匹配", "Use regular expressions"), Margin = new Thickness(0, 8, 0, 0) };
        var panel = NewCardPanel(12);
        panel.Children.Add(NewDialogField(T("程序名称", "App Name"), T("用于在动作页列表中显示，建议填写容易识别的名称。", "Displayed in the actions list. Choose a recognizable name."), name));
        panel.Children.Add(NewDialogField(T("匹配文本", "Match Text"), T("后台会用这里的文本匹配窗口。可执行文件示例: msedge.exe；多个程序可用 | 分隔。", "The service matches windows using this text. Executable example: msedge.exe. Separate multiple programs with |."), matchText));
        panel.Children.Add(NewDialogField(T("从运行中程序选择", "Choose a running application"), T("自动填入程序名称和可执行文件名，适合普通桌面程序。", "Fills in the application name and executable file name for desktop applications."), NewRunningProcessPicker(name, matchText, matchUsing)));
        panel.Children.Add(NewDialogField(T("拾取窗口", "Pick a window"), T("点击后在目标窗口上单击，可按 exe、标题或类名提取匹配信息。", "Click this button, then click the target window to capture its executable, title or class name."), NewWindowPicker(name, matchText, matchUsing)));
        panel.Children.Add(NewDialogField(T("分组", "Group"), T("可留空。相同分组会在动作页中归在一起，方便管理。", "Optional. Applications in the same group appear together on the actions page."), group));
        panel.Children.Add(NewDialogField(T("匹配方式", "Match by"), T("可执行文件最稳定；窗口标题适合标题固定的窗口；窗口类适合系统窗口或特殊程序。", "Executable matching is most reliable. Use titles for windows with fixed titles, or classes for system windows and special applications."), matchUsing));
        panel.Children.Add(NewDialogField(T("正则匹配", "Regular expression matching"), T("开启后匹配文本会作为正则表达式处理，例如 chrome|firefox 可匹配多个浏览器。", "Treats the match text as a regular expression. For example, chrome|firefox matches multiple browsers."), regex));

        if (!await ConfirmDialogAsync(T("添加程序", "Add App"), panel, T("添加", "Add")))
            return;

        var matchUsingValue = matchUsing.SelectedIndex switch { 0 => 1, 1 => 2, 2 => 0, _ => 2 };
        _legacyData.AddUserApplication(name.Text, matchUsingValue, matchText.Text, group.Text, regex.IsChecked ?? false);
        ReloadData();
    }

    private async Task EditApplicationAsync(LegacyApplication app)
    {
        if (app.Type == "忽略")
        {
            await EditApplicationExclusionAsync(app);
            return;
        }

        var displayName = ApplicationDisplayName(app);
        var name = new TextBox { PlaceholderText = T("名称", "Name"), Text = displayName };
        var matchText = new TextBox { PlaceholderText = T("窗口标题、类名或 exe", "Window title, class name or executable"), Text = app.MatchString, Margin = new Thickness(0, 8, 0, 0) };
        var group = new TextBox { PlaceholderText = T("分组，可留空", "Group (optional)"), Text = app.Group, Margin = new Thickness(0, 8, 0, 0) };
        var matchUsing = new ComboBox { Margin = new Thickness(0, 8, 0, 0), SelectedIndex = app.MatchUsing switch { 1 => 0, 0 => 2, 3 => 2, _ => 1 } };
        matchUsing.Items.Add(T("窗口标题", "Window Title"));
        matchUsing.Items.Add(T("可执行文件", "Executable"));
        matchUsing.Items.Add(T("窗口类", "Window Class"));
        var regex = new CheckBox { Content = T("使用正则匹配", "Use regular expressions"), IsChecked = app.IsRegEx, Margin = new Thickness(0, 8, 0, 0) };
        var enabled = new CheckBox { Content = T("启用", "Enable"), IsChecked = app.IsEnabled, Margin = new Thickness(0, 8, 0, 0) };
        var limitFingers = new TextBox { PlaceholderText = T("限制手指数，0 表示不限", "Maximum fingers (0 means unlimited)"), Text = app.LimitNumberOfFingers.ToString(CultureInfo.InvariantCulture), Margin = new Thickness(0, 8, 0, 0) };
        var blockThreshold = new TextBox { PlaceholderText = T("触摸阻断阈值", "Touch blocking threshold"), Text = app.BlockTouchInputThreshold.ToString(CultureInfo.InvariantCulture), Margin = new Thickness(0, 8, 0, 0) };

        var panel = NewCardPanel(12);
        panel.Children.Add(NewDialogField(T("程序名称", "App Name"), T("用于在动作页列表中显示，建议填写容易识别的名称。", "Displayed in the actions list. Choose a recognizable name."), name));
        panel.Children.Add(NewDialogField(T("匹配文本", "Match Text"), T("后台会用这里的文本匹配窗口。可执行文件示例: msedge.exe；多个程序可用 | 分隔。", "The service matches windows using this text. Executable example: msedge.exe. Separate multiple programs with |."), matchText));
        panel.Children.Add(NewDialogField(T("从运行中程序选择", "Choose a running application"), T("自动填入程序名称和可执行文件名，适合普通桌面程序。", "Fills in the application name and executable file name for desktop applications."), NewRunningProcessPicker(name, matchText, matchUsing)));
        panel.Children.Add(NewDialogField(T("拾取窗口", "Pick a window"), T("点击后在目标窗口上单击，可按 exe、标题或类名提取匹配信息。", "Click this button, then click the target window to capture its executable, title or class name."), NewWindowPicker(name, matchText, matchUsing)));
        panel.Children.Add(NewDialogField(T("分组", "Group"), T("可留空。相同分组会在动作页中归在一起，方便管理。", "Optional. Applications in the same group appear together on the actions page."), group));
        panel.Children.Add(NewDialogField(T("限制手指数", "Maximum fingers"), T("该程序允许识别的最大触点数。填 0 表示不限制；填 2 表示只响应 1 指和 2 指手势，忽略更多触点。", "Maximum contacts recognized for this application. Use 0 for unlimited, or 2 to recognize only one- and two-finger gestures."), limitFingers));
        panel.Children.Add(NewDialogField(T("触摸阻断阈值", "Touch blocking threshold"), T("触摸屏/触控板专用。开始手势后达到这个触点数时阻止原始触摸输入，避免页面同时滚动或点击；鼠标手势通常不受影响。", "For touchscreens and touchpads. Blocks native touch input once this contact count is reached during a gesture, preventing simultaneous scrolling or clicks. Mouse gestures are usually unaffected."), blockThreshold));
        panel.Children.Add(NewDialogField(T("匹配方式", "Match by"), T("可执行文件最稳定；窗口标题适合标题固定的窗口；窗口类适合系统窗口或特殊程序。", "Executable matching is most reliable. Use titles for windows with fixed titles, or classes for system windows and special applications."), matchUsing));
        panel.Children.Add(NewDialogField(T("正则匹配", "Regular expression matching"), T("开启后匹配文本会作为正则表达式处理，例如 chrome|firefox 可匹配多个浏览器。", "Treats the match text as a regular expression. For example, chrome|firefox matches multiple browsers."), regex));
        panel.Children.Add(NewDialogField(T("启用状态", "Enabled"), T("关闭后该程序分组不会参与手势匹配，已有动作会保留。", "Disable gesture matching for this application group while keeping its actions."), enabled));

        if (!await ConfirmDialogAsync(F("编辑 {0}", "Edit {0}", displayName), panel, T("保存", "Save")))
            return;

        var matchUsingValue = matchUsing.SelectedIndex switch { 0 => 1, 1 => 2, 2 => 0, _ => 2 };
        _legacyData.UpdateApplication(app, name.Text == displayName ? app.Name : name.Text, matchUsingValue, matchText.Text, group.Text, regex.IsChecked ?? false, enabled.IsChecked ?? true, ParseInt(limitFingers.Text, app.LimitNumberOfFingers), ParseInt(blockThreshold.Text, app.BlockTouchInputThreshold));
        ReloadData();
    }

    private async Task EditApplicationExclusionAsync(LegacyApplication? app)
    {
        var displayName = app is null ? "" : ApplicationDisplayName(app);
        var name = new TextBox { Header = T("规则名称", "Rule name"), Text = displayName, PlaceholderText = T("留空时使用匹配文本", "Uses match text if left blank") };
        var match = new TextBox { Header = T("匹配文本", "Match Text"), Text = app?.MatchString ?? "" };
        var matchUsing = new ComboBox { Header = T("匹配方式", "Match by"), HorizontalAlignment = HorizontalAlignment.Stretch };
        foreach (var value in new[] { 1, 2, 0 })
            matchUsing.Items.Add(MatchUsingText(value));
        matchUsing.SelectedIndex = app?.MatchUsing switch { 1 => 0, 0 or 3 => 2, _ => 1 };

        var method = new ComboBox { Header = T("怎样指定要排除的程序？", "How do you want to select the app?"), HorizontalAlignment = HorizontalAlignment.Stretch };
        foreach (var caption in new[] { T("选择运行中的程序", "Select a running app"), T("拾取窗口", "Pick a window"), T("手动输入", "Enter manually") })
            method.Items.Add(caption);
        var pickerHost = new Grid();
        FrameworkElement? runningPicker = null;
        FrameworkElement? windowPicker = null;
        void UpdateMatchHint()
        {
            match.Header = method.SelectedIndex == 2 ? T("匹配文本", "Match Text") :
                F("匹配文本 · {0}", "Match text · {0}", matchUsing.SelectedItem);
            match.PlaceholderText = matchUsing.SelectedIndex switch
            {
                0 => T("输入窗口标题", "Enter a window title"),
                2 => T("输入窗口类名", "Enter a window class"),
                _ => T("例如 msedge.exe", "For example, msedge.exe")
            };
        }

        void UpdateMethod()
        {
            pickerHost.Children.Clear();
            if (method.SelectedIndex == 0)
                pickerHost.Children.Add(runningPicker ??= NewRunningAppGalleryPicker(name, match, matchUsing));
            else if (method.SelectedIndex == 1)
                pickerHost.Children.Add(windowPicker ??= NewWindowPicker(name, match, matchUsing));
            pickerHost.Visibility = method.SelectedIndex == 2 ? Visibility.Collapsed : Visibility.Visible;
            matchUsing.Visibility = method.SelectedIndex == 2 ? Visibility.Visible : Visibility.Collapsed;
            UpdateMatchHint();
        }
        method.SelectionChanged += (_, _) => UpdateMethod();
        method.SelectedIndex = app is null ? 0 : 2;

        var regex = new CheckBox { Content = T("使用正则匹配", "Use regular expressions"), IsChecked = app?.IsRegEx ?? false };
        var advancedPanel = NewCardPanel(8);
        advancedPanel.Children.Add(regex);
        var enabled = new CheckBox { Content = T("启用规则", "Enable rule"), IsChecked = app?.IsEnabled ?? true };
        if (app is not null) advancedPanel.Children.Add(enabled);
        var advanced = new Expander
        {
            Header = T("高级选项", "Advanced options"),
            Content = advancedPanel,
            IsExpanded = app is { IsRegEx: true } or { IsEnabled: false },
            HorizontalAlignment = HorizontalAlignment.Stretch,
            HorizontalContentAlignment = HorizontalAlignment.Stretch
        };
        var error = new TextBlock { TextWrapping = TextWrapping.Wrap, Visibility = Visibility.Collapsed };
        var details = NewCardPanel(8);
        details.Children.Add(new TextBlock { Text = T("确认匹配规则", "Review the matching rule"), Style = BodyStrongTextBlockStyle });
        details.Children.Add(matchUsing);
        details.Children.Add(match);
        details.Children.Add(name);
        matchUsing.SelectionChanged += (_, _) => UpdateMatchHint();
        var panel = NewCardPanel(12);
        panel.Children.Add(new TextBlock { Text = T("在匹配的窗口中暂停所有 GestureSign 手势识别。", "Pause all GestureSign gesture recognition in matching windows."), TextWrapping = TextWrapping.Wrap, Opacity = 0.72 });
        panel.Children.Add(method);
        panel.Children.Add(pickerHost);
        panel.Children.Add(details);
        panel.Children.Add(advanced);
        panel.Children.Add(error);

        bool Validate()
        {
            error.Visibility = Visibility.Collapsed;
            if (string.IsNullOrWhiteSpace(match.Text))
                error.Text = T("请选择程序、拾取窗口，或填写匹配文本。", "Select an app, pick a window, or enter match text.");
            else if (regex.IsChecked == true)
            {
                try
                {
                    _ = new System.Text.RegularExpressions.Regex(match.Text.Trim());
                    return true;
                }
                catch (ArgumentException)
                {
                    error.Text = T("正则表达式无效。", "Invalid regular expression.");
                    advanced.IsExpanded = true;
                }
            }
            else return true;

            error.Visibility = Visibility.Visible;
            error.StartBringIntoView();
            return false;
        }
        var title = app is null ? T("添加应用排除", "Add app exclusion") : F("编辑 {0}", "Edit {0}", displayName);
        if (!await ConfirmDialogAsync(title, panel, app is null ? T("添加", "Add") : T("保存", "Save"), Validate))
            return;

        var matchText = match.Text.Trim();
        var ruleName = string.IsNullOrWhiteSpace(name.Text) ? matchText : name.Text.Trim();
        var matchValue = matchUsing.SelectedIndex switch { 0 => 1, 2 => 0, _ => 2 };
        if (app is null)
            _legacyData.AddIgnoredApplication(ruleName, matchValue, matchText, regex.IsChecked == true);
        else
            _legacyData.UpdateApplication(app, ruleName == displayName ? app.Name : ruleName, matchValue, matchText, app.Group, regex.IsChecked == true, enabled.IsChecked == true, app.LimitNumberOfFingers, app.BlockTouchInputThreshold);
        ReloadData();
    }

    private async Task DeleteApplicationAsync(LegacyApplication app)
    {
        if (!await ConfirmDialogAsync(
                DeleteConfirmationTitle(),
                string.Format(
                    CultureInfo.CurrentCulture,
                    L("确定删除 {0}？", "Delete {0}?", "確定刪除 {0}？", "{0} 항목을 삭제하시겠습니까?"),
                    ApplicationDisplayName(app)),
                DeleteButtonText()))
            return;
        _legacyData.DeleteApplication(app);
        ReloadData();
    }

    private async Task<bool> ToggleEnabledAsync(System.Text.Json.Nodes.JsonObject source, Button? toggleButton = null)
    {
        var isEnabled = source.BoolValue("IsEnabled", true);
        var newEnabled = !isEnabled;
        _legacyData.SetEnabled(source, newEnabled);
        if (toggleButton != null)
        {
            toggleButton.Content = newEnabled
                ? L("停用", "Disable", "停用", "사용 안 함")
                : L("启用", "Enable", "啟用", "사용");
            toggleButton.UpdateLayout();
        }
        _ = NotifyDaemonAsync(DaemonCommand.LoadApplications);
        return newEnabled;
    }

    private async Task ToggleApplicationEnabledAsync(LegacyApplication app, Button toggleButton)
    {
        var toggleKey = ActionScopeKey(app);
        if (!_pendingApplicationEnabledToggles.Add(toggleKey))
            return;

        toggleButton.IsEnabled = false;
        try
        {
            _legacyData = LegacyDataStore.Load();
            var currentApp = FindMatchingApplication(app) ?? app;
            var isEnabled = currentApp.Source.BoolValue("IsEnabled", true);
            var newEnabled = !isEnabled;
            _legacyData.SetEnabled(currentApp.Source, newEnabled);
            toggleButton.Content = newEnabled
                ? L("停用", "Disable", "停用", "사용 안 함")
                : L("启用", "Enable", "啟用", "사용");
            toggleButton.UpdateLayout();
            _ = NotifyDaemonAsync(DaemonCommand.LoadApplications);
            // Loading a fresh store invalidates every action/command JSON node
            // captured by the existing cards. Rebuild their handlers as well.
            ReloadActionDataOnly();
        }
        finally
        {
            toggleButton.IsEnabled = true;
            _pendingApplicationEnabledToggles.Remove(toggleKey);
        }

        await Task.CompletedTask;
    }

    private async Task StopEditorTrainingAsync()
    {
        if (!_trainingPipeServer.IsRunning) return;
        _trainingPipeServer.Stop();
        _pendingTrainingInput = null; _pendingTrainingStatus = null;
        _pendingTrainingPreview = null; _pendingTrainingGestureName = null;
        await NotifyDaemonAsync(DaemonCommand.StopTraining);
    }

    private async Task AddActionAsync(LegacyApplication? app)
    {
        if (app is null)
        {
            await ShowInfoDialog(T("没有可用程序", "No applications available"), T("请先添加一个程序。", "Add an application first."));
            return;
        }

        var name = new TextBox { Header = T("这个操作叫什么？", "What should this action be called?"), PlaceholderText = T("例如：打开记事本", "For example: Open Notepad"), Text = T("新手势操作", "New gesture action") };
        var gesture = new TextBox { PlaceholderText = T("手势名称", "Gesture name"), Margin = new Thickness(0, 8, 0, 0) };
        var continuousGestureJson = new TextBox();
        var deviceSelector = NewActionDeviceSelector(0);
        var mouseGestureButton = NewActionMouseGestureButton(0);
        BindActionMouseGestureDevice(mouseGestureButton, deviceSelector);
        var mouseHotkey = NewMouseCombinationPicker(0);
        mouseHotkey.SelectionChanged += (_, _) => { if (mouseHotkey.SelectedIndex > 0) deviceSelector.Mouse.IsChecked = true; };
        var inputSummary = new TextBlock { Text = T("绘制时自动识别输入；可在高级选项修改。", "Input is detected while drawing; adjust it in Advanced options."), TextWrapping = TextWrapping.Wrap };
        void ApplyDetectedInput(int device, int button)
        {
            if (device == 0) return;
            if ((device & 4) == 0) button = 0;
            deviceSelector.TouchScreen.IsChecked = (device & 1) != 0;
            deviceSelector.TouchPad.IsChecked = (device & 2) != 0;
            deviceSelector.Mouse.IsChecked = (device & 4) != 0;
            deviceSelector.Pen.IsChecked = (device & 8) != 0;
            mouseGestureButton.SelectedIndex = button switch { 1048576 => 1, 4194304 => 2, 2097152 => 3, _ => 0 };
            inputSummary.Text = device switch {
                1 => T("已识别：触摸屏", "Detected: touchscreen"),
                2 => T("已识别：触控板", "Detected: touchpad"),
                8 => T("已识别：手写笔", "Detected: pen"),
                4 => T("已识别：鼠标", "Detected: mouse"),
                _ => T("鼠标或触控板指针：如需准确识别触控板，请使用录制按钮。", "Mouse or touchpad pointer: use Record for precise touchpad detection.")
            };
            if (button != 0) inputSummary.Text += " · " + ActionMouseGestureButtonText(button) + " · " + T("保存时启用此鼠标按键识别", "Enable this mouse button for recognition when saved");
        }
        var drawnPointPatterns = new List<List<(double X, double Y)>>();
        GestureTrainingRecording? recording = null;
        var drawPanel = NewInlineGestureDrawingPanel(drawnPointPatterns, out var showRecordedGesture, out var clearGestureButton, inputDetected: (device, button) =>
        {
            recording = null;
            ApplyDetectedInput(device, button);
        });
        var stagePicker = NewGestureStagePicker();
        var trainingStatus = new TextBlock { Text = T("可以直接绘制单指或多指图案，也可以用触控板录制真实轨迹。", "Draw a single- or multi-finger pattern, or record real strokes using the touchpad."), Opacity = 0.68, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 8, 0, 0), Visibility = Visibility.Collapsed };
        var trainByTouchpad = NewPillButton(T("用触控板或触控录制", "Record with touchpad or touchscreen"), false);
        clearGestureButton.Click += async (_, _) =>
        {
            recording = null;
            if (!_trainingPipeServer.IsRunning) return;
            await StopEditorTrainingAsync();
            trainingStatus.Text = T("已取消录制。", "Recording canceled.");
        };
        trainByTouchpad.Click += async (_, _) =>
        {
            if (_trainingPipeServer.IsRunning) return;
            var gestureName = ResolveGestureName(gesture, name.Text);
            SetGestureText(gesture, gestureName);
            _pendingTrainingInput = ApplyDetectedInput;
            await StartGestureTrainingForNameAsync(gestureName, stagePicker.SelectedIndex + 1, trainingStatus, result =>
            {
                recording = result;
                showRecordedGesture(result.Stages[0]);
                drawnPointPatterns.Clear();
            });
        };
        var suggestedCommandKey = "Send Hotkey";
        var suggestedCommandLabel = DisplayName(suggestedCommandKey);
        var commandName = new TextBox { PlaceholderText = T("命令名称", "Command name"), Text = suggestedCommandLabel, Margin = new Thickness(0, 8, 0, 0) };
        var commandPlugin = new ComboBox { Margin = new Thickness(0, 8, 0, 0) };
        AddPluginItems(commandPlugin);
        commandPlugin.SelectedIndex = 4;
        var commandPluginDescription = NewPluginDescriptionTextBlock();
        var commandPluginClass = new TextBox { PlaceholderText = T("自定义插件类名", "Custom plugin class name"), Text = PluginClassFromIndex(0), Margin = new Thickness(0, 8, 0, 0) };
        var commandSettings = new TextBox { PlaceholderText = T("命令设置 JSON，可留空", "Command settings JSON (optional)"), Margin = new Thickness(0, 8, 0, 0), TextWrapping = TextWrapping.Wrap };
        var commandHotkey = NewHotKeyCommandEditor(commandSettings, "");
        var commandAppPicker = NewCommandAppPicker(commandPlugin, commandPluginClass, commandSettings);
        var commandTypedSettings = NewTypedCommandSettingsEditor(commandPluginClass, commandSettings);
        var commandPreview = NewCardPanel(6);
        void RefreshCommandPreview()
        {
            commandPreview.Children.Clear();
            var pluginClassValue = commandPluginClass.Text.Trim();
            var commandTitle = string.IsNullOrWhiteSpace(commandName.Text)
                ? PluginName(pluginClassValue)
                : DisplayName(commandName.Text);
            var commandSubtitle = CommandPreviewText(pluginClassValue, commandSettings.Text);
            var pluginPrefix = PluginName(pluginClassValue) + " · ";
            if (commandSubtitle.StartsWith(pluginPrefix, StringComparison.CurrentCultureIgnoreCase))
                commandSubtitle = commandSubtitle[pluginPrefix.Length..];
            commandPreview.Children.Add(NewListRow(commandTitle, commandSubtitle, null));
        }
        void UpdateCommandEditor()
        {
            var pluginClassValue = PluginClassFromIndex(commandPlugin.SelectedIndex);
            commandPluginClass.Text = pluginClassValue;
            if (!pluginClassValue.Contains("HotKey", StringComparison.OrdinalIgnoreCase) && string.IsNullOrWhiteSpace(commandSettings.Text))
                commandSettings.Text = PluginSettingsTemplate(pluginClassValue);
            UpdateCommandEditorVisibility(pluginClassValue, commandPluginClass, commandHotkey, commandSettings, commandAppPicker);
            UpdatePluginDescription(commandPluginDescription, pluginClassValue);
            UpdateTypedCommandSettingsEditor(commandTypedSettings, pluginClassValue, commandSettings.Text);
            RefreshCommandPreview();
        }
        commandPlugin.SelectionChanged += (_, _) =>
        {
            var pluginClassValue = PluginClassFromIndex(commandPlugin.SelectedIndex);
            commandPluginClass.Text = pluginClassValue;
            commandSettings.Text = pluginClassValue.Contains("HotKey", StringComparison.OrdinalIgnoreCase) ? "" : PluginSettingsTemplate(pluginClassValue);
            UpdateDefaultCommandName(commandName, pluginClassValue);
            UpdateCommandEditorVisibility(pluginClassValue, commandPluginClass, commandHotkey, commandSettings, commandAppPicker);
            UpdatePluginDescription(commandPluginDescription, pluginClassValue);
            UpdateTypedCommandSettingsEditor(commandTypedSettings, pluginClassValue, commandSettings.Text);
            RefreshCommandPreview();
        };
        commandName.TextChanged += (_, _) => RefreshCommandPreview();
        commandPluginClass.TextChanged += (_, _) =>
        {
            UpdateCommandEditorVisibility(commandPluginClass.Text, commandPluginClass, commandHotkey, commandSettings, commandAppPicker);
            UpdatePluginDescription(commandPluginDescription, commandPluginClass.Text);
            UpdateTypedCommandSettingsEditor(commandTypedSettings, commandPluginClass.Text, commandSettings.Text);
            RefreshCommandPreview();
        };
        commandSettings.TextChanged += (_, _) => RefreshCommandPreview();
        var gesturePanel = NewCardPanel(6);
        gesturePanel.Width = ActionDialogContentWidth;
        gesturePanel.Children.Add(new TextBlock
        {
            Text = T("给这个操作起个名字，然后在画布中拖动绘制。也可以用触控板或触摸屏录制真实手势。", "Name the action, then draw in the canvas. You can also record a real gesture using a touchpad or touchscreen."),
            TextWrapping = TextWrapping.Wrap,
            Opacity = 0.72
        });
        gesturePanel.Children.Add(name);
        gesturePanel.Children.Add(drawPanel);
        gesturePanel.Children.Add(inputSummary);
        gesturePanel.Children.Add(NewGestureControlRow(clearGestureButton, trainByTouchpad));
        gesturePanel.Children.Add(NewInfoSection(
            T("录制几段？", "How many recordings?"),
            T("这里的“段”是同一个手势重复录制的次数，不是手势里的笔画数。录完每段都抬起所有手指；多录几次能让系统适应动作的细微差别。", "This is how many times to record the same gesture, not how many strokes it contains. Lift all fingers after each recording. A few recordings help account for small variations."),
            T("每段都是同一手势的一次录制。", "Each recording is one sample of the same gesture."),
            T("记法：1 段 = 录 1 次", "In short: 1 recording = 1 sample")));
        stagePicker.Header = T("录制次数", "Number of recordings");
        gesturePanel.Children.Add(stagePicker);
        gesturePanel.Children.Add(trainingStatus);

        var reuseGesturePanel = NewCardPanel(8);
        reuseGesturePanel.Children.Add(NewInfoSection(
            T("使用已录制的手势", "Use a recorded gesture"),
            T("从手势库中选一个已有轨迹，直接用于这个操作；也可以继续在上方绘制或录制新的手势。", "Choose a saved gesture shape for this action, or draw or record a new one above."),
            T("用手势库里的轨迹，不必重新录制。", "Reuse a saved gesture shape.")));
        reuseGesturePanel.Children.Add(NewGesturePickerRow(
            gesture,
            selectedGesture =>
            {
                recording = null;
                showRecordedGesture(selectedGesture.PointPatterns);
                drawnPointPatterns.Clear();
            },
            () =>
            {
                recording = null;
                showRecordedGesture(Array.Empty<IReadOnlyList<(double X, double Y)>>());
                drawnPointPatterns.Clear();
            }));
        gesturePanel.Children.Add(NewCard(reuseGesturePanel, new Thickness(10)));

        var gestureAdvanced = NewCardPanel(8);
        gestureAdvanced.Children.Add(NewContinuousGestureEditor(continuousGestureJson));
        gesturePanel.Children.Add(new Expander
        {
            Header = T("更多设置", "More settings"),
            Content = gestureAdvanced,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            HorizontalContentAlignment = HorizontalAlignment.Stretch
        });

        var commandPanel = NewCardPanel(10);
        commandPanel.Width = ActionDialogContentWidth;
        commandPanel.Children.Add(new TextBlock { Text = T("第 2 步：选择手势触发后要做什么", "Step 2: Choose what the gesture does"), Style = BodyStrongTextBlockStyle });
        commandPanel.Children.Add(new TextBlock
        {
            Text = F("适用范围：{0}", "Applies to: {0}", ApplicationDisplayName(app)),
            TextWrapping = TextWrapping.Wrap,
            Opacity = 0.72
        });
        var simpleOperation = NewCommonOperationPicker();
        simpleOperation.SelectedIndex = 0;
        var operationHint = new TextBlock { TextWrapping = TextWrapping.Wrap, Opacity = 0.68 };
        var appPickerHint = new TextBlock
        {
            Text = T("选择已安装应用，或浏览并选择 EXE 文件。", "Choose an installed app or browse for its EXE file."),
            TextWrapping = TextWrapping.Wrap,
            Opacity = 0.72
        };

        var advanced = NewCardPanel(8);
        advanced.Children.Add(NewDialogField(T("命令名称", "Command name"), T("用于列表中识别这项操作。", "Shown in the action list."), commandName));
        advanced.Children.Add(NewDialogField(T("高级操作类型", "Other actions"), T("在常用操作中找不到时再选；这里包含系统控制和扩展功能。", "Use this when the common choices do not fit. It includes system controls and extensions."), commandPlugin));
        advanced.Children.Add(commandPluginDescription);
        advanced.Children.Add(commandPluginClass);
        advanced.Children.Add(commandSettings);
        advanced.Children.Add(deviceSelector.Content);
        advanced.Children.Add(NewMouseCombinationField(mouseHotkey, mouseGestureButton));
        advanced.Children.Add(NewDialogField(IntentText("绘制手势使用的鼠标按键", "Mouse button used to draw"), IntentText("按住所选按键并绘制手势；任意表示不限制启动按键。", "Hold this button while drawing. Any allows every enabled start button."), mouseGestureButton));
        var advancedOptions = new Expander
        {
            Header = T("更多设置", "More settings"),
            Content = advanced,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            HorizontalContentAlignment = HorizontalAlignment.Stretch
        };

        void ApplySimpleOperation(int index)
        {
            if (index == CommonOperationPluginIndices.Length)
            {
                advancedOptions.IsExpanded = true;
                return;
            }

            if (index < 0) return;
            var pluginIndex = CommonOperationPluginIndices[index];
            commandPlugin.SelectedIndex = pluginIndex;
            var pluginClassValue = PluginClassFromIndex(pluginIndex);
            commandSettings.Text = pluginClassValue.Contains("HotKey", StringComparison.OrdinalIgnoreCase) ? "" : PluginSettingsTemplate(pluginClassValue);
            suggestedCommandKey = index switch
            {
                0 => "Launch App",
                1 => "Open File",
                2 => "Send Hotkey",
                _ => PluginName(pluginClassValue)
            };
            suggestedCommandLabel = PluginName(pluginClassValue);
            commandName.Text = suggestedCommandLabel;
            UpdateCommandEditorVisibility(pluginClassValue, commandPluginClass, commandHotkey, commandSettings, commandAppPicker);
            UpdatePluginDescription(commandPluginDescription, pluginClassValue);
            UpdateTypedCommandSettingsEditor(commandTypedSettings, pluginClassValue, commandSettings.Text);
            operationHint.Text = index switch
            {
                0 => T("触发后启动所选应用。", "Launch the selected app when triggered."),
                1 => T("选择要打开的文件或网址。", "Choose a file or website to open."),
                2 => T("录入要发送的按键组合。", "Record the key combination to send."),
                3 => T("选择增大、减小音量或静音。", "Choose volume up, down, or mute."),
                _ => T("触发后控制当前媒体播放器。", "Control the current media player when triggered.")
            };
            appPickerHint.Visibility = index == 0 ? Visibility.Visible : Visibility.Collapsed;
            RefreshCommandPreview();
        }
        simpleOperation.SelectionChanged += (_, _) => ApplySimpleOperation(simpleOperation.SelectedIndex);
        commandPanel.Children.Add(simpleOperation);
        commandPanel.Children.Add(operationHint);
        commandPanel.Children.Add(appPickerHint);
        commandPanel.Children.Add(commandAppPicker);
        commandPanel.Children.Add(commandHotkey);
        commandPanel.Children.Add(commandTypedSettings);
        commandPanel.Children.Add(commandPreview);
        commandPanel.Children.Add(advancedOptions);
        UpdateCommandEditor();
        ApplySimpleOperation(0);

        var scrollOffsetsBeforeDialog = CaptureActionsPageScrollOffsets(PageHost);
        var mainScrollOffsetBeforeDialog = MainContentScrollViewer.VerticalOffset;
        var gestureValidation = new TextBlock { TextWrapping = TextWrapping.Wrap };
        gesturePanel.Children.Add(gestureValidation);
        bool ValidateGestureStep()
        {
            if (_trainingPipeServer.IsRunning)
            { gestureValidation.Text = T("请先完成或清除当前录制。", "Finish or clear the recording first."); return false; }
            if (!drawnPointPatterns.Any(stroke => stroke.Count >= 2) && string.IsNullOrWhiteSpace(ResolveGestureName(gesture, "")) && mouseHotkey.SelectedIndex <= 0 && string.IsNullOrWhiteSpace(continuousGestureJson.Text))
            { gestureValidation.Text = T("请先在画布中绘制手势，或在更多设置中选择已有手势。", "Draw a gesture in the canvas, or choose an existing gesture in More settings."); return false; }
            return true;
        }
        bool gestureAccepted;
        try
        {
            gestureAccepted = await ConfirmDialogAsync(T("第 1 步：绘制手势", "Step 1: Draw a gesture"), gesturePanel, T("下一步：选择操作", "Next: Choose an action"), ValidateGestureStep);
        }
        finally { await StopEditorTrainingAsync(); }
        if (!gestureAccepted) return;

        var commandValidation = new TextBlock { TextWrapping = TextWrapping.Wrap };
        bool ValidateCommandStep()
        {
            CommitSelectedAppCommandChoice(commandAppPicker, commandPlugin, commandPluginClass, commandSettings);
            if (!ShouldCreateCommand(commandPluginClass.Text, commandSettings.Text))
            { commandValidation.Text = T("请选择要执行的操作并完成必要设置。", "Choose an action and complete its required settings."); return false; }
            if (GetIgnoredActionDevices(deviceSelector) == ActionDeviceAll)
            { commandValidation.Text = T("请至少选择一种输入设备。", "Select at least one input device."); return false; }
            return true;
        }
        commandPanel.Children.Add(commandValidation);
        if (!await ConfirmDialogAsync(T("第 2 步：选择操作", "Step 2: Choose an action"), commandPanel, T("创建手势操作", "Create gesture action"), ValidateCommandStep))
            return;
        if (deviceSelector.Mouse.IsChecked == true && ActionMouseGestureButtonValue(mouseGestureButton) != 0)
        {
            _legacyData.UpdateOption("DrawingButton", (_legacyData.Options.DrawingButton | ActionMouseGestureButtonValue(mouseGestureButton)).ToString(CultureInfo.InvariantCulture));
            await NotifyDaemonAsync(DaemonCommand.LoadConfiguration);
        }

        CommitSelectedAppCommandChoice(commandAppPicker, commandPlugin, commandPluginClass, commandSettings);

        var validDrawnPointPatterns = drawnPointPatterns
            .Where(pattern => pattern.Count > 0)
            .Cast<IReadOnlyList<(double X, double Y)>>()
            .ToList();
        if (recording is not null || validDrawnPointPatterns.Any(pattern => pattern.Count >= 2))
        {
            var gestureName = ResolveGestureName(gesture, name.Text);
            gestureName = _legacyData.SaveGestureStagesForAction(gestureName, null, recording?.Stages ?? [validDrawnPointPatterns]);
            SetGestureText(gesture, gestureName);
            _legacyData = LegacyDataStore.Load();
        }

        var finalGestureName = ResolveGestureName(gesture, "");
        if (string.IsNullOrWhiteSpace(finalGestureName) && mouseHotkey.SelectedIndex <= 0 && string.IsNullOrWhiteSpace(continuousGestureJson.Text))
        {
            await ShowInfoDialog(T("缺少手势", "No gesture selected"), T("请先选择、输入或绘制一个手势。", "Select, enter or draw a gesture first."));
            return;
        }
        SetGestureText(gesture, finalGestureName);

        var ignoredDevices = GetIgnoredActionDevices(deviceSelector);
        if (ignoredDevices == ActionDeviceAll)
        {
            await ShowInfoDialog(T("请选择触发设备", "Select an input device"), T("至少选择一种可以触发这个动作的输入设备。", "Select at least one input device to trigger this action."));
            return;
        }

        var targetApp = FindMatchingApplication(app);
        if (targetApp is null)
        {
            await ShowInfoDialog(T("程序分组已变化", "Application group changed"), T("刚才录制手势后配置已刷新，请重新打开该分组再添加动作。", "The configuration refreshed after recording. Reopen this group before adding the action."));
            ReloadData();
            return;
        }

        var actionName = name.Text;
        var gestureNameValue = finalGestureName;
        var commandPluginClassValue = commandPluginClass.Text.Trim();
        var commandSettingsValue = commandSettings.Text;
        var addInitialCommand = ShouldCreateCommand(commandPluginClassValue, commandSettingsValue);
        _legacyData.AddAction(targetApp, name.Text, finalGestureName, ignoredDevices, ActionMouseGestureButtonValue(mouseGestureButton), MouseActionValue(mouseHotkey.SelectedIndex), continuousGestureJson.Text);
        if (addInitialCommand)
        {
            _legacyData = LegacyDataStore.Load();
            targetApp = FindMatchingApplication(app);
            var createdAction = targetApp?.Actions.LastOrDefault(candidate =>
                string.Equals(candidate.Name, actionName, StringComparison.OrdinalIgnoreCase) &&
                string.Equals(candidate.GestureName, gestureNameValue, StringComparison.OrdinalIgnoreCase));
            if (createdAction is not null)
                _legacyData.AddCommand(createdAction,
                    commandName.Text == suggestedCommandLabel ? suggestedCommandKey : commandName.Text,
                    commandPluginClassValue, commandSettingsValue);
        }
        _ = NotifyDaemonAsync(DaemonCommand.LoadApplications);
        if (validDrawnPointPatterns.Any(pattern => pattern.Count >= 2))
            _ = NotifyDaemonAsync(DaemonCommand.LoadGestures);
        ReloadActionDataOnly(scrollOffsetsBeforeDialog, mainScrollOffsetBeforeDialog);
    }

    // ContentDialog content is at most 548 px minus its side padding and the overlay scrollbar gutter.
    // Leave room for the dialog template's outer padding and the scrollbar gutter.
    private const double ActionDialogContentWidth = 470;

    private static readonly int[] CommonOperationPluginIndices = [4, 3, 0, 1, 24];

    private ComboBox NewCommonOperationPicker()
    {
        var picker = new ComboBox
        {
            Header = T("选择操作", "Choose an action"),
            HorizontalAlignment = HorizontalAlignment.Stretch
        };
        picker.Items.Add(L("打开应用", "Open an app", "開啟應用程式", "앱 열기"));
        picker.Items.Add(L("打开文件或网页", "Open a file or website", "開啟檔案或網頁", "파일 또는 웹사이트 열기"));
        picker.Items.Add(L("发送快捷键", "Send a keyboard shortcut", "傳送快速鍵", "키보드 바로 가기 보내기"));
        picker.Items.Add(L("调整音量", "Adjust volume", "調整音量", "볼륨 조절"));
        picker.Items.Add(L("播放或暂停媒体", "Play or pause media", "播放或暫停媒體", "미디어 재생 또는 일시 정지"));
        picker.Items.Add(L("更多操作…", "More actions…", "更多操作…", "더 많은 작업…"));
        return picker;
    }

    private async Task EditActionAsync(LegacyAction action)
    {
        var originalApp = FindApplicationForAction(action);
        var originalActionIndex = originalApp?.Actions.ToList().FindIndex(candidate => ReferenceEquals(candidate.Source, action.Source)) ?? -1;
        var displayName = DisplayName(action.Name);
        var name = new TextBox { Header = T("操作名称", "Action name"), Text = displayName };
        var gesture = new TextBox { Header = T("手势名称", "Gesture name") };
        SetGestureText(gesture, action.GestureName);
        var condition = new TextBox { Text = action.Condition, TextWrapping = TextWrapping.Wrap };
        var enabled = new CheckBox { Content = T("启用此操作", "Enable this action"), IsChecked = action.IsEnabled };
        var activateWindow = new CheckBox { Content = T("执行前激活目标窗口", "Activate the target window before execution"), IsChecked = action.ActivateWindow };
        var mouseHotkey = NewMouseCombinationPicker(action.MouseHotkey);
        var deviceSelector = NewActionDeviceSelector(action.IgnoredDevices);
        var mouseGestureButton = NewActionMouseGestureButton(action.MouseGestureButton);
        BindActionMouseGestureDevice(mouseGestureButton, deviceSelector);
        mouseHotkey.SelectionChanged += (_, _) => { if (mouseHotkey.SelectedIndex > 0) deviceSelector.Mouse.IsChecked = true; };
        var hotkeyJson = new TextBox { Text = action.HotkeyJson };
        var hotkeyRecorder = NewHotKeyRecorderWithClear(hotkeyJson, action.HotkeyJson, usesArrayKeyCode: false);
        var continuousGestureJson = new TextBox { PlaceholderText = T("连续手势 JSON，可留空", "Continuous gesture JSON (optional)"), Text = action.ContinuousGestureJson, Margin = new Thickness(0, 8, 0, 0), TextWrapping = TextWrapping.Wrap, AcceptsReturn = true, MinHeight = 64 };
        var inputSummary = new TextBlock { TextWrapping = TextWrapping.Wrap, Opacity = 0.72 };
        void RefreshInputSummary() => inputSummary.Text = F("触发设备：{0}", "Input devices: {0}", ActionDeviceSummary(GetIgnoredActionDevices(deviceSelector)));
        foreach (var device in new[] { deviceSelector.TouchScreen, deviceSelector.TouchPad, deviceSelector.Mouse, deviceSelector.Pen })
        {
            device.Checked += (_, _) => RefreshInputSummary();
            device.Unchecked += (_, _) => RefreshInputSummary();
        }
        RefreshInputSummary();
        void ApplyDetectedInput(int device, int button)
        {
            if (device == 0) return;
            if ((device & 4) == 0) button = 0;
            deviceSelector.TouchScreen.IsChecked = (device & 1) != 0;
            deviceSelector.TouchPad.IsChecked = (device & 2) != 0;
            deviceSelector.Mouse.IsChecked = (device & 4) != 0;
            deviceSelector.Pen.IsChecked = (device & 8) != 0;
            mouseGestureButton.SelectedIndex = button switch { 1048576 => 1, 4194304 => 2, 2097152 => 3, _ => 0 };
            inputSummary.Text = device switch {
                1 => T("已识别：触摸屏", "Detected: touchscreen"),
                2 => T("已识别：触控板", "Detected: touchpad"),
                8 => T("已识别：手写笔", "Detected: pen"),
                4 => T("已识别：鼠标", "Detected: mouse"),
                _ => T("鼠标或触控板指针：如需准确识别触控板，请使用录制按钮。", "Mouse or touchpad pointer: use Record for precise touchpad detection.")
            };
            if (button != 0) inputSummary.Text += " · " + ActionMouseGestureButtonText(button) + " · " + T("保存时启用此鼠标按键识别", "Enable this mouse button for recognition when saved");
        }
        var drawnPointPatterns = new List<List<(double X, double Y)>>();
        GestureTrainingRecording? recording = null;
        var drawPanel = NewInlineGestureDrawingPanel(drawnPointPatterns, out var showRecordedGesture, out var clearGestureButton, width: 460, height: 150, inputDetected: (device, button) =>
        {
            recording = null;
            ApplyDetectedInput(device, button);
        });
        var stagePicker = NewGestureStagePicker();
        var trainingStatus = new TextBlock { Opacity = 0.72, TextWrapping = TextWrapping.Wrap, Visibility = Visibility.Collapsed };
        var trainByTouchpad = NewPillButton(T("用触控板或触控录制", "Record with touchpad or touchscreen"), false);
        clearGestureButton.Content = T("清除画布", "Clear canvas");
        var storedGesture = _legacyData.Gestures.FirstOrDefault(candidate => string.Equals(candidate.Name, action.GestureName, StringComparison.OrdinalIgnoreCase));
        if (storedGesture?.PointPatterns.Count > 0)
        {
            showRecordedGesture(storedGesture.PointPatterns);
            drawnPointPatterns.Clear(); // The stored preview is not a pending replacement.
        }
        clearGestureButton.Click += async (_, _) =>
        {
            recording = null;
            if (!_trainingPipeServer.IsRunning) return;
            await StopEditorTrainingAsync();
            trainingStatus.Text = T("已取消录制。", "Recording canceled.");
        };
        trainByTouchpad.Click += async (_, _) =>
        {
            if (_trainingPipeServer.IsRunning) return;
            var gestureName = ResolveGestureName(gesture, name.Text);
            SetGestureText(gesture, gestureName);
            _pendingTrainingInput = ApplyDetectedInput;
            await StartGestureTrainingForNameAsync(gestureName, stagePicker.SelectedIndex + 1, trainingStatus, result =>
            {
                recording = result;
                showRecordedGesture(result.Stages[0]);
                drawnPointPatterns.Clear();
            });
        };
        var gesturePanel = NewCardPanel(4);
        gesturePanel.Width = ActionDialogContentWidth;
        gesturePanel.Children.Add(name);
        var drawingPanel = NewCardPanel(8);
        var boundGesture = new TextBlock { Style = BodyStrongTextBlockStyle, TextWrapping = TextWrapping.Wrap };
        void RefreshBoundGesture()
        {
            var gestureName = ResolveGestureName(gesture, "");
            boundGesture.Text = string.IsNullOrWhiteSpace(gestureName)
                ? T("未选择手势", "No gesture selected")
                : F("绑定手势：{0}", "Bound gesture: {0}", BuiltInGestureDisplayName(gestureName));
        }
        gesture.TextChanged += (_, _) => RefreshBoundGesture();
        RefreshBoundGesture();
        drawingPanel.Children.Add(boundGesture);
        drawingPanel.Children.Add(new Viewbox { Stretch = Stretch.Uniform, StretchDirection = StretchDirection.DownOnly, Child = drawPanel });
        drawingPanel.Children.Add(NewGestureControlRow(trainByTouchpad, clearGestureButton));
        drawingPanel.Children.Add(trainingStatus);
        gesturePanel.Children.Add(NewCard(drawingPanel, new Thickness(12)));

        var gestureChoices = NewCardPanel(8);
        gestureChoices.Children.Add(NewGesturePickerRow(
            gesture,
            selectedGesture =>
            {
                recording = null;
                showRecordedGesture(selectedGesture.PointPatterns);
                drawnPointPatterns.Clear();
            },
            () =>
            {
                recording = null;
                showRecordedGesture(Array.Empty<IReadOnlyList<(double X, double Y)>>());
                drawnPointPatterns.Clear();
            }));
        gestureChoices.Children.Add(gesture);
        gesturePanel.Children.Add(new Expander
        {
            Header = T("选择已有手势", "Use an existing gesture"),
            Content = gestureChoices,
            HorizontalContentAlignment = HorizontalAlignment.Stretch
        });
        gesturePanel.Children.Add(inputSummary);

        var triggers = NewCardPanel(8);
        triggers.Children.Add(deviceSelector.Content);
        triggers.Children.Add(NewDialogField(IntentText("绘制手势使用的鼠标按键", "Mouse button for drawing gestures"), IntentText("按住所选按键并绘制手势后执行；任意表示不限制启动按键。", "Hold the selected button and draw a gesture to execute. Any allows every enabled start button."), mouseGestureButton));
        triggers.Children.Add(NewMouseCombinationField(mouseHotkey, mouseGestureButton));
        triggers.Children.Add(hotkeyRecorder);
        triggers.Children.Add(stagePicker);
        triggers.Children.Add(NewContinuousGestureEditor(continuousGestureJson));
        var triggerOptions = new Expander
        {
            Header = T("更多触发设置", "More trigger settings"),
            Content = triggers,
            HorizontalContentAlignment = HorizontalAlignment.Stretch
        };
        gesturePanel.Children.Add(triggerOptions);

        // The command (when the action has at most one): same choices as for a
        // new action, including "Library action". Several commands are edited
        // on the action card instead.
        var operationPanel = NewCardPanel(10);
        var editsCommand = action.Commands.Count <= 1;
        var existingCommand = action.Commands.FirstOrDefault();
        var commandPlugin = new ComboBox { Header = T("高级操作类型", "Advanced action type"), HorizontalAlignment = HorizontalAlignment.Stretch };
        AddPluginItems(commandPlugin);
        commandPlugin.SelectedIndex = existingCommand is null ? 0 : PluginIndex(existingCommand.PluginClass);
        var commandPluginDescription = NewPluginDescriptionTextBlock();
        var commandPluginClass = new TextBox { Header = T("自定义插件类名", "Custom plugin class name"), Text = existingCommand?.PluginClass ?? PluginClassFromIndex(0) };
        var commandSettings = new TextBox { Header = T("命令设置 JSON（可选）", "Command settings JSON (optional)"), Text = existingCommand?.Settings ?? "", TextWrapping = TextWrapping.Wrap };
        FrameworkElement? commandAppPicker = null;
        if (editsCommand)
        {
            var commandHotkey = NewHotKeyCommandEditor(commandSettings, commandSettings.Text);
            commandAppPicker = NewCommandAppPicker(commandPlugin, commandPluginClass, commandSettings);
            var commandTypedSettings = NewTypedCommandSettingsEditor(commandPluginClass, commandSettings);
            var simpleOperation = NewCommonOperationPicker();
            var commonIndex = Array.IndexOf(CommonOperationPluginIndices, commandPlugin.SelectedIndex);
            var moreIndex = CommonOperationPluginIndices.Length;
            simpleOperation.SelectedIndex = commonIndex >= 0 ? commonIndex : moreIndex;

            var commandOptions = NewCardPanel(8);
            commandOptions.Children.Add(commandPlugin);
            commandOptions.Children.Add(commandPluginDescription);
            commandOptions.Children.Add(commandPluginClass);
            commandOptions.Children.Add(commandSettings);
            var advancedOperations = new Expander
            {
                Header = T("高级操作", "Advanced actions"),
                Content = commandOptions,
                IsExpanded = commonIndex < 0,
                HorizontalContentAlignment = HorizontalAlignment.Stretch
            };

            void RefreshCommandEditor()
            {
                var pluginClass = commandPluginClass.Text;
                UpdateCommandEditorVisibility(pluginClass, commandPluginClass, commandHotkey, commandSettings, commandAppPicker);
                commandPluginClass.Visibility = commandPlugin.SelectedIndex == 17 ? Visibility.Visible : Visibility.Collapsed;
                UpdatePluginDescription(commandPluginDescription, pluginClass);
                UpdateTypedCommandSettingsEditor(commandTypedSettings, pluginClass, commandSettings.Text);
            }

            simpleOperation.SelectionChanged += (_, _) =>
            {
                var index = simpleOperation.SelectedIndex;
                if (index == moreIndex)
                    advancedOperations.IsExpanded = true;
                else if (index >= 0)
                    commandPlugin.SelectedIndex = CommonOperationPluginIndices[index];
            };
            commandPlugin.SelectionChanged += (_, _) =>
            {
                if (commandPlugin.SelectedIndex < 0) return;
                var pluginClass = PluginClassFromIndex(commandPlugin.SelectedIndex);
                commandSettings.Text = pluginClass.Contains("HotKey", StringComparison.OrdinalIgnoreCase) ? "" : PluginSettingsTemplate(pluginClass);
                commandPluginClass.Text = pluginClass;
                RefreshCommandEditor();
                var index = Array.IndexOf(CommonOperationPluginIndices, commandPlugin.SelectedIndex);
                simpleOperation.SelectedIndex = index >= 0 ? index : moreIndex;
            };
            commandPluginClass.TextChanged += (_, _) => RefreshCommandEditor();
            RefreshCommandEditor();

            var commandPanel = NewCardPanel(8);
            commandPanel.Children.Add(simpleOperation);
            commandPanel.Children.Add(commandHotkey);
            commandPanel.Children.Add(commandAppPicker);
            commandPanel.Children.Add(commandTypedSettings);
            operationPanel.Children.Add(NewCard(commandPanel, new Thickness(12)));
            operationPanel.Children.Add(advancedOperations);
        }
        else
        {
            var commandList = NewCardPanel(4);
            commandList.Children.Add(new TextBlock { Text = T("按顺序执行的命令", "Commands in execution order"), Style = BodyStrongTextBlockStyle });
            foreach (var command in action.Commands)
                commandList.Children.Add(NewListRow(DisplayName(command.Name), $"{PluginName(command.PluginClass)} · {(command.IsEnabled ? T("已启用", "Enabled") : T("已停用", "Disabled"))}", null));
            commandList.Children.Add(new TextBlock { Text = T("在手势列表中选择「设置命令」可编辑这些命令。", "Choose Set Command in the gesture list to edit these commands."), Opacity = 0.72, TextWrapping = TextWrapping.Wrap });
            operationPanel.Children.Add(NewCard(commandList, new Thickness(12)));
        }

        var executionOptions = NewCardPanel(8);
        executionOptions.Children.Add(NewDialogField(T("触发条件（高级，可留空）", "Trigger condition (advanced, optional)"), T("普通用法留空即可。需要限制触发位置时，可使用手指坐标表达式；例如 finger_1_start_X < 1000 表示第一根手指从屏幕左侧 1000 像素以内开始时才执行。条件不满足时不会执行动作。", "Leave this blank for normal use. Advanced users can restrict where a gesture starts with a finger-coordinate expression; for example, finger_1_start_X < 1000 runs only when the first finger starts within the leftmost 1,000 pixels. If the condition is false, the action will not run."), condition));
        executionOptions.Children.Add(activateWindow);
        operationPanel.Children.Add(new Expander
        {
            Header = T("执行设置", "Execution settings"),
            Content = executionOptions,
            HorizontalContentAlignment = HorizontalAlignment.Stretch
        });

        operationPanel.Width = ActionDialogContentWidth;
        if (originalApp is not null)
            operationPanel.Children.Insert(0, new TextBlock { Text = F("适用范围：{0}", "Applies to: {0}", ApplicationDisplayName(originalApp)), Opacity = 0.72, TextWrapping = TextWrapping.Wrap });
        operationPanel.Children.Insert(originalApp is null ? 0 : 1, enabled);

        var gestureValidation = new TextBlock { TextWrapping = TextWrapping.Wrap };
        gesturePanel.Children.Add(gestureValidation);
        bool ValidateGestureStep()
        {
            if (_trainingPipeServer.IsRunning)
            { gestureValidation.Text = T("请先完成或清除当前录制。", "Finish or clear the recording first."); return false; }
            if (!drawnPointPatterns.Any(stroke => stroke.Count >= 2) && string.IsNullOrWhiteSpace(ResolveGestureName(gesture, "")) && mouseHotkey.SelectedIndex <= 0 && string.IsNullOrWhiteSpace(continuousGestureJson.Text))
            { gestureValidation.Text = T("请先选择或绘制一个手势。", "Select or draw a gesture first."); return false; }
            return true;
        }

        var scrollOffsetsBeforeDialog = CaptureActionsPageScrollOffsets(PageHost);
        var mainScrollOffsetBeforeDialog = MainContentScrollViewer.VerticalOffset;
        bool gestureAccepted;
        try
        {
            gestureAccepted = await ConfirmDialogAsync(T("第 1 步：手势", "Step 1: Gesture"), gesturePanel, T("下一步：选择操作", "Next: Choose an action"), ValidateGestureStep);
        }
        finally { await StopEditorTrainingAsync(); }
        if (!gestureAccepted) return;

        var operationValidation = new TextBlock { TextWrapping = TextWrapping.Wrap };
        operationPanel.Children.Add(operationValidation);
        bool ValidateOperationStep()
        {
            if (GetIgnoredActionDevices(deviceSelector) == ActionDeviceAll)
            {
                triggerOptions.IsExpanded = true;
                operationValidation.Text = T("请选择至少一种触发设备。", "Select at least one input device.");
                return false;
            }
            return true;
        }
        if (!await ConfirmDialogAsync(T("第 2 步：选择操作", "Step 2: Choose an action"), operationPanel, T("保存操作", "Save action"), ValidateOperationStep))
            return;

        if (deviceSelector.Mouse.IsChecked == true && ActionMouseGestureButtonValue(mouseGestureButton) != 0)
        {
            _legacyData.UpdateOption("DrawingButton", (_legacyData.Options.DrawingButton | ActionMouseGestureButtonValue(mouseGestureButton)).ToString(CultureInfo.InvariantCulture));
            await NotifyDaemonAsync(DaemonCommand.LoadConfiguration);
        }

        var validDrawnPointPatterns = drawnPointPatterns
            .Where(pattern => pattern.Count > 0)
            .Cast<IReadOnlyList<(double X, double Y)>>()
            .ToList();
        if (recording is not null || validDrawnPointPatterns.Any(pattern => pattern.Count >= 2))
        {
            var gestureName = ResolveGestureName(gesture, name.Text);
            gestureName = _legacyData.SaveGestureStagesForAction(gestureName, action, recording?.Stages ?? [validDrawnPointPatterns]);
            SetGestureText(gesture, gestureName);
            _legacyData = LegacyDataStore.Load();
            if (originalApp is not null)
            {
                var currentApp = FindMatchingApplication(originalApp);
                var currentAction = originalActionIndex >= 0
                    ? currentApp?.Actions.ElementAtOrDefault(originalActionIndex)
                    : null;
                if (currentAction is null)
                {
                    await ShowInfoDialog(T("动作已变化", "Action changed"), T("保存手势图案后动作列表已刷新，但没有找到正在编辑的动作。请重新打开这个动作再保存。", "The action list refreshed after saving the pattern, but this action could not be found. Reopen it before saving."));
                    ReloadActionDataOnly(scrollOffsetsBeforeDialog, mainScrollOffsetBeforeDialog);
                    return;
                }

                action = currentAction;
            }
        }

        var ignoredDevices = GetIgnoredActionDevices(deviceSelector);
        var savedName = name.Text == displayName ? action.Name : name.Text;
        _legacyData.UpdateAction(action, savedName, ResolveGestureName(gesture, mouseHotkey.SelectedIndex > 0 ? "" : savedName), condition.Text, enabled.IsChecked ?? true, activateWindow.IsChecked ?? true, MouseActionValue(mouseHotkey.SelectedIndex), ignoredDevices, hotkeyJson.Text, continuousGestureJson.Text, ActionMouseGestureButtonValue(mouseGestureButton));
        if (commandAppPicker is not null)
        {
            if (commandPluginClass.Text != existingCommand?.PluginClass || commandSettings.Text != existingCommand?.Settings)
                CommitSelectedAppCommandChoice(commandAppPicker, commandPlugin, commandPluginClass, commandSettings);
            var newClass = commandPluginClass.Text.Trim();
            var newSettings = commandSettings.Text;
            // action may have been reloaded above (after saving the pattern); use its current command.
            var current = action.Commands.FirstOrDefault();
            if (current is not null)
            {
                if (!string.Equals(current.PluginClass, newClass, StringComparison.Ordinal) || !string.Equals(current.Settings, newSettings, StringComparison.Ordinal))
                {
                    var commandLabel = string.Equals(current.PluginClass, newClass, StringComparison.Ordinal) ? current.Name : CommandDisplayName(newClass, newSettings);
                    _legacyData.UpdateCommand(current, commandLabel, newClass, newSettings, current.IsEnabled);
                }
            }
            else if (ShouldCreateCommand(newClass, newSettings))
            {
                _legacyData.AddCommand(action, CommandDisplayName(newClass, newSettings), newClass, newSettings);
            }
        }
        _ = NotifyDaemonAsync(DaemonCommand.LoadGestures);
        _ = NotifyDaemonAsync(DaemonCommand.LoadApplications);
        ReloadActionDataOnly(scrollOffsetsBeforeDialog, mainScrollOffsetBeforeDialog);
    }

    private static void BindActionMouseGestureDevice(ComboBox picker, ActionDeviceSelector devices)
    {
        picker.SelectionChanged += (_, _) => { if (picker.SelectedIndex > 0) devices.Mouse.IsChecked = true; };
        devices.Mouse.Unchecked += (_, _) => picker.SelectedIndex = 0;
        if (picker.SelectedIndex > 0) devices.Mouse.IsChecked = true;
    }

    private ComboBox NewMouseCombinationPicker(int hotkey)
    {
        var picker = new ComboBox { HorizontalAlignment = HorizontalAlignment.Stretch };
        foreach (var item in new[] { IntentText("不使用", "Off"), T("滚轮前", "Wheel up"), T("滚轮后", "Wheel down"), T("左键", "Left button"), T("右键", "Right button"), T("中键", "Middle button"), T("X1 键", "X1 button"), T("X2 键", "X2 button") })
            picker.Items.Add(item);
        picker.SelectedIndex = MouseActionIndex(hotkey);
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(picker, IntentText("鼠标组合快捷键", "Mouse button combinations"));
        return picker;
    }

    private FrameworkElement NewMouseCombinationField(ComboBox secondButton, ComboBox startButton)
    {
        var prefix = new TextBlock { VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap };
        void RefreshPrefix()
        {
            prefix.Text = MouseCombinationStartText(ActionMouseGestureButtonValue(startButton)) + " +";
        }
        startButton.SelectionChanged += (_, _) => RefreshPrefix();
        RefreshPrefix();
        var row = new Grid { ColumnSpacing = 12 };
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        row.Children.Add(prefix);
        Grid.SetColumn(secondButton, 1);
        row.Children.Add(secondButton);
        return NewDialogField(IntentText("鼠标组合快捷键", "Mouse button combinations"), IntentText("按住手势启动键后，再点击所选按钮或滚动滚轮；无需绘制轨迹。", "Hold a gesture start button, then click the selected button or scroll the wheel. No drawing is needed."), row);
    }

    private string MouseCombinationStartText(int selected)
    {
        var names = string.Join(" / ", new[] { 1048576, 4194304, 2097152 }
            .Where(bit => (_legacyData.Options.DrawingButton & bit) != 0 && (selected == 0 || selected == bit))
            .Select(ActionMouseGestureButtonText));
        return names.Length == 0 ? IntentText("关", "Off") : names;
    }

    private string MouseCombinationInputText(int input) => input switch
    {
        1 => T("滚轮前", "Wheel up"),
        2 => T("滚轮后", "Wheel down"),
        8388608 => T("X1 键", "X1 button"),
        16777216 => T("X2 键", "X2 button"),
        _ => ActionMouseGestureButtonText(input)
    };

    private ComboBox NewActionMouseGestureButton(int button)
    {
        var picker = new ComboBox { HorizontalAlignment = HorizontalAlignment.Stretch };
        foreach (var text in new[] { IntentText("任意", "Any"), T("左键", "Left button"), T("中键", "Middle button"), T("右键", "Right button") }) picker.Items.Add(text);
        picker.SelectedIndex = button switch { 1048576 => 1, 4194304 => 2, 2097152 => 3, _ => 0 };
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(picker, IntentText("绘制手势使用的鼠标按键", "Mouse button for drawing gestures"));
        return picker;
    }

    private static int ActionMouseGestureButtonValue(ComboBox picker) => picker.SelectedIndex switch
    { 1 => 1048576, 2 => 4194304, 3 => 2097152, _ => 0 };

    private string ActionMouseGestureButtonText(int button) => button switch
    { 1048576 => T("左键", "Left button"), 4194304 => T("中键", "Middle button"), 2097152 => T("右键", "Right button"), _ => IntentText("任意", "Any") };

    private FrameworkElement NewGesturePickerRow(
        TextBox gesture,
        Action<LegacyGesture>? onRecordedGestureSelected = null,
        Action? onBuiltInGestureSelected = null)
    {
        var recordedButton = NewPillButton(T("选择已录制手势", "Choose a recorded gesture"), false);
        var builtInPicker = NewBuiltInGesturePicker(gesture, () =>
        {
            RefreshRecordedSelection();
            onBuiltInGestureSelected?.Invoke();
        });
        void RefreshRecordedSelection()
        {
            var selected = _legacyData.Gestures.FirstOrDefault(item => string.Equals(item.Name, ResolveGestureName(gesture, gesture.Text), StringComparison.OrdinalIgnoreCase));
            if (selected is null)
            {
                recordedButton.Content = T("选择已录制手势", "Choose a recorded gesture");
                return;
            }
            var card = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
            card.Children.Add(NewGesturePreview(selected.Name, 76, 46));
            card.Children.Add(new TextBlock { Text = GestureDisplayName(selected), VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis });
            recordedButton.Content = card;
        }
        Flyout? galleryFlyout = null;
        recordedButton.Click += (_, _) =>
        {
            galleryFlyout ??= CreateGallery();
            galleryFlyout.ShowAt(recordedButton);
        };
        Flyout CreateGallery()
        {
            var gestures = _legacyData.Gestures
                .Select(gesture => (Gesture: gesture, Name: GestureDisplayName(gesture)))
                .OrderBy(item => item.Gesture.FingerCount)
                .ThenBy(item => item.Name, StringComparer.CurrentCultureIgnoreCase).ToArray();
            var search = new TextBox { PlaceholderText = T("搜索手势", "Search gestures") };
            var textScale = new Windows.UI.ViewManagement.UISettings().TextScaleFactor;
            Flyout? flyout = null;
            var gallery = NewVirtualizedPicker<LegacyGesture>(130, 64 + (int)Math.Ceiling(60 * textScale), 390, item =>
            {
                var body = new StackPanel { Spacing = 4 };
                body.Children.Add(NewGesturePreview(item.Name, 104, 56));
                body.Children.Add(new TextBlock { Text = GestureDisplayName(item), TextWrapping = TextWrapping.Wrap, TextAlignment = TextAlignment.Center, MaxLines = 2 });
                body.Children.Add(new TextBlock { Text = CountText(item.FingerCount, L("指", "finger(s)", "指", "손가락")), FontSize = 12, Opacity = 0.65, TextAlignment = TextAlignment.Center });
                return body;
            }, GestureDisplayName, item =>
            {
                SetGestureText(gesture, item.Name);
                RefreshRecordedSelection();
                onRecordedGestureSelected?.Invoke(item);
                flyout!.Hide();
            });
            flyout = new Flyout
            {
                Placement = FlyoutPlacementMode.Bottom,
                Content = new StackPanel { Spacing = 8, Width = 418, Children = { search, gallery } }
            };
            void Filter()
            {
                var query = search.Text.Trim();
                gallery.ItemsSource = gestures.Where(item => item.Name.Contains(query, StringComparison.CurrentCultureIgnoreCase))
                    .Select(item => item.Gesture).ToArray();
            }
            search.TextChanged += (_, _) => Filter();
            Filter();
            return flyout;
        }

        var panel = new StackPanel { Spacing = 8 };
        panel.Children.Add(builtInPicker);
        panel.Children.Add(recordedButton);
        var tipTapPreview = new Border { HorizontalAlignment = HorizontalAlignment.Center };
        void RefreshTipTapPreview()
        {
            tipTapPreview.Child = NewTipTapGesturePreview(ResolveGestureName(gesture, gesture.Text), 240, 122);
            tipTapPreview.Visibility = tipTapPreview.Child is null ? Visibility.Collapsed : Visibility.Visible;
            RefreshRecordedSelection();
        }
        gesture.TextChanged += (_, _) => RefreshTipTapPreview();
        RefreshTipTapPreview();
        panel.Children.Add(tipTapPreview);
        return panel;
    }

    private ActionDeviceSelector NewActionDeviceSelector(int ignoredDevices)
    {
        var touchScreen = new CheckBox
        {
            Content = L("触摸屏", "Touchscreen", "觸控螢幕", "터치스크린"),
            IsChecked = (ignoredDevices & ActionDeviceTouchScreen) == 0
        };
        var touchPad = new CheckBox
        {
            Content = L("触控板", "Touchpad", "觸控板", "터치패드"),
            IsChecked = (ignoredDevices & ActionDeviceTouchPad) == 0
        };
        var mouse = new CheckBox
        {
            Content = L("鼠标", "Mouse", "滑鼠", "마우스"),
            IsChecked = (ignoredDevices & ActionDeviceMouse) == 0
        };
        var pen = new CheckBox
        {
            Content = L("触控笔", "Pen", "觸控筆", "펜"),
            IsChecked = (ignoredDevices & ActionDevicePen) == 0
        };

        var choices = NewCardPanel(0);
        choices.Children.Add(NewTwoColumnRow(touchScreen, touchPad, 360));
        choices.Children.Add(NewTwoColumnRow(mouse, pen, 360));
        var content = NewDialogField(
            L("触发设备", "Trigger devices", "觸發裝置", "트리거 장치"),
            L("选择可以执行这个动作的输入设备。", "Select the input devices that can run this action.", "選擇可以執行這個動作的輸入裝置。", "이 동작을 실행할 입력 장치를 선택합니다."),
            choices);
        content.Margin = new Thickness(0, 8, 0, 0);
        return new ActionDeviceSelector(content, touchScreen, touchPad, mouse, pen);
    }

    private static int GetIgnoredActionDevices(ActionDeviceSelector selector)
    {
        var allowedDevices = (selector.TouchScreen.IsChecked == true ? ActionDeviceTouchScreen : 0)
            | (selector.TouchPad.IsChecked == true ? ActionDeviceTouchPad : 0)
            | (selector.Mouse.IsChecked == true ? ActionDeviceMouse : 0)
            | (selector.Pen.IsChecked == true ? ActionDevicePen : 0);
        return ActionDeviceAll & ~allowedDevices;
    }

    private ComboBox NewRecordedGesturePicker(TextBox gesture, Action<LegacyGesture>? onGestureSelected = null)
    {
        var gestures = _legacyData.Gestures
            .OrderBy(item => item.FingerCount)
            .ThenBy(GestureDisplayName, StringComparer.CurrentCultureIgnoreCase)
            .ToArray();
        var combo = new ComboBox { Margin = new Thickness(0, 8, 0, 0) };
        combo.Items.Add(L("选择已录制手势", "Choose recorded gesture", "選擇已錄製手勢", "녹화된 제스처 선택"));
        foreach (var item in gestures)
        {
            var option = new ComboBoxItem
            {
                Content = $"{GestureDisplayName(item)} · {CountText(item.FingerCount, L("指", "finger(s)", "指", "손가락"))}"
            };
            ToolTipService.SetToolTip(option, item.Name);
            combo.Items.Add(option);
        }

        var currentGestureName = ResolveGestureName(gesture, gesture.Text);
        var selectedGestureIndex = Array.FindIndex(gestures, item =>
            string.Equals(item.Name, currentGestureName, StringComparison.OrdinalIgnoreCase));
        combo.SelectedIndex = selectedGestureIndex >= 0 ? selectedGestureIndex + 1 : 0;
        combo.SelectionChanged += (_, _) =>
        {
            var index = combo.SelectedIndex - 1;
            if (index < 0 || index >= gestures.Length)
                return;

            var selectedGesture = gestures[index];
            SetGestureText(gesture, selectedGesture.Name);
            onGestureSelected?.Invoke(selectedGesture);
        };
        return combo;
    }

    private FrameworkElement NewBuiltInGesturePicker(TextBox gesture, Action? onGestureSelected = null)
    {
        var category = new ComboBox { Header = T("选择触发方式", "Choose a trigger") };
        category.Items.Add(T("选择触发方式", "Choose a trigger"));
        category.Items.Add(L("触控板边缘", "Touchpad edge", "觸控板邊緣", "터치패드 가장자리"));
        category.Items.Add(L("触摸屏边缘", "Touchscreen edge", "觸控螢幕邊緣", "터치스크린 가장자리"));
        category.Items.Add(L("按住后轻点", "Hold, then tap", "按住後輕點", "누른 채 탭"));
        var edge = new ComboBox { Header = T("选择边缘", "Choose an edge"), Visibility = Visibility.Collapsed };
        var action = new ComboBox { Header = T("选择动作", "Choose an action"), Visibility = Visibility.Collapsed };
        var fingers = new ComboBox { Header = T("按住几指", "Fingers to hold"), Visibility = Visibility.Collapsed };
        fingers.Items.Add(T("按住 1 指", "Hold 1 finger"));
        fingers.Items.Add(T("按住 2 指", "Hold 2 fingers"));
        fingers.Items.Add(T("按住 3 指", "Hold 3 fingers"));
        var direction = new ComboBox { Header = T("轻点方向", "Tap direction"), Visibility = Visibility.Collapsed };
        bool syncing = false;
        string[] edgeNames = [
            L("上边缘", "Top edge", "上邊緣", "위쪽 가장자리"),
            L("下边缘", "Bottom edge", "下邊緣", "아래쪽 가장자리"),
            L("左边缘", "Left edge", "左邊緣", "왼쪽 가장자리"),
            L("右边缘", "Right edge", "右邊緣", "오른쪽 가장자리")];
        string[] tapDirections = [
            L("左侧", "Left", "左側", "왼쪽"),
            L("右侧", "Right", "右側", "오른쪽"),
            L("上方", "Above", "上方", "위쪽"),
            L("下方", "Below", "下方", "아래쪽")];
        void PopulateEdges()
        {
            edge.Items.Clear();
            foreach (var name in edgeNames) edge.Items.Add(name);
        }
        void PopulateActions(int edgeIndex)
        {
            action.Items.Clear();
            action.Items.Add(T("点击", "Tap"));
            if (edgeIndex < 2)
            {
                action.Items.Add(T("左滑", "Swipe left"));
                action.Items.Add(T("右滑", "Swipe right"));
            }
            else
            {
                action.Items.Add(T("上滑", "Swipe up"));
                action.Items.Add(T("下滑", "Swipe down"));
            }
        }
        int EdgeGestureIndex(int device, int edgeIndex, int actionIndex) => (device, edgeIndex, actionIndex) switch
        {
            (1, 0, 0) => 1, (1, 1, 0) => 2, (1, 2, 0) => 3, (1, 3, 0) => 4,
            (1, 0, 1) => 5, (1, 0, 2) => 6, (1, 1, 1) => 7, (1, 1, 2) => 8,
            (1, 2, 1) => 9, (1, 2, 2) => 10, (1, 3, 1) => 11, (1, 3, 2) => 12,
            (2, 0, 0) => 13, (2, 1, 0) => 14, (2, 2, 0) => 15, (2, 3, 0) => 16,
            (2, 0, 1) => 17, (2, 0, 2) => 18, (2, 1, 1) => 19, (2, 1, 2) => 20,
            (2, 2, 1) => 21, (2, 2, 2) => 22, (2, 3, 1) => 23, (2, 3, 2) => 24,
            _ => 0
        };
        void Commit()
        {
            if (syncing) return;
            var index = category.SelectedIndex switch
            {
                1 when edge.SelectedIndex >= 0 && action.SelectedIndex >= 0 => EdgeGestureIndex(1, edge.SelectedIndex, action.SelectedIndex),
                2 when edge.SelectedIndex >= 0 && action.SelectedIndex >= 0 => EdgeGestureIndex(2, edge.SelectedIndex, action.SelectedIndex),
                3 when fingers.SelectedIndex >= 0 && direction.SelectedIndex >= 0 => 25 + fingers.SelectedIndex * 4 + direction.SelectedIndex,
                _ => 0
            };
            if (index <= 0) return;
            SetGestureText(gesture, BuiltInGestureNameFromIndex(index));
            onGestureSelected?.Invoke();
        }
        void SyncFromGesture()
        {
            if (syncing) return;
            var index = BuiltInGestureIndex(ResolveGestureName(gesture, gesture.Text));
            syncing = true;
            edge.Visibility = index is >= 1 and <= 24 ? Visibility.Visible : Visibility.Collapsed;
            action.Visibility = edge.Visibility;
            fingers.Visibility = index is >= 25 and <= 36 ? Visibility.Visible : Visibility.Collapsed;
            direction.Visibility = fingers.Visibility;
            if (index is >= 1 and <= 24)
            {
                var device = index <= 12 ? 1 : 2;
                var local = device == 1 ? index : index - 12;
                var edgeIndex = local switch { 1 or 5 or 6 => 0, 2 or 7 or 8 => 1, 3 or 9 or 10 => 2, _ => 3 };
                category.SelectedIndex = device;
                PopulateEdges();
                edge.SelectedIndex = edgeIndex;
                PopulateActions(edgeIndex);
                action.SelectedIndex = local switch
                {
                    1 or 2 or 3 or 4 or 13 or 14 or 15 or 16 => 0,
                    5 or 7 or 9 or 11 or 17 or 19 or 21 or 23 => 1,
                    _ => 2
                };
            }
            else if (index is >= 25 and <= 36)
            {
                category.SelectedIndex = 3;
                fingers.SelectedIndex = (index - 25) / 4;
                direction.SelectedIndex = (index - 25) % 4;
            }
            else
            {
                category.SelectedIndex = 0;
            }
            syncing = false;
        }
        foreach (var item in tapDirections) direction.Items.Add(item);
        category.SelectionChanged += (_, _) =>
        {
            if (syncing) return;
            edge.Visibility = category.SelectedIndex is 1 or 2 ? Visibility.Visible : Visibility.Collapsed;
            action.Visibility = Visibility.Collapsed;
            fingers.Visibility = category.SelectedIndex == 3 ? Visibility.Visible : Visibility.Collapsed;
            direction.Visibility = Visibility.Collapsed;
            if (category.SelectedIndex is 1 or 2)
            {
                PopulateEdges();
                edge.SelectedIndex = 0;
                PopulateActions(0);
                action.SelectedIndex = 0;
                action.Visibility = Visibility.Visible;
                Commit();
            }
            else if (category.SelectedIndex == 3)
            {
                direction.Items.Clear();
                foreach (var item in tapDirections) direction.Items.Add(item);
                fingers.SelectedIndex = direction.SelectedIndex = -1;
            }
        };
        edge.SelectionChanged += (_, _) =>
        {
            if (syncing || edge.SelectedIndex < 0) return;
            PopulateActions(edge.SelectedIndex);
            action.SelectedIndex = 0;
            action.Visibility = Visibility.Visible;
            Commit();
        };
        action.SelectionChanged += (_, _) => Commit();
        fingers.SelectionChanged += (_, _) =>
        {
            if (syncing) return;
            direction.Visibility = fingers.SelectedIndex >= 0 ? Visibility.Visible : Visibility.Collapsed;
            Commit();
        };
        direction.SelectionChanged += (_, _) => Commit();
        gesture.TextChanged += (_, _) => SyncFromGesture();
        SyncFromGesture();
        var panel = new StackPanel { Spacing = 8 };
        panel.Children.Add(category);
        panel.Children.Add(edge);
        panel.Children.Add(action);
        panel.Children.Add(fingers);
        panel.Children.Add(direction);
        return panel;
    }

    private string ResolveGestureName(TextBox gesture, string fallback)
    {
        var text = (gesture.Text ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(text))
            return fallback;

        if (gesture.Tag is string tag &&
            (string.Equals(text, tag, StringComparison.OrdinalIgnoreCase) ||
             string.Equals(text, BuiltInGestureDisplayName(tag), StringComparison.OrdinalIgnoreCase)))
            return tag;

        for (var index = 1; index <= 36; index++)
        {
            var gestureName = BuiltInGestureNameFromIndex(index);
            if (string.Equals(text, BuiltInGestureDisplayName(gestureName), StringComparison.OrdinalIgnoreCase))
                return gestureName;
        }

        return text;
    }

    private void SetGestureText(TextBox gesture, string gestureName)
    {
        gesture.Text = BuiltInGestureDisplayName(gestureName);
        gesture.Tag = gestureName;
    }

    private string BuiltInGestureDisplayName(string gestureName)
    {
        var index = BuiltInGestureIndex(gestureName);
        if (index > 0) return BuiltInGestureDisplayNameFromIndex(index);
        var recorded = _legacyData.Gestures.FirstOrDefault(item =>
            string.Equals(item.Name, gestureName, StringComparison.OrdinalIgnoreCase));
        return recorded is null ? gestureName : GestureDisplayName(recorded);
    }

    private string BuiltInGestureDisplayNameFromIndex(int index, string fallback = "")
        => index switch
        {
            0 => L("选择内置触发方式", "Choose built-in trigger", "選擇內建觸發方式", "기본 제공 트리거 선택"),
            1 => L("触控板上边缘点击", "Touchpad top edge tap", "觸控板上邊緣點擊", "터치패드 위쪽 가장자리 탭"),
            2 => L("触控板下边缘点击", "Touchpad bottom edge tap", "觸控板下邊緣點擊", "터치패드 아래쪽 가장자리 탭"),
            3 => L("触控板左边缘点击", "Touchpad left edge tap", "觸控板左邊緣點擊", "터치패드 왼쪽 가장자리 탭"),
            4 => L("触控板右边缘点击", "Touchpad right edge tap", "觸控板右邊緣點擊", "터치패드 오른쪽 가장자리 탭"),
            5 => L("触控板上边缘左滑", "Touchpad top edge swipe left", "觸控板上邊緣左滑", "터치패드 위쪽 가장자리 왼쪽 스와이프"),
            6 => L("触控板上边缘右滑", "Touchpad top edge swipe right", "觸控板上邊緣右滑", "터치패드 위쪽 가장자리 오른쪽 스와이프"),
            7 => L("触控板下边缘左滑", "Touchpad bottom edge swipe left", "觸控板下邊緣左滑", "터치패드 아래쪽 가장자리 왼쪽 스와이프"),
            8 => L("触控板下边缘右滑", "Touchpad bottom edge swipe right", "觸控板下邊緣右滑", "터치패드 아래쪽 가장자리 오른쪽 스와이프"),
            9 => L("触控板左边缘上滑", "Touchpad left edge swipe up", "觸控板左邊緣上滑", "터치패드 왼쪽 가장자리 위로 스와이프"),
            10 => L("触控板左边缘下滑", "Touchpad left edge swipe down", "觸控板左邊緣下滑", "터치패드 왼쪽 가장자리 아래로 스와이프"),
            11 => L("触控板右边缘上滑", "Touchpad right edge swipe up", "觸控板右邊緣上滑", "터치패드 오른쪽 가장자리 위로 스와이프"),
            12 => L("触控板右边缘下滑", "Touchpad right edge swipe down", "觸控板右邊緣下滑", "터치패드 오른쪽 가장자리 아래로 스와이프"),
            13 => L("触摸屏上边缘点击", "Touchscreen top edge tap", "觸控螢幕上邊緣點擊", "터치스크린 위쪽 가장자리 탭"),
            14 => L("触摸屏下边缘点击", "Touchscreen bottom edge tap", "觸控螢幕下邊緣點擊", "터치스크린 아래쪽 가장자리 탭"),
            15 => L("触摸屏左边缘点击", "Touchscreen left edge tap", "觸控螢幕左邊緣點擊", "터치스크린 왼쪽 가장자리 탭"),
            16 => L("触摸屏右边缘点击", "Touchscreen right edge tap", "觸控螢幕右邊緣點擊", "터치스크린 오른쪽 가장자리 탭"),
            17 => L("触摸屏上边缘左滑", "Touchscreen top edge swipe left", "觸控螢幕上邊緣左滑", "터치스크린 위쪽 가장자리 왼쪽 스와이프"),
            18 => L("触摸屏上边缘右滑", "Touchscreen top edge swipe right", "觸控螢幕上邊緣右滑", "터치스크린 위쪽 가장자리 오른쪽 스와이프"),
            19 => L("触摸屏下边缘左滑", "Touchscreen bottom edge swipe left", "觸控螢幕下邊緣左滑", "터치스크린 아래쪽 가장자리 왼쪽 스와이프"),
            20 => L("触摸屏下边缘右滑", "Touchscreen bottom edge swipe right", "觸控螢幕下邊緣右滑", "터치스크린 아래쪽 가장자리 오른쪽 스와이프"),
            21 => L("触摸屏左边缘上滑", "Touchscreen left edge swipe up", "觸控螢幕左邊緣上滑", "터치스크린 왼쪽 가장자리 위로 스와이프"),
            22 => L("触摸屏左边缘下滑", "Touchscreen left edge swipe down", "觸控螢幕左邊緣下滑", "터치스크린 왼쪽 가장자리 아래로 스와이프"),
            23 => L("触摸屏右边缘上滑", "Touchscreen right edge swipe up", "觸控螢幕右邊緣上滑", "터치스크린 오른쪽 가장자리 위로 스와이프"),
            24 => L("触摸屏右边缘下滑", "Touchscreen right edge swipe down", "觸控螢幕右邊緣下滑", "터치스크린 오른쪽 가장자리 아래로 스와이프"),
            25 => L("按住 1 指 · 左侧轻点", "Hold 1 · tap left", "按住 1 指 · 左側輕點", "1개 유지 · 왼쪽 탭"),
            26 => L("按住 1 指 · 右侧轻点", "Hold 1 · tap right", "按住 1 指 · 右側輕點", "1개 유지 · 오른쪽 탭"),
            27 => L("按住 1 指 · 上方轻点", "Hold 1 · tap above", "按住 1 指 · 上方輕點", "1개 유지 · 위쪽 탭"),
            28 => L("按住 1 指 · 下方轻点", "Hold 1 · tap below", "按住 1 指 · 下方輕點", "1개 유지 · 아래쪽 탭"),
            29 => L("按住 2 指 · 左侧轻点", "Hold 2 · tap left", "按住 2 指 · 左側輕點", "2개 유지 · 왼쪽 탭"),
            30 => L("按住 2 指 · 右侧轻点", "Hold 2 · tap right", "按住 2 指 · 右側輕點", "2개 유지 · 오른쪽 탭"),
            31 => L("按住 2 指 · 上方轻点", "Hold 2 · tap above", "按住 2 指 · 上方輕點", "2개 유지 · 위쪽 탭"),
            32 => L("按住 2 指 · 下方轻点", "Hold 2 · tap below", "按住 2 指 · 下方輕點", "2개 유지 · 아래쪽 탭"),
            33 => L("按住 3 指 · 左侧轻点", "Hold 3 · tap left", "按住 3 指 · 左側輕點", "3개 유지 · 왼쪽 탭"),
            34 => L("按住 3 指 · 右侧轻点", "Hold 3 · tap right", "按住 3 指 · 右側輕點", "3개 유지 · 오른쪽 탭"),
            35 => L("按住 3 指 · 上方轻点", "Hold 3 · tap above", "按住 3 指 · 上方輕點", "3개 유지 · 위쪽 탭"),
            36 => L("按住 3 指 · 下方轻点", "Hold 3 · tap below", "按住 3 指 · 下方輕點", "3개 유지 · 아래쪽 탭"),
            _ => fallback
        };

    private static int BuiltInGestureIndex(string gestureName)
        => gestureName switch
        {
            TouchPadEdgeTopGesture => 1,
            TouchPadEdgeBottomGesture => 2,
            TouchPadEdgeLeftGesture => 3,
            TouchPadEdgeRightGesture => 4,
            TouchPadEdgeTopLeftGesture => 5,
            TouchPadEdgeTopRightGesture => 6,
            TouchPadEdgeBottomLeftGesture => 7,
            TouchPadEdgeBottomRightGesture => 8,
            TouchPadEdgeLeftUpGesture => 9,
            TouchPadEdgeLeftDownGesture => 10,
            TouchPadEdgeRightUpGesture => 11,
            TouchPadEdgeRightDownGesture => 12,
            TouchScreenEdgeTopGesture => 13,
            TouchScreenEdgeBottomGesture => 14,
            TouchScreenEdgeLeftGesture => 15,
            TouchScreenEdgeRightGesture => 16,
            TouchScreenEdgeTopLeftGesture => 17,
            TouchScreenEdgeTopRightGesture => 18,
            TouchScreenEdgeBottomLeftGesture => 19,
            TouchScreenEdgeBottomRightGesture => 20,
            TouchScreenEdgeLeftUpGesture => 21,
            TouchScreenEdgeLeftDownGesture => 22,
            TouchScreenEdgeRightUpGesture => 23,
            TouchScreenEdgeRightDownGesture => 24,
            "TouchPadTipTap.Left" => 25,
            "TouchPadTipTap.Right" => 26,
            "TouchPadTipTap.Up" => 27,
            "TouchPadTipTap.Down" => 28,
            "TouchPadTipTap.Hold2.Left" => 29,
            "TouchPadTipTap.Hold2.Right" => 30,
            "TouchPadTipTap.Hold2.Up" => 31,
            "TouchPadTipTap.Hold2.Down" => 32,
            "TouchPadTipTap.Hold3.Left" => 33,
            "TouchPadTipTap.Hold3.Right" => 34,
            "TouchPadTipTap.Hold3.Up" => 35,
            "TouchPadTipTap.Hold3.Down" => 36,
            _ => 0
        };

    private static string BuiltInGestureNameFromIndex(int index)
        => index switch
        {
            1 => TouchPadEdgeTopGesture,
            2 => TouchPadEdgeBottomGesture,
            3 => TouchPadEdgeLeftGesture,
            4 => TouchPadEdgeRightGesture,
            5 => TouchPadEdgeTopLeftGesture,
            6 => TouchPadEdgeTopRightGesture,
            7 => TouchPadEdgeBottomLeftGesture,
            8 => TouchPadEdgeBottomRightGesture,
            9 => TouchPadEdgeLeftUpGesture,
            10 => TouchPadEdgeLeftDownGesture,
            11 => TouchPadEdgeRightUpGesture,
            12 => TouchPadEdgeRightDownGesture,
            13 => TouchScreenEdgeTopGesture,
            14 => TouchScreenEdgeBottomGesture,
            15 => TouchScreenEdgeLeftGesture,
            16 => TouchScreenEdgeRightGesture,
            17 => TouchScreenEdgeTopLeftGesture,
            18 => TouchScreenEdgeTopRightGesture,
            19 => TouchScreenEdgeBottomLeftGesture,
            20 => TouchScreenEdgeBottomRightGesture,
            21 => TouchScreenEdgeLeftUpGesture,
            22 => TouchScreenEdgeLeftDownGesture,
            23 => TouchScreenEdgeRightUpGesture,
            24 => TouchScreenEdgeRightDownGesture,
            25 => "TouchPadTipTap.Left",
            26 => "TouchPadTipTap.Right",
            27 => "TouchPadTipTap.Up",
            28 => "TouchPadTipTap.Down",
            29 => "TouchPadTipTap.Hold2.Left",
            30 => "TouchPadTipTap.Hold2.Right",
            31 => "TouchPadTipTap.Hold2.Up",
            32 => "TouchPadTipTap.Hold2.Down",
            33 => "TouchPadTipTap.Hold3.Left",
            34 => "TouchPadTipTap.Hold3.Right",
            35 => "TouchPadTipTap.Hold3.Up",
            36 => "TouchPadTipTap.Hold3.Down",
            _ => string.Empty
        };

    private async Task DeleteActionAsync(LegacyApplication app, LegacyAction action)
    {
        if (!await ConfirmDialogAsync(
                DeleteConfirmationTitle(),
                string.Format(
                    CultureInfo.CurrentCulture,
                    L("确定删除动作 {0}？", "Delete action {0}?", "確定刪除動作 {0}？", "{0} 동작을 삭제하시겠습니까?"),
                    action.Name),
                DeleteButtonText()))
            return;
        _legacyData.DeleteAction(app, action);
        ReloadData();
    }

    private async Task AddCommandAsync(LegacyAction action)
    {
        var name = new TextBox { PlaceholderText = IntentText("名称", "Name"), Text = PluginName("GestureSign.CorePlugins.HotKey.HotKeyPlugin") };
        var plugin = new ComboBox { Margin = new Thickness(0, 8, 0, 0), SelectedIndex = 0 };
        AddPluginItems(plugin);
        var pluginDescription = NewPluginDescriptionTextBlock();
        var pluginClass = new TextBox { PlaceholderText = IntentText("自定义插件", "Custom Plugin"), Text = PluginClassFromIndex(0), Margin = new Thickness(0, 8, 0, 0) };
        var settings = new TextBox { PlaceholderText = "JSON", Margin = new Thickness(0, 8, 0, 0), TextWrapping = TextWrapping.Wrap };
        var hotkey = NewHotKeyCommandEditor(settings, "");
        var appPicker = NewCommandAppPicker(plugin, pluginClass, settings);
        var typedSettings = NewTypedCommandSettingsEditor(pluginClass, settings);
        void UpdateEditor()
        {
            var pluginClassValue = PluginClassFromIndex(plugin.SelectedIndex);
            pluginClass.Text = pluginClassValue;
            if (!pluginClassValue.Contains("HotKey", StringComparison.OrdinalIgnoreCase) && string.IsNullOrWhiteSpace(settings.Text))
                settings.Text = PluginSettingsTemplate(pluginClassValue);
            UpdateCommandEditorVisibility(pluginClassValue, pluginClass, hotkey, settings, appPicker);
            UpdatePluginDescription(pluginDescription, pluginClassValue);
            UpdateTypedCommandSettingsEditor(typedSettings, pluginClassValue, settings.Text);
        }
        plugin.SelectionChanged += (_, _) =>
        {
            var pluginClassValue = PluginClassFromIndex(plugin.SelectedIndex);
            pluginClass.Text = pluginClassValue;
            settings.Text = pluginClassValue.Contains("HotKey", StringComparison.OrdinalIgnoreCase) ? "" : PluginSettingsTemplate(pluginClass.Text);
            UpdateDefaultCommandName(name, pluginClassValue);
            UpdateCommandEditorVisibility(pluginClassValue, pluginClass, hotkey, settings, appPicker);
            UpdatePluginDescription(pluginDescription, pluginClassValue);
            UpdateTypedCommandSettingsEditor(typedSettings, pluginClassValue, settings.Text);
        };
        var panel = NewCardPanel(0);
        panel.MinWidth = ActionDialogContentWidth;
        panel.Children.Add(name);
        panel.Children.Add(plugin);
        panel.Children.Add(pluginDescription);
        panel.Children.Add(pluginClass);
        panel.Children.Add(hotkey);
        panel.Children.Add(appPicker);
        panel.Children.Add(typedSettings);
        panel.Children.Add(settings);
        UpdateEditor();
        if (!await ConfirmDialogAsync(IntentText("添加命令", "Add command") + " · " + action.Name, panel, IntentText("添加命令", "Add command")))
            return;

        CommitSelectedAppCommandChoice(appPicker, plugin, pluginClass, settings);
        _legacyData.AddCommand(action, name.Text, pluginClass.Text, settings.Text);
        _ = NotifyDaemonAsync(DaemonCommand.LoadApplications);
        ReloadActionDataOnly();
    }

    private async Task SetCommandAsync(LegacyAction action)
    {
        await ManageCommandsAsync(action);
    }

    /// <summary>Name for a command: the library action's name for a library command, otherwise the operation name.</summary>
    private string CommandDisplayName(string pluginClass, string settings)
    {
        if (string.Equals(pluginClass, LibraryActionPluginClass, StringComparison.Ordinal))
        {
            EnsureRadialConfig();
            var id = JsonStringValue(settings, "ActionId", "");
            var libraryAction = _radialConfig!.FindAction(id);
            if (!string.IsNullOrWhiteSpace(libraryAction?.Name))
                return libraryAction!.Name;
        }
        return PluginName(pluginClass);
    }

    private async Task EditCommandAsync(LegacyCommand command)
    {
        var displayName = DisplayName(command.Name);
        var name = new TextBox { PlaceholderText = IntentText("名称", "Name"), Text = displayName };
        var plugin = new ComboBox { Margin = new Thickness(0, 8, 0, 0), SelectedIndex = PluginIndex(command.PluginClass) };
        AddPluginItems(plugin);
        plugin.SelectedIndex = PluginIndex(command.PluginClass);
        var pluginDescription = NewPluginDescriptionTextBlock();
        var pluginClass = new TextBox { PlaceholderText = IntentText("自定义插件", "Custom Plugin"), Text = command.PluginClass, Margin = new Thickness(0, 8, 0, 0) };
        var settings = new TextBox { PlaceholderText = "JSON", Text = command.Settings, Margin = new Thickness(0, 8, 0, 0), TextWrapping = TextWrapping.Wrap };
        var hotkey = NewHotKeyCommandEditor(settings, command.Settings);
        var appPicker = NewCommandAppPicker(plugin, pluginClass, settings);
        var typedSettings = NewTypedCommandSettingsEditor(pluginClass, settings);
        plugin.SelectionChanged += (_, _) =>
        {
            var knownClass = PluginClassFromIndex(plugin.SelectedIndex);
            if (!string.IsNullOrWhiteSpace(knownClass))
                pluginClass.Text = knownClass;
            settings.Text = PluginSettingsTemplate(pluginClass.Text);
            UpdateCommandEditorVisibility(pluginClass.Text, pluginClass, hotkey, settings, appPicker);
            UpdatePluginDescription(pluginDescription, pluginClass.Text);
            UpdateTypedCommandSettingsEditor(typedSettings, pluginClass.Text, settings.Text);
        };
        var enabled = new CheckBox { Content = IntentText("启用", "Enabled"), IsChecked = command.IsEnabled, Margin = new Thickness(0, 8, 0, 0) };
        var panel = NewCardPanel(0);
        panel.MinWidth = ActionDialogContentWidth;
        panel.Children.Add(name);
        panel.Children.Add(plugin);
        panel.Children.Add(pluginDescription);
        panel.Children.Add(pluginClass);
        panel.Children.Add(hotkey);
        panel.Children.Add(appPicker);
        panel.Children.Add(typedSettings);
        panel.Children.Add(settings);
        panel.Children.Add(enabled);
        UpdateCommandEditorVisibility(command.PluginClass, pluginClass, hotkey, settings, appPicker);
        UpdatePluginDescription(pluginDescription, command.PluginClass);
        UpdateTypedCommandSettingsEditor(typedSettings, command.PluginClass, settings.Text);
        if (!await ConfirmDialogAsync(IntentText("编辑", "Edit") + " · " + displayName, panel, IntentText("保存", "Save")))
            return;

        CommitSelectedAppCommandChoice(appPicker, plugin, pluginClass, settings);
        _legacyData.UpdateCommand(command, name.Text == displayName ? command.Name : name.Text, pluginClass.Text, settings.Text, enabled.IsChecked ?? true);
        _ = NotifyDaemonAsync(DaemonCommand.LoadApplications);
        ReloadActionDataOnly();
    }

    private async Task DeleteCommandAsync(LegacyAction action, LegacyCommand command)
    {
        if (!await ConfirmDialogAsync(
                DeleteConfirmationTitle(),
                string.Format(
                    CultureInfo.CurrentCulture,
                    L("确定删除命令 {0}？", "Delete command {0}?", "確定刪除命令 {0}？", "{0} 명령을 삭제하시겠습니까?"),
                    command.Name),
                DeleteButtonText()))
            return;
        _legacyData.DeleteCommand(action, command);
        _ = NotifyDaemonAsync(DaemonCommand.LoadApplications);
        ReloadActionDataOnly();
    }

    private FrameworkElement NewHotKeyCommandEditor(TextBox settings, string existingSettings, bool includeClear = false)
    {
        var panel = new StackPanel { Spacing = 8 };
        var recorder = NewHotKeyRecorder(settings, existingSettings);
        panel.Children.Add(recorder);
        var windowsReserved = new InfoBar
        {
            IsClosable = false,
            Severity = InfoBarSeverity.Warning,
            Message = L("Ctrl+Alt+Delete 是 Windows 安全快捷键，无法用手势发送。", "Ctrl+Alt+Delete is reserved by Windows and cannot be sent by a gesture.", "Ctrl+Alt+Delete 是 Windows 安全快速鍵，無法用手勢傳送。", "Ctrl+Alt+Delete는 Windows 보안 단축키로 제스처에서 보낼 수 없습니다."),
            IsOpen = IsSecureAttentionCommand(existingSettings)
        };
        panel.Children.Add(windowsReserved);
        var keys = new Grid { ColumnSpacing = 8 };
        var codes = new[] {162, 163, 91, 92};
        for (int index = 0; index < codes.Length; index++)
        {
            int code = codes[index];
            keys.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            string label = KeyDisplayName(code) + " + …";
            var button = new Button { Content = label, HorizontalAlignment = HorizontalAlignment.Stretch };
            string accessibleName = T("发送快捷键", "Send Hotkey") + " · " + label;
            Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(button, accessibleName);
            ToolTipService.SetToolTip(button, accessibleName);
            button.Click += (_, _) =>
            {
                recorder.Focus(FocusState.Programmatic);
                StartHotKeyRecording(recorder, settings, true, presetModifiers: new[] { code });
            };
            Grid.SetColumn(button, index);
            keys.Children.Add(button);
        }
        panel.Children.Add(keys);
        if (includeClear)
        {
            var clear = new Button { Content = T("清除", "Clear") };
            clear.Click += (_, _) => { StopHotKeyRecording(); settings.Text = ""; recorder.Text = ""; };
            panel.Children.Add(clear);
        }
        settings.TextChanged += (_, _) =>
        {
            if (!ReferenceEquals(_activeHotKeyRecorder, recorder)) recorder.Text = HotKeyDisplayText(settings.Text);
            windowsReserved.IsOpen = IsSecureAttentionCommand(settings.Text);
        };
        return panel;
    }

    private static bool IsSecureAttentionCommand(string settings)
    {
        if (string.IsNullOrWhiteSpace(settings)) return false;
        try
        {
            if (JsonNode.Parse(settings) is not JsonObject root) return false;
            int Mask(string key, int flag) => root[key]?.GetValue<bool>() == true ? flag : 0;
            static int[] ReadCodes(JsonNode? node) => node is JsonArray array
                ? array.Select(value => value?.GetValue<int>() ?? 0).ToArray()
                : node is JsonValue scalar && scalar.TryGetValue<int>(out var code) ? new[] { code } : Array.Empty<int>();
            int mask = Mask("Alt", 1) | Mask("Control", 2) | Mask("Shift", 4) | Mask("Windows", 8);
            return GestureSign.Shortcuts.ShortcutKeys.IsSecureAttentionShortcut(mask,
                ReadCodes(root["ModifierKeyCodes"]), ReadCodes(root["KeyCode"]));
        }
        catch (System.Text.Json.JsonException) { return false; }
        catch (InvalidOperationException) { return false; }
        catch (FormatException) { return false; }
    }

    private TextBox NewHotKeyRecorder(TextBox settings, string existingSettings, bool usesArrayKeyCode = true, Action<string>? onRecorded = null)
    {
        var recorder = new TextBox
        {
            PlaceholderText = L("单击这里，然后直接按下快捷键", "Click here, then press the shortcut", "按一下這裡，然後直接按下快速鍵", "여기를 클릭한 뒤 단축키를 누르세요"),
            Text = HotKeyDisplayText(existingSettings),
            Margin = new Thickness(0, 8, 0, 0),
            IsReadOnly = true
        };
        // Key names are standard keyboard legends, so they remain recognizable in every UI language.
        var menu = new MenuFlyout();
        foreach (int code in new[] {17, 162, 163, 18, 164, 165, 16, 160, 161, 91, 92})
        {
            var item = new MenuFlyoutItem { Text = KeyDisplayName(code) + " ↓↑" };
            item.Click += (_, _) =>
            {
                StopHotKeyRecording();
                string json = usesArrayKeyCode ? HotKeySettingsJson(false, false, false, false, code) : ActionHotKeySettingsJson(false, false, false, false, code);
                settings.Text = json;
                recorder.Text = HotKeyDisplayText(json);
                onRecorded?.Invoke(json);
            };
            menu.Items.Add(item);
        }
        var generic = new MenuFlyoutItem { Text = "Ctrl / Alt / Shift / Win" };
        generic.Click += (_, _) =>
        {
            StopHotKeyRecording();
            if (string.IsNullOrWhiteSpace(settings.Text) || JsonNode.Parse(settings.Text) is not JsonObject root) return;
            root.Remove("ModifierKeyCodes");
            if (root["KeyCode"] is JsonArray keys && keys.Count == 1 && keys[0] is not null)
            {
                int code = keys[0]!.GetValue<int>();
                if (code >= 160 && code <= 165) keys[0] = code <= 161 ? 16 : code <= 163 ? 17 : 18;
            }
            else if (root["KeyCode"] is JsonValue value && value.TryGetValue<int>(out int code) && code >= 160 && code <= 165)
                root["KeyCode"] = code <= 161 ? 16 : code <= 163 ? 17 : 18;
            string json = root.ToJsonString();
            settings.Text = json;
            recorder.Text = HotKeyDisplayText(json);
            onRecorded?.Invoke(json);
        };
        menu.Items.Add(new MenuFlyoutSeparator());
        menu.Items.Add(generic);
        recorder.ContextFlyout = menu;
        recorder.GotFocus += (_, _) => StartHotKeyRecording(recorder, settings, usesArrayKeyCode, onRecorded);
        recorder.LostFocus += (_, _) =>
        {
            if (ReferenceEquals(_activeHotKeyRecorder, recorder) && recorder.FocusState == FocusState.Unfocused)
                StopHotKeyRecording();
        };
        return recorder;
    }
}
