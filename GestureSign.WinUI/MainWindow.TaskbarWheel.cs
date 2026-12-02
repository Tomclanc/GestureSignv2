using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Windows.UI;

namespace GestureSign.WinUI;

/// <summary>
/// "Taskbar mouse wheel": two assignments (scroll up / scroll down) that fire
/// while the pointer is over the taskbar. Kept as its own card so it stays
/// clearly separate from the outer "Desktop edge mouse wheel" feature.
/// </summary>
public sealed partial class MainWindow
{
    private static readonly string[] TaskbarWheelDirections = { "WheelUp", "WheelDown" };

    private static string TaskbarGesture(string direction) => "Taskbar." + direction;

    private string TaskbarWheelTitle(string direction)
        => direction == "WheelUp" ? T("向上滚动", "Scroll up") : T("向下滚动", "Scroll down");

    private int TaskbarWheelSetCount()
        => TaskbarWheelDirections.Count(direction => GetGlobalTouchPadAction(TaskbarGesture(direction)) is not null);

    private FrameworkElement NewTaskbarWheelCard()
    {
        var panel = NewCardPanel(14);
        var accent = ThemeBrush("AccentFillColorDefaultBrush") ?? new SolidColorBrush(Color.FromArgb(255, 76, 194, 255));
        var muted = IsDark ? new SolidColorBrush(Color.FromArgb(255, 91, 97, 112)) : new SolidColorBrush(Color.FromArgb(255, 176, 184, 196));

        var header = new Grid { ColumnSpacing = 12 };
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var titles = new StackPanel { Spacing = 4 };
        titles.Children.Add(new TextBlock { Text = T("任务栏鼠标滚轮", "Taskbar mouse wheel"), Style = BodyStrongTextBlockStyle });
        titles.Children.Add(new TextBlock
        {
            Text = T(
                "指针停在任务栏（主屏或副屏）时滚动。仅在对应方向已设置动作时才会拦截滚动，未设置时保留 Windows 原有行为。与显示器外侧边缘滚轮分开配置。",
                "Scroll while the pointer is over a taskbar (primary or secondary monitor). Scrolling is intercepted only when the direction has an assigned action; otherwise Windows keeps its native behaviour. Configured separately from outer display edge scrolling."),
            TextWrapping = TextWrapping.Wrap,
            Opacity = 0.72,
            FontSize = 13
        });
        header.Children.Add(titles);
        var count = new Border
        {
            BorderBrush = BorderBrush(),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(12),
            Padding = new Thickness(10, 3, 10, 3),
            VerticalAlignment = VerticalAlignment.Top,
            Child = new TextBlock { Text = F("已设置 {0} / {1}", "Set: {0} of {1}", TaskbarWheelSetCount(), 2), FontSize = 12, Opacity = 0.8 }
        };
        Grid.SetColumn(count, 1);
        header.Children.Add(count);
        panel.Children.Add(header);

        // ----- diagram: screen with a taskbar at the bottom ---------------
        var diagram = new Canvas { Width = 240, Height = 96, HorizontalAlignment = HorizontalAlignment.Center };
        diagram.Children.Add(Placed(new Border
        {
            Width = 200, Height = 74,
            BorderBrush = BorderBrush(), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(8),
            Background = IsDark ? new SolidColorBrush(Color.FromArgb(255, 27, 31, 42)) : new SolidColorBrush(Color.FromArgb(255, 245, 247, 250))
        }, 20, 4));
        diagram.Children.Add(Placed(new Rectangle { Width = 200, Height = 14, RadiusX = 4, RadiusY = 4, Fill = muted }, 20, 64));
        diagram.Children.Add(Placed(new Rectangle { Width = 28, Height = 8, RadiusX = 3, RadiusY = 3, Fill = accent }, 28, 67));
        diagram.Children.Add(Placed(new Rectangle { Width = 16, Height = 8, RadiusX = 3, RadiusY = 3, Fill = muted }, 62, 67));
        diagram.Children.Add(Placed(new TextBlock { Text = "↑ ↓", FontSize = 13, Foreground = accent }, 102, 66));
        panel.Children.Add(diagram);

        // ----- two direction rows ----------------------------------------
        var table = new StackPanel { Spacing = 4 };
        foreach (var direction in TaskbarWheelDirections)
        {
            var row = new Grid { ColumnSpacing = 8, Padding = new Thickness(8, 5, 8, 5) };
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(84) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            row.Children.Add(new TextBlock { Text = TaskbarWheelTitle(direction), VerticalAlignment = VerticalAlignment.Center });
            var cell = NewTaskbarWheelCell(direction);
            Grid.SetColumn(cell, 1);
            row.Children.Add(cell);
            table.Children.Add(row);
        }
        panel.Children.Add(table);

        // ----- presets -----------------------------------------------------
        panel.Children.Add(new Border { Height = 1, Background = BorderBrush(), Opacity = 0.7 });
        var presets = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        presets.Children.Add(new TextBlock { Text = T("常用预设", "Presets"), VerticalAlignment = VerticalAlignment.Center, Opacity = 0.72, FontSize = 13 });
        const string hotkey = "GestureSign.CorePlugins.HotKey.HotKeyPlugin";

        var desktopButton = new Button
        {
            Content = T("任务栏：切换虚拟桌面", "Taskbar: virtual desktops"),
            CornerRadius = new CornerRadius(14),
            Padding = new Thickness(12, 4, 12, 5)
        };
        desktopButton.Click += async (_, _) => await RunUiActionAsync(() => ApplyTaskbarWheelPresetAsync(
            T("任务栏：切换虚拟桌面", "Taskbar: virtual desktops"),
            (T("上一个虚拟桌面", "Previous desktop"), hotkey, TaskbarWheelKeys(true, true, 37)),
            (T("下一个虚拟桌面", "Next desktop"), hotkey, TaskbarWheelKeys(true, true, 39))));
        presets.Children.Add(desktopButton);

        var volumeButton = new Button
        {
            Content = T("任务栏：调音量", "Taskbar: volume"),
            CornerRadius = new CornerRadius(14),
            Padding = new Thickness(12, 4, 12, 5)
        };
        volumeButton.Click += async (_, _) => await RunUiActionAsync(() => ApplyTaskbarWheelPresetAsync(
            T("任务栏：调音量", "Taskbar: volume"),
            (T("音量 +", "Volume up"), "GestureSign.CorePlugins.Volume.VolumePlugin", VolumeSettingsJson(0, 4)),
            (T("音量 -", "Volume down"), "GestureSign.CorePlugins.Volume.VolumePlugin", VolumeSettingsJson(1, 4))));
        presets.Children.Add(volumeButton);

        panel.Children.Add(new ScrollViewer
        {
            Content = presets,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
            VerticalScrollBarVisibility = ScrollBarVisibility.Disabled,
            HorizontalScrollMode = ScrollMode.Enabled,
            VerticalScrollMode = ScrollMode.Disabled
        });
        return NewCard(panel);

        static FrameworkElement Placed(FrameworkElement element, double left, double top)
        {
            Canvas.SetLeft(element, left);
            Canvas.SetTop(element, top);
            return element;
        }
    }

    private static string TaskbarWheelKeys(bool win, bool ctrl, int key)
        => "{\"Windows\":" + (win ? "true" : "false") + ",\"Control\":" + (ctrl ? "true" : "false") +
           ",\"Shift\":false,\"Alt\":false,\"KeyCode\":[" + key + "],\"SendByKeybdEvent\":false}";

    /// <summary>A set cell: its action name and a clear button; an empty cell: a quiet "Not set" button.</summary>
    private FrameworkElement NewTaskbarWheelCell(string direction)
    {
        var gestureName = TaskbarGesture(direction);
        var title = TaskbarWheelTitle(direction);
        var action = GetGlobalTouchPadAction(gestureName);
        var open = new Button
        {
            HorizontalAlignment = HorizontalAlignment.Stretch,
            HorizontalContentAlignment = HorizontalAlignment.Left,
            MinHeight = 40,
            Padding = new Thickness(12, 4, 8, 4),
            CornerRadius = new CornerRadius(6),
            BorderThickness = new Thickness(1),
            BorderBrush = BorderBrush()
        };
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(open, title);
        open.Click += async (_, _) => await RunUiActionAsync(() => ConfigureTouchPadEdgeCommandAsync(gestureName, title));
        if (action is null)
        {
            open.Background = new SolidColorBrush(Microsoft.UI.Colors.Transparent);
            open.Content = new TextBlock { Text = L("未设置", "Not set", "未設定", "설정 안 됨"), Opacity = 0.6, FontSize = 13 };
            return open;
        }

        var command = action.Commands.FirstOrDefault();
        var text = command is not null && !string.IsNullOrWhiteSpace(command.Name)
            ? (action.IsEnabled ? command.Name : command.Name + " · " + L("已停用", "Disabled", "已停用", "사용 안 함"))
            : TouchPadCommandSummary(action, command);
        open.Background = TouchPadMiniZoneBrush(action);
        open.Content = new TextBlock { Text = text, TextTrimming = TextTrimming.CharacterEllipsis, TextWrapping = TextWrapping.NoWrap };
        ToolTipService.SetToolTip(open, text);
        var clear = new Button
        {
            Content = new FontIcon { Glyph = "\uE711", FontSize = 12 },
            Width = 32, Height = 32, Padding = new Thickness(0), MinWidth = 0,
            Background = new SolidColorBrush(Microsoft.UI.Colors.Transparent),
            BorderThickness = new Thickness(0),
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 4, 0)
        };
        var clearText = L("清除", "Clear", "清除", "지우기");
        ToolTipService.SetToolTip(clear, clearText);
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(clear, clearText + " " + title);
        clear.Click += async (_, _) => await RunUiActionAsync(() => DeleteTouchPadEdgeAsync(gestureName, title, confirm: false));
        var cell = new Grid();
        cell.Children.Add(open);
        cell.Children.Add(clear);
        clear.HorizontalAlignment = HorizontalAlignment.Right;
        open.Padding = new Thickness(12, 4, 40, 4);
        return cell;
    }

    /// <summary>Fills both directions; asks first when it would replace existing settings.</summary>
    private async Task ApplyTaskbarWheelPresetAsync(string label,
        (string Name, string Plugin, string Settings) up, (string Name, string Plugin, string Settings) down)
    {
        var hasAction = TaskbarWheelDirections.Any(direction => GetGlobalTouchPadAction(TaskbarGesture(direction)) is not null);
        if (hasAction && !await ConfirmDialogAsync(
                T("常用预设", "Presets"),
                F("{0} 已有设置，要替换吗？", "{0} already has actions. Replace them?", label),
                T("替换", "Replace")))
            return;

        foreach (var (direction, command) in new[] { ("WheelUp", up), ("WheelDown", down) })
        {
            var gestureName = TaskbarGesture(direction);
            var globalApp = EnsureGlobalApplication();
            var action = globalApp.Actions.FirstOrDefault(item => string.Equals(item.GestureName, gestureName, StringComparison.OrdinalIgnoreCase));
            if (action is null)
            {
                _legacyData.AddAction(globalApp, label + " · " + TaskbarWheelTitle(direction), gestureName);
                _legacyData = LegacyDataStore.Load();
                action = GetGlobalTouchPadAction(gestureName);
            }
            if (action is null)
                continue;
            var existing = action.Commands.FirstOrDefault();
            if (existing is null)
                _legacyData.AddCommand(action, command.Name, command.Plugin, command.Settings);
            else
                _legacyData.UpdateCommand(existing, command.Name, command.Plugin, command.Settings, true);
            _legacyData = LegacyDataStore.Load();
            action = GetGlobalTouchPadAction(gestureName);
            if (action is not null && !action.IsEnabled)
                _legacyData.SetEnabled(action.Source, true);
        }
        ReloadActionDataOnly();
        await NotifyDaemonAsync(DaemonCommand.LoadApplications);
    }
}
