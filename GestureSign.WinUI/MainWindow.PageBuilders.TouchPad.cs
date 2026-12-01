using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Media;
using Windows.UI;

namespace GestureSign.WinUI;

public sealed partial class MainWindow
{
    private enum TouchPadEdgeMarker { None, Horizontal, Vertical }
    private sealed record TouchPadEdgeZone(string Title, TouchPadEdgeMarker Marker, IReadOnlyList<TouchPadEdgeAction> Actions);
    private sealed record TouchPadEdgeAction(string Title, string GestureName, string? DialogTitle = null);
    private readonly HashSet<string> _expandedEdgeSections = new(StringComparer.Ordinal);

    private UIElement BuildTouchPadPageCore()
    {
        var root = NewSection();
        root.Children.Add(NewSettingsGroupColumns(L("边缘动作", "Edge actions", "邊緣動作", "가장자리 동작"),
        [
            NewToggleRow(L("启用触控板手势", "Enable touchpad gestures", "啟用觸控板手勢", "터치패드 제스처 사용"), _legacyData.Options.RegisterTouchPad, "RegisterTouchPad"),
            NewToggleRow(L("优先使用 Windows 触控板系统手势", "Prefer Windows touchpad gestures", "優先使用 Windows 觸控板系統手勢", "Windows 터치패드 시스템 제스처 우선 사용"), _legacyData.Options.PreferWindowsTouchPadGestures, "PreferWindowsTouchPadGestures", subtitle: T("开启后优先保留 Windows 自带的多指触控板操作；想让 GestureSign 识别这些手势时可关闭。", "Keeps Windows multi-finger touchpad gestures in preference. Turn it off when you want GestureSign to recognize those gestures."))
        ]));

        root.Children.Add(NewInfoSection(
            L("怎么用边缘动作？", "How edge actions work", "如何使用邊緣動作？", "가장자리 동작 사용법"),
            T("在触控板或触摸屏最外侧点击或滑动，就能触发对应动作。点下方示意图中的按钮来设置动作。屏幕中央的普通手势不受影响。", "Tap or swipe at the outer edge of a touchpad or touchscreen to run an action. Select a button below to set it up. Regular gestures in the middle of the screen are unaffected."),
            T("边缘点击和滑动的设置方法。", "How to set up edge taps and swipes.")));
        root.Children.Add(MarkSearchTarget(NewTipTapCard(), "tiptap"));
        root.Children.Add(NewEdgeSettingsExpander("touchpad-map",
            L("触控板边缘", "Touchpad edges", "觸控板邊緣", "터치패드 가장자리"),
            T("4 个方向 · 点击或滑动", "4 edges · tap or swipe"), () => NewEdgeMap(TouchPadEdges(), NewTouchPadCenter())));
        root.Children.Add(NewEdgeSettingsExpander("touchscreen-map",
            L("触摸屏边缘", "Touchscreen edges", "觸控螢幕邊緣", "터치스크린 가장자리"),
            T("4 个方向 · 点击或滑动", "4 edges · tap or swipe"), () => NewEdgeMap(TouchScreenEdges(), NewTouchScreenCenter())));
        root.Children.Add(NewEdgeSettingsExpander("desktop-wheel-map",
            T("鼠标 · 显示器边缘滚轮", "Mouse · monitor edge wheel"),
            T("4 个方向 · 上下滚动", "4 edges · scroll up or down"), NewDesktopEdgeWheelCard));
        return root;
    }

    private FrameworkElement NewEdgeSettingsExpander(string key, string title, string summary, Func<FrameworkElement> createContent)
    {
        var header = new StackPanel { Spacing = 2 };
        header.Children.Add(new TextBlock { Text = title, Style = BodyStrongTextBlockStyle, TextWrapping = TextWrapping.Wrap });
        header.Children.Add(new TextBlock { Text = summary, FontSize = 12, Opacity = 0.68, TextWrapping = TextWrapping.Wrap });
        var expander = new Expander
        {
            Header = header,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            HorizontalContentAlignment = HorizontalAlignment.Stretch
        };
        AutomationProperties.SetName(expander, title);
        expander.Expanding += (_, _) =>
        {
            expander.Content ??= createContent();
            _expandedEdgeSections.Add(key);
        };
        if (_expandedEdgeSections.Contains(key))
            expander.IsExpanded = true;
        expander.Collapsed += (_, _) => _expandedEdgeSections.Remove(key);
        return MarkSearchTarget(expander, key);
    }

    private FrameworkElement NewInfoSection(string title, string message, string summary, string? example = null)
    {
        var row = new Grid { ColumnSpacing = 8 };
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        row.Children.Add(new TextBlock { Text = title, Style = BodyStrongTextBlockStyle, VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap });
        var info = new Button
        {
            Content = new FontIcon { Glyph = "\uE946", FontSize = 14 },
            Width = 32,
            Height = 32,
            Padding = new Thickness(0),
            VerticalAlignment = VerticalAlignment.Center
        };
        AutomationProperties.SetName(info, T("说明", "Information"));
        AutomationProperties.SetHelpText(info, summary);
        ToolTipService.SetToolTip(info, summary);
        var body = new StackPanel { Spacing = 8, MaxWidth = 340 };
        body.Children.Add(new TextBlock { Text = summary, FontSize = 13, Opacity = 0.74, TextWrapping = TextWrapping.Wrap });
        body.Children.Add(new TextBlock { Text = message, TextWrapping = TextWrapping.Wrap });
        if (!string.IsNullOrWhiteSpace(example))
            body.Children.Add(new TextBlock { Text = example, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 0) });
        var flyout = new Flyout
        {
            Placement = FlyoutPlacementMode.Bottom,
            Content = NewVerticalScrollViewer(body, 320)
        };
        info.Flyout = flyout;
        Grid.SetColumn(info, 1);
        row.Children.Add(info);
        return row;
    }

    /// <summary>A settings group whose rows sit side by side in a wide window and stack in a narrow one.</summary>
    private FrameworkElement NewSettingsGroupColumns(string title, FrameworkElement[] rows, double twoColumnWidth = 640)
    {
        var panel = NewCardPanel(0);
        panel.Children.Add(new TextBlock { Text = title, Style = BodyStrongTextBlockStyle, Margin = new Thickness(0, 0, 0, 12) });
        var grid = new Grid { ColumnSpacing = 24 };
        foreach (var row in rows)
            grid.Children.Add(row);
        int? columns = null;
        void Arrange(double width)
        {
            var next = width >= twoColumnWidth ? 2 : 1;
            if (columns == next) return;
            columns = next;
            grid.ColumnDefinitions.Clear();
            grid.RowDefinitions.Clear();
            for (var i = 0; i < next; i++)
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            for (var i = 0; i < (rows.Length + next - 1) / next; i++)
                grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            for (var i = 0; i < rows.Length; i++)
            {
                Grid.SetColumn(rows[i], i % next);
                Grid.SetRow(rows[i], i / next);
                rows[i].VerticalAlignment = VerticalAlignment.Top;
            }
        }
        grid.SizeChanged += (_, e) => Arrange(e.NewSize.Width);
        Arrange(double.PositiveInfinity);
        panel.Children.Add(grid);
        return NewCard(panel);
    }

    private int _tipTapHeldCount = 1;

    private FrameworkElement NewTipTapCard()
    {
        var panel = NewCardPanel(12);
        panel.Children.Add(NewInfoSection(
            L("按住后轻点", "Hold, then tap", "按住後輕點", "누른 채 탭"),
            T("按住 1～3 指，再用另一根手指在旁边轻点；不用画轨迹。保持按住可重复触发。", "Hold 1–3 fingers, then tap beside them with another finger; no drawing is needed. Keep holding to repeat."),
            T("不用画轨迹的触控板手势。", "A touchpad gesture with no drawing."),
            T("例如：按住 2 指，右侧轻点 → 下一标签页", "Example: hold two fingers, tap right → next tab")));
        var fingers = NewInlineComboBox([
            L("按住 1 指 + 1 指轻点", "Hold 1 + tap 1", "按住 1 指 + 1 指輕點", "1개 유지 + 1개 탭"),
            L("按住 2 指 + 1 指轻点", "Hold 2 + tap 1", "按住 2 指 + 1 指輕點", "2개 유지 + 1개 탭"),
            L("按住 3 指 + 1 指轻点", "Hold 3 + tap 1", "按住 3 指 + 1 指輕點", "3개 유지 + 1개 탭")], _tipTapHeldCount - 1);
        fingers.Header = L("选择要配置的手指组合", "Choose a combination to configure", "選擇要設定的手指組合", "설정할 조합");
        panel.Children.Add(fingers);
        var buttons = new Grid { ColumnSpacing = 8, RowSpacing = 8 };
        for (var i = 0; i < 2; i++)
        {
            buttons.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            buttons.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        }
        void RefreshTipTapButtons()
        {
            buttons.Children.Clear();
            var directions = new[] { "Left", "Right", "Up", "Down" };
            for (var i = 0; i < directions.Length; i++)
            {
                var name = _tipTapHeldCount == 1 ? $"TouchPadTipTap.{directions[i]}" : $"TouchPadTipTap.Hold{_tipTapHeldCount}.{directions[i]}";
                var button = NewTouchPadGestureButton(new TouchPadEdgeAction(BuiltInGestureDisplayName(name), name));
                Grid.SetColumn(button, i % 2); Grid.SetRow(button, i / 2);
                buttons.Children.Add(button);
            }
        }
        fingers.SelectionChanged += (_, _) =>
        {
            _tipTapHeldCount = Math.Clamp(fingers.SelectedIndex + 1, 1, 3);
            RefreshTipTapButtons();
        };
        RefreshTipTapButtons();
        panel.Children.Add(buttons);
        return NewCard(panel, new Thickness(14));
    }

    private FrameworkElement NewEdgeMap(
        IReadOnlyList<TouchPadEdgeZone> edges, FrameworkElement center, bool usePhysicalEdgeOrder = false)
    {
        var map = new Grid { ColumnSpacing = 12, RowSpacing = 12 };
        foreach (var width in new[] { 1d, 1.7, 1d })
            map.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(width, GridUnitType.Star) });
        foreach (var height in new[] { 150, 200, 150 })
            map.RowDefinitions.Add(new RowDefinition { Height = new GridLength(height) });
        if (usePhysicalEdgeOrder)
            map.FlowDirection = FlowDirection.LeftToRight;

        Place(NewTouchPadZone(edges[0]), 1, 0);
        Place(NewTouchPadZone(edges[2]), 0, 1);
        Place(center, 1, 1);
        Place(NewTouchPadZone(edges[3]), 2, 1);
        Place(NewTouchPadZone(edges[1]), 1, 2);
        Place(NewTouchPadMapFiller(), 0, 0);
        Place(NewTouchPadMapFiller(), 2, 0);
        Place(NewTouchPadMapFiller(), 0, 2);
        Place(NewTouchPadMapFiller(), 2, 2);

        return new Border
        {
            Background = TouchPadSurfaceBrush(),
            BorderBrush = BorderBrush(),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(12),
            Padding = new Thickness(14),
            Child = map
        };
        void Place(FrameworkElement element, int column, int row)
        {
            Grid.SetColumn(element, column);
            Grid.SetRow(element, row);
            map.Children.Add(element);
        }
    }

    private FrameworkElement NewTouchPadZone(TouchPadEdgeZone zone)
    {
        var isHorizontalZone = zone.Marker == TouchPadEdgeMarker.Horizontal;
        var orderedActions = OrderedTouchPadEdgeActions(zone, isHorizontalZone);
        var content = NewCardPanel(8);
        content.HorizontalAlignment = HorizontalAlignment.Stretch;
        content.VerticalAlignment = VerticalAlignment.Center;
        content.Children.Add(new TextBlock
        {
            Text = zone.Title,
            TextAlignment = TextAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Center,
            Style = BodyStrongTextBlockStyle
        });

        if (isHorizontalZone)
        {
            var actions = new Grid
            {
                ColumnSpacing = 10,
                HorizontalAlignment = HorizontalAlignment.Stretch
            };

            for (var index = 0; index < orderedActions.Count; index++)
            {
                actions.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                var button = NewTouchPadGestureButton(orderedActions[index]);
                Grid.SetColumn(button, index);
                actions.Children.Add(button);
            }

            content.Children.Add(actions);
        }
        else
        {
            foreach (var item in orderedActions)
                content.Children.Add(NewTouchPadGestureButton(item));
        }

        return new Border
        {
            Background = TouchPadZoneBrush(zone.Actions.Any(item => GetGlobalTouchPadAction(item.GestureName)?.IsEnabled == true)),
            BorderBrush = BorderBrush(),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(8),
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Stretch,
            Child = content
        };
    }

    private static IReadOnlyList<TouchPadEdgeAction> OrderedTouchPadEdgeActions(TouchPadEdgeZone zone, bool isHorizontalZone)
    {
        if (zone.Actions.Count != 3)
            return zone.Actions;

        var tap = zone.Actions.FirstOrDefault(action => action.GestureName.Count(ch => ch == '.') == 1);
        if (tap is null)
            return zone.Actions;

        var first = zone.Actions.FirstOrDefault(action =>
            action != tap &&
            action.GestureName.EndsWith(isHorizontalZone ? ".Left" : ".Up", StringComparison.OrdinalIgnoreCase));
        var last = zone.Actions.FirstOrDefault(action =>
            action != tap &&
            action.GestureName.EndsWith(isHorizontalZone ? ".Right" : ".Down", StringComparison.OrdinalIgnoreCase));

        return first is not null && last is not null
            ? new[] { first, tap, last }
            : zone.Actions;
    }

    private Button NewTouchPadGestureButton(TouchPadEdgeAction item)
    {
        var action = GetGlobalTouchPadAction(item.GestureName);
        var command = action?.Commands.FirstOrDefault();
        var title = new TextBlock
        {
            Text = item.Title,
            Style = ResourceStyle("BodyTextBlockStyle"),
            TextAlignment = TextAlignment.Center,
            TextWrapping = item.DialogTitle is null ? TextWrapping.NoWrap : TextWrapping.Wrap
        };
        var summary = new TextBlock
        {
            Text = TouchPadCommandSummary(action, command),
            FontSize = 12,
            Opacity = action?.IsEnabled == false ? 0.5 : 0.68,
            TextAlignment = TextAlignment.Center,
            TextWrapping = TextWrapping.Wrap,
            MaxLines = 2
        };

        var stack = NewCardPanel(2);
        stack.HorizontalAlignment = HorizontalAlignment.Stretch;
        stack.Children.Add(title);
        stack.Children.Add(summary);

        var button = new Button
        {
            Content = stack,
            Background = TouchPadMiniZoneBrush(action),
            BorderBrush = BorderBrush(),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8),
            MinHeight = 42,
            Padding = new Thickness(7, 4, 7, 4),
            HorizontalAlignment = HorizontalAlignment.Stretch,
            HorizontalContentAlignment = HorizontalAlignment.Stretch
        };
        var dialogTitle = item.DialogTitle ?? item.Title;
        if (item.DialogTitle is not null)
        {
            AutomationProperties.SetName(button, dialogTitle);
            AutomationProperties.SetHelpText(button, summary.Text);
        }
        button.Click += async (_, _) => await RunUiActionAsync(() => ConfigureTouchPadEdgeCommandAsync(item.GestureName, dialogTitle));
        return button;
    }

    private FrameworkElement NewTouchPadCenter()
        => NewEdgeMapCenter(L("触控板", "Touchpad", "觸控板", "터치패드"), "\uEFA5");

    private FrameworkElement NewTouchScreenCenter()
        => NewEdgeMapCenter(L("触摸屏", "Touchscreen", "觸控螢幕", "터치스크린"), "\uE70A");

    private FrameworkElement NewEdgeMapCenter(string title, string glyph)
    {
        var panel = NewCardPanel(8);
        panel.HorizontalAlignment = HorizontalAlignment.Center;
        panel.VerticalAlignment = VerticalAlignment.Center;
        panel.Children.Add(new FontIcon
        {
            Glyph = glyph,
            FontSize = 26,
            HorizontalAlignment = HorizontalAlignment.Center
        });
        panel.Children.Add(new TextBlock
        {
            Text = title,
            TextAlignment = TextAlignment.Center,
            TextWrapping = TextWrapping.Wrap,
            HorizontalAlignment = HorizontalAlignment.Center,
            Style = ResourceStyle("SubtitleTextBlockStyle")
        });

        return new Border
        {
            Background = TouchPadCenterBrush(),
            BorderBrush = BorderBrush(),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8),
            Child = panel
        };
    }

    private FrameworkElement NewTouchPadMapFiller()
    {
        return new Border
        {
            Background = TouchPadSurfaceBrush(),
            BorderBrush = BorderBrush(),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8)
        };
    }

    private async Task ConfigureTouchPadEdgeCommandAsync(string gestureName, string title)
    {
        var existingAction = GetGlobalTouchPadAction(gestureName);
        var existingCommand = existingAction?.Commands.FirstOrDefault();
        var name = new TextBox
        {
            PlaceholderText = T("命令名称", "Command name"),
            Text = existingCommand?.Name ?? T("发送快捷键", "Send Hotkey")
        };
        var selectedPluginIndex = existingCommand is null ? 0 : PluginIndex(existingCommand.PluginClass);
        var plugin = new ComboBox
        {
            Margin = new Thickness(0, 8, 0, 0)
        };
        AddPluginItems(plugin);
        // WinUI can coerce SelectedIndex back to -1 when it is assigned before
        // the ComboBox has any items. Populate the list first so the editor and
        // the persisted command always start from the same plugin selection.
        plugin.SelectedIndex = selectedPluginIndex;
        var pluginDescription = NewPluginDescriptionTextBlock();
        var pluginClass = new TextBox
        {
            PlaceholderText = T("自定义插件类名", "Custom plugin class name"),
            Text = existingCommand?.PluginClass ?? PluginClassFromIndex(plugin.SelectedIndex),
            Margin = new Thickness(0, 8, 0, 0)
        };
        var settings = new TextBox
        {
            Text = existingCommand?.Settings ?? "",
            PlaceholderText = T("命令设置 JSON，可留空", "Command settings JSON (optional)"),
            Margin = new Thickness(0, 8, 0, 0),
            TextWrapping = TextWrapping.Wrap,
            AcceptsReturn = true,
            MinHeight = 80
        };
        var hotkey = NewHotKeyCommandEditor(settings, settings.Text, includeClear: true);
        var appPicker = NewCommandAppPicker(plugin, pluginClass, settings);
        var typedSettings = NewTypedCommandSettingsEditor(pluginClass, settings, enableEdgeContinuousVolume: true);
        var continuousVolumeHint = new TextBlock
        {
            Text = L(
                "四条边缘均支持音量调节：左右边缘上下滑动，上下边缘左右滑动。可选择连续滑条式或每次滑动只触发一次；连续模式建议设置 2%–5%。",
                "All four edges support volume control: slide vertically on the left or right edge, or horizontally on the top or bottom edge. Choose slider-like continuous control or one action per swipe; 2%–5% is recommended for continuous mode.",
                "四條邊緣均支援音量調節：左右邊緣上下滑動，上下邊緣左右滑動。可選擇連續滑桿式或每次滑動只觸發一次；連續模式建議設定 2%–5%。",
                "네 가장자리 모두에서 볼륨을 조절할 수 있습니다. 왼쪽/오른쪽 가장자리에서는 세로로, 위/아래 가장자리에서는 가로로 밉니다. 연속 슬라이더 방식 또는 스와이프당 한 번을 선택할 수 있으며 연속 모드는 2%~5%를 권장합니다."),
            Opacity = 0.72,
            TextWrapping = TextWrapping.Wrap,
            Visibility = Visibility.Collapsed
        };
        var continuousBrightnessHint = new TextBlock
        {
            Text = L("四条边缘均支持亮度调节。开启后随滑动距离连续调节；关闭后每次滑动只触发一次。连续模式建议变化量 2%–5%，需显示器支持系统亮度控制。",
                "All four edges support brightness adjustment. Enable for continuous adjustment with distance; disable for once per swipe. Use 2%–5% steps. Requires a display supporting system brightness control.",
                "四條邊緣均支援亮度調節，可選連續或每次滑動一次。建議 2%–5%，需螢幕支援系統亮度控制。",
                "네 가장자리에서 밝기를 연속 또는 스와이프당 한 번 조절합니다. 2%~5% 권장. 시스템 밝기 제어 지원 화면이 필요합니다."),
            Opacity = 0.72, TextWrapping = TextWrapping.Wrap, Visibility = Visibility.Collapsed
        };
        var continuousScrollHint = new TextBlock
        {
            Text = L(
                "滚动映射会按边缘方向自动选择轴：左右边缘上下滑动控制纵向滚动条，上下边缘左右滑动控制横向滚动条。滚动量为 1 格并随移动距离连续触发。",
                "Scroll mapping selects the axis from the edge: vertical sliding on the left or right edge controls vertical scrolling; horizontal sliding on the top or bottom edge controls horizontal scrolling. It repeats in one-notch steps as you move.",
                "捲動映射會依邊緣方向自動選擇軸：左右邊緣上下滑動控制縱向捲軸，上下邊緣左右滑動控制橫向捲軸。每次捲動 1 格並隨移動距離連續觸發。",
                "스크롤 축은 가장자리 방향에 따라 자동 선택됩니다. 왼쪽/오른쪽 가장자리의 세로 밀기는 세로 스크롤을, 위/아래 가장자리의 가로 밀기는 가로 스크롤을 1칸씩 연속 실행합니다."),
            Opacity = 0.72,
            TextWrapping = TextWrapping.Wrap,
            Visibility = Visibility.Collapsed
        };
        var enabled = new CheckBox
        {
            Content = gestureName.StartsWith("TouchPadTipTap.", StringComparison.Ordinal) ? T("启用这个按住后轻点手势", "Enable this hold-and-tap gesture") : T("启用这个边缘", "Enable this edge"),
            IsChecked = existingAction?.IsEnabled ?? true,
            Margin = new Thickness(0, 8, 0, 0)
        };
        // Keep the user's explicit operation choice independently from the
        // controls. WinUI may update the ComboBox and the hidden class editor
        // at different times while a ContentDialog is closing.
        var selectedPluginClassValue = existingCommand?.PluginClass ?? PluginClassFromIndex(plugin.SelectedIndex);

        string SelectedPluginClass()
        {
            return string.IsNullOrWhiteSpace(selectedPluginClassValue)
                ? pluginClass.Text.Trim()
                : selectedPluginClassValue;
        }

        void UpdateEditor(bool resetSettings)
        {
            var selectedClass = PluginClassFromIndex(plugin.SelectedIndex);
            if (!string.IsNullOrWhiteSpace(selectedClass))
            {
                selectedPluginClassValue = selectedClass;
                pluginClass.Text = selectedClass;
            }
            else
            {
                selectedPluginClassValue = "";
            }

            if (resetSettings)
            {
                var edgeScrollSettings = pluginClass.Text.Contains("MouseActions", StringComparison.OrdinalIgnoreCase)
                    ? EdgeScrollSettingsJson(gestureName)
                    : null;
                settings.Text = edgeScrollSettings
                    ?? (pluginClass.Text.Contains("Volume", StringComparison.OrdinalIgnoreCase)
                        ? VolumeSettingsJson(0, 4, continuousEdge: true)
                        : PluginSettingsTemplate(pluginClass.Text));
                UpdateDefaultCommandName(name, pluginClass.Text);
            }

            UpdateCommandEditorVisibility(pluginClass.Text, pluginClass, hotkey, settings, appPicker);
            UpdatePluginDescription(pluginDescription, pluginClass.Text);
            UpdateTypedCommandSettingsEditor(typedSettings, pluginClass.Text, settings.Text);
            continuousBrightnessHint.Visibility = pluginClass.Text.Contains("ScreenBrightness", StringComparison.OrdinalIgnoreCase) ? Visibility.Visible : Visibility.Collapsed;
            continuousVolumeHint.Visibility = pluginClass.Text.Contains("Volume", StringComparison.OrdinalIgnoreCase)
                ? Visibility.Visible
                : Visibility.Collapsed;
            continuousScrollHint.Visibility = pluginClass.Text.Contains("MouseActions", StringComparison.OrdinalIgnoreCase) &&
                                              EdgeScrollSettingsJson(gestureName) is not null
                ? Visibility.Visible
                : Visibility.Collapsed;
        }

        plugin.SelectionChanged += (_, _) => UpdateEditor(true);

        var panel = NewCardPanel(8);
        panel.Children.Add(new TextBlock { Text = T("选择这条边缘手势要执行的操作，再填写出现的必要设置。高级选项中的扩展类名和原始设置通常不需要修改。", "Choose what this edge gesture should do, then fill in any required settings. The extension class and raw settings under Advanced options usually do not need changes."), TextWrapping = TextWrapping.Wrap, Opacity = 0.72 });
        var advanced = NewCardPanel(8);
        advanced.Children.Add(name);
        panel.Children.Add(plugin);
        panel.Children.Add(pluginDescription);
        advanced.Children.Add(pluginClass);
        panel.Children.Add(hotkey);
        panel.Children.Add(appPicker);
        panel.Children.Add(typedSettings);
        panel.Children.Add(continuousVolumeHint);
        panel.Children.Add(continuousBrightnessHint);
        panel.Children.Add(continuousScrollHint);
        advanced.Children.Add(settings);
        advanced.Children.Add(enabled);
        panel.Children.Add(new Expander { Header = T("高级选项", "Advanced options"), Content = advanced, HorizontalAlignment = HorizontalAlignment.Stretch });
        UpdateEditor(false);

        var dialog = new ContentDialog
        {
            XamlRoot = Root.XamlRoot,
            Title = F("编辑{0}", "Edit {0}", title),
            Content = NewDialogScrollContent(panel),
            PrimaryButtonText = T("保存", "Save"),
            SecondaryButtonText = existingAction is null ? "" : T("清空", "Clear"),
            CloseButtonText = T("取消", "Cancel"),
            DefaultButton = ContentDialogButton.Primary
        };
        var result = await ShowDialogAsync(dialog);
        if (result == ContentDialogResult.Secondary)
        {
            await DeleteTouchPadEdgeAsync(gestureName, title, confirm: false);
            return;
        }

        if (result != ContentDialogResult.Primary)
            return;

        // SelectionChanged is not guaranteed to finish propagating before a
        // ContentDialog's primary result is delivered. Re-read the visible app
        // picker and materialize its target into the command at commit time.
        CommitSelectedAppCommandChoice(appPicker, plugin, pluginClass, settings);

        // Persist the visible ComboBox selection, not the hidden editor field.
        // This prevents a stale HotKey class/settings pair from being written
        // after the user changes the operation type.
        var pluginClassValue = SelectedPluginClass();
        if (string.IsNullOrWhiteSpace(pluginClassValue))
        {
            await ShowInfoDialog(T("尚未选择操作", "No operation selected"), T("请选择一个操作后再保存。", "Choose an operation before saving."));
            return;
        }

        var globalApp = EnsureGlobalApplication();
        var action = globalApp.Actions.FirstOrDefault(item => string.Equals(item.GestureName, gestureName, StringComparison.OrdinalIgnoreCase));
        if (action is null)
        {
            _legacyData.AddAction(globalApp, title, gestureName);
            _legacyData = LegacyDataStore.Load();
            globalApp = EnsureGlobalApplication();
            action = globalApp.Actions.FirstOrDefault(item => string.Equals(item.GestureName, gestureName, StringComparison.OrdinalIgnoreCase));
        }

        if (action is null)
        {
            await ShowInfoDialog(T("保存失败", "Save failed"), T("没有找到可写入的全局动作。", "No writable global action was found."));
            return;
        }

        var command = action.Commands.FirstOrDefault();
        if (command is null)
            _legacyData.AddCommand(action, name.Text, pluginClassValue, settings.Text);
        else
            _legacyData.UpdateCommand(command, name.Text, pluginClassValue, settings.Text, true);

        _legacyData = LegacyDataStore.Load();
        action = GetGlobalTouchPadAction(gestureName);
        if (action is not null)
            _legacyData.SetEnabled(action.Source, enabled.IsChecked ?? true);

        ReloadActionDataOnly();
        await NotifyDaemonAsync(DaemonCommand.LoadApplications);
    }

    private async Task ToggleTouchPadEdgeAsync(string gestureName)
    {
        var action = GetGlobalTouchPadAction(gestureName);
        if (action is null)
            return;

        _legacyData.SetEnabled(action.Source, !action.IsEnabled);
        ReloadActionDataOnly();
        await NotifyDaemonAsync(DaemonCommand.LoadApplications);
    }

    private async Task DeleteTouchPadEdgeAsync(string gestureName, string title, bool confirm = true)
    {
        var globalApp = GetGlobalApplication();
        var action = globalApp?.Actions.FirstOrDefault(item => string.Equals(item.GestureName, gestureName, StringComparison.OrdinalIgnoreCase));
        if (globalApp is null || action is null)
            return;

        if (confirm && !await ConfirmDialogAsync(
                L("清空边缘动作", "Clear edge action", "清空邊緣動作", "가장자리 동작 지우기"),
                string.Format(
                    CultureInfo.CurrentCulture,
                    L("确定清空 {0}？", "Clear {0}?", "確定清空 {0}？", "{0} 항목을 지우시겠습니까?"),
                    title),
                L("清空", "Clear", "清空", "지우기")))
            return;

        _legacyData.DeleteAction(globalApp, action);
        ReloadActionDataOnly();
        await NotifyDaemonAsync(DaemonCommand.LoadApplications);
    }

    private LegacyApplication EnsureGlobalApplication()
    {
        var globalApp = GetGlobalApplication();
        if (globalApp is not null)
            return globalApp;

        _legacyData.EnsureGlobalApplication();
        _legacyData = LegacyDataStore.Load();
        return GetGlobalApplication()
            ?? throw new InvalidOperationException("无法创建全局动作配置。");
    }

    private LegacyApplication? GetGlobalApplication()
        => _legacyData.Applications.FirstOrDefault(app => app.Type == "全局");

    private LegacyAction? GetGlobalTouchPadAction(string gestureName)
        => GetGlobalApplication()?.Actions.FirstOrDefault(action => string.Equals(action.GestureName, gestureName, StringComparison.OrdinalIgnoreCase));

    private string TouchPadCommandSummary(LegacyAction? action, LegacyCommand? command)
    {
        if (action is null)
            return L("未设置", "Not set", "未設定", "설정 안 됨");

        if (command is null)
            return action.IsEnabled
                ? L("未设置命令", "No command", "未設定命令", "명령 없음")
                : L("已停用", "Disabled", "已停用", "사용 안 함");

        var hotKey = HotKeyDisplayText(command.Settings);
        if (!string.IsNullOrWhiteSpace(hotKey))
            return action.IsEnabled ? hotKey : $"{hotKey} · {L("已停用", "Disabled", "已停用", "사용 안 함")}";

        if (!action.IsEnabled)
            return $"{PluginName(command.PluginClass)} · {L("已停用", "Disabled", "已停用", "사용 안 함")}";

        return $"{PluginName(command.PluginClass)} · {(command.IsEnabled ? L("启用", "Enabled", "啟用", "사용") : L("停用", "Disabled", "停用", "사용 안 함"))}";
    }

    private SolidColorBrush TouchPadSurfaceBrush()
    {
        return IsDark
            ? new SolidColorBrush(Color.FromArgb(255, 61, 64, 67))
            : new SolidColorBrush(Color.FromArgb(255, 224, 234, 242));
    }

    private SolidColorBrush TouchPadCenterBrush()
    {
        return IsDark
            ? new SolidColorBrush(Color.FromArgb(255, 72, 76, 79))
            : new SolidColorBrush(Color.FromArgb(255, 238, 244, 249));
    }

    private SolidColorBrush TouchPadZoneBrush(bool hasEnabledAction)
    {
        if (hasEnabledAction)
        {
            return IsDark
                ? new SolidColorBrush(Color.FromArgb(255, 38, 61, 80))
                : new SolidColorBrush(Color.FromArgb(255, 216, 235, 250));
        }

        return IsDark
            ? new SolidColorBrush(Color.FromArgb(255, 39, 40, 42))
            : new SolidColorBrush(Color.FromArgb(255, 246, 249, 252));
    }

    private SolidColorBrush TouchPadMiniZoneBrush(LegacyAction? action)
    {
        if (action?.IsEnabled == true)
        {
            return IsDark
                ? new SolidColorBrush(Color.FromArgb(255, 52, 77, 98))
                : new SolidColorBrush(Color.FromArgb(255, 226, 241, 252));
        }

        return SubtleBrush();
    }

    private IReadOnlyList<TouchPadEdgeZone> TouchPadEdges()
        =>
        [
            new(L("上边缘", "Top Edge", "上邊緣", "위쪽 가장자리"), TouchPadEdgeMarker.Horizontal,
            [
                new(L("点击", "Tap", "點擊", "탭"), TouchPadEdgeTopGesture),
                new(L("左滑", "Swipe Left", "左滑", "왼쪽으로 스와이프"), TouchPadEdgeTopLeftGesture),
                new(L("右滑", "Swipe Right", "右滑", "오른쪽으로 스와이프"), TouchPadEdgeTopRightGesture)
            ]),
            new(L("下边缘", "Bottom Edge", "下邊緣", "아래쪽 가장자리"), TouchPadEdgeMarker.Horizontal,
            [
                new(L("点击", "Tap", "點擊", "탭"), TouchPadEdgeBottomGesture),
                new(L("左滑", "Swipe Left", "左滑", "왼쪽으로 스와이프"), TouchPadEdgeBottomLeftGesture),
                new(L("右滑", "Swipe Right", "右滑", "오른쪽으로 스와이프"), TouchPadEdgeBottomRightGesture)
            ]),
            new(L("左边缘", "Left Edge", "左邊緣", "왼쪽 가장자리"), TouchPadEdgeMarker.None,
            [
                new(L("点击", "Tap", "點擊", "탭"), TouchPadEdgeLeftGesture),
                new(L("上滑", "Swipe Up", "上滑", "위로 스와이프"), TouchPadEdgeLeftUpGesture),
                new(L("下滑", "Swipe Down", "下滑", "아래로 스와이프"), TouchPadEdgeLeftDownGesture)
            ]),
            new(L("右边缘", "Right Edge", "右邊緣", "오른쪽 가장자리"), TouchPadEdgeMarker.None,
            [
                new(L("点击", "Tap", "點擊", "탭"), TouchPadEdgeRightGesture),
                new(L("上滑", "Swipe Up", "上滑", "위로 스와이프"), TouchPadEdgeRightUpGesture),
                new(L("下滑", "Swipe Down", "下滑", "아래로 스와이프"), TouchPadEdgeRightDownGesture)
            ])
        ];

    private IReadOnlyList<TouchPadEdgeZone> TouchScreenEdges()
        =>
        [
            new(L("上边缘", "Top Edge", "上邊緣", "위쪽 가장자리"), TouchPadEdgeMarker.Horizontal,
            [
                new(L("点击", "Tap", "點擊", "탭"), TouchScreenEdgeTopGesture),
                new(L("左滑", "Swipe Left", "左滑", "왼쪽으로 스와이프"), TouchScreenEdgeTopLeftGesture),
                new(L("右滑", "Swipe Right", "右滑", "오른쪽으로 스와이프"), TouchScreenEdgeTopRightGesture)
            ]),
            new(L("下边缘", "Bottom Edge", "下邊緣", "아래쪽 가장자리"), TouchPadEdgeMarker.Horizontal,
            [
                new(L("点击", "Tap", "點擊", "탭"), TouchScreenEdgeBottomGesture),
                new(L("左滑", "Swipe Left", "左滑", "왼쪽으로 스와이프"), TouchScreenEdgeBottomLeftGesture),
                new(L("右滑", "Swipe Right", "右滑", "오른쪽으로 스와이프"), TouchScreenEdgeBottomRightGesture)
            ]),
            new(L("左边缘", "Left Edge", "左邊緣", "왼쪽 가장자리"), TouchPadEdgeMarker.None,
            [
                new(L("点击", "Tap", "點擊", "탭"), TouchScreenEdgeLeftGesture),
                new(L("上滑", "Swipe Up", "上滑", "위로 스와이프"), TouchScreenEdgeLeftUpGesture),
                new(L("下滑", "Swipe Down", "下滑", "아래로 스와이프"), TouchScreenEdgeLeftDownGesture)
            ]),
            new(L("右边缘", "Right Edge", "右邊緣", "오른쪽 가장자리"), TouchPadEdgeMarker.None,
            [
                new(L("点击", "Tap", "點擊", "탭"), TouchScreenEdgeRightGesture),
                new(L("上滑", "Swipe Up", "上滑", "위로 스와이프"), TouchScreenEdgeRightUpGesture),
                new(L("下滑", "Swipe Down", "下滑", "아래로 스와이프"), TouchScreenEdgeRightDownGesture)
            ])
        ];

    private FrameworkElement NewTouchPadEdgeMarker(TouchPadEdgeMarker marker)
    {
        var isHorizontal = marker == TouchPadEdgeMarker.Horizontal;
        return new Border
        {
            Width = isHorizontal ? 34 : 4,
            Height = isHorizontal ? 4 : 34,
            CornerRadius = new CornerRadius(2),
            Background = IsDark
                ? new SolidColorBrush(Color.FromArgb(210, 255, 255, 255))
                : new SolidColorBrush(Color.FromArgb(210, 24, 32, 38)),
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(0, 0, 0, 2)
        };
    }

}

