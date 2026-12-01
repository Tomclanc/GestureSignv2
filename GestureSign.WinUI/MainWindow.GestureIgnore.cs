using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace GestureSign.WinUI;

public sealed partial class MainWindow
{
    private UIElement BuildIgnoredGestureCard()
    {
        var panel = NewCardPanel(10);
        panel.Children.Add(new TextBlock { Text = T("手势排除", "Gesture Exclusions"), FontSize = 20 });
        panel.Children.Add(new TextBlock { Text = T("只跳过选中手势对应的 GestureSign 动作，其他手势仍可用。Windows 原本的触摸或点击行为仍可能发生。", "Skip only the GestureSign action for the selected gesture. Other gestures remain available; Windows' original touch or click behavior may still occur."), TextWrapping = TextWrapping.Wrap });
        var add = NewPillButton(T("添加手势排除", "Exclude a gesture"), false);
        add.Click += async (_, _) => await EditIgnoredGestureAsync(null);
        panel.Children.Add(add);
        foreach (var app in _legacyData.Applications.Where(a => a.Type == "忽略" && !string.IsNullOrWhiteSpace(a.IgnoredGesture)))
        {
            var scope = app.MatchUsing == 4 ? T("所有程序", "All applications") : MatchUsingText(app.MatchUsing) + ": " + app.MatchString;
            panel.Children.Add(MarkSearchTarget(NewTableRow([app.IsEnabled ? T("开", "On") : T("关", "Off"), BuiltInGestureDisplayName(app.IgnoredGesture), scope], false,
                NewInlineButtonsWithContext(
                    (T("编辑", "Edit"), async _ => await EditIgnoredGestureAsync(app)),
                    (app.IsEnabled ? T("停用", "Disable") : T("启用", "Enable"), async button => { await ToggleApplicationEnabledAsync(app, button); ReloadData(); }),
                    (T("删除", "Delete"), async _ => await DeleteApplicationAsync(app)))), app.Source));
        }
        return MarkSearchTarget(NewCard(panel, new Thickness(14)), "gesture-ignore");
    }

    private async Task EditIgnoredGestureAsync(LegacyApplication? app)
    {
        var panel = NewCardPanel(10);
        panel.Children.Add(new TextBlock
        {
            Text = T("所选手势不会执行 GestureSign 动作；影响范围由“所有程序”或指定程序决定。", "The selected gesture will not run a GestureSign action. The scope is controlled by All applications or the selected app."),
            TextWrapping = TextWrapping.Wrap,
            Opacity = 0.72
        });
        var gestures = new ComboBox { Header = T("手势", "Gestures"), HorizontalAlignment = HorizontalAlignment.Stretch, IsTextSearchEnabled = true };
        var edgeNames = from prefix in new[] { "TouchPadEdge", "TouchScreenEdge" }
                        from edge in new[] { "Top", "Bottom", "Left", "Right" }
                        from suffix in edge is "Top" or "Bottom" ? new[] { "", ".Left", ".Right" } : new[] { "", ".Up", ".Down" }
                        select prefix + "." + edge + suffix;
        var names = _legacyData.Gestures.Select(g => g.Name)
            .Concat(_legacyData.Applications.SelectMany(a => a.Actions).Select(a => a.GestureName))
            .Concat(edgeNames).Append(app?.IgnoredGesture ?? "")
            .Where(n => !string.IsNullOrWhiteSpace(n)).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(n => n).ToArray();
        foreach (var name in names) gestures.Items.Add(new ComboBoxItem { Content = BuiltInGestureDisplayName(name), Tag = name });
        gestures.SelectedIndex = app == null ? 0 : Math.Max(0, Array.FindIndex(names, n => string.Equals(n, app.IgnoredGesture, StringComparison.OrdinalIgnoreCase)));
        var all = new CheckBox { Content = T("所有程序", "All applications"), IsChecked = app == null || app.MatchUsing == 4 };
        var match = new TextBox { Header = T("匹配文本", "Match Text"), Text = app?.MatchString ?? "" };
        var matchUsing = new ComboBox { Header = T("匹配方式", "Match by"), HorizontalAlignment = HorizontalAlignment.Stretch };
        foreach (var text in new[] { T("窗口标题", "Window Title"), T("可执行文件", "Executable"), T("窗口类", "Window Class") }) matchUsing.Items.Add(text);
        matchUsing.SelectedIndex = app?.MatchUsing switch { 1 => 0, 0 => 2, _ => 1 };
        var regex = new CheckBox { Content = T("使用正则匹配", "Use regular expressions"), IsChecked = app?.IsRegEx ?? false };
        var enabled = new CheckBox { Content = T("启用", "Enable"), IsChecked = app?.IsEnabled ?? true };
        // Common workflow: select a gesture, then optionally choose a running app.
        // Reuse the existing pickers so users do not need to type executable names.
        var appName = new TextBox();
        var scopedPanel = NewCardPanel(8);
        scopedPanel.Children.Add(NewRunningProcessPicker(appName, match, matchUsing));
        var advancedPanel = NewCardPanel(8);
        advancedPanel.Children.Add(NewWindowPicker(appName, match, matchUsing));
        advancedPanel.Children.Add(matchUsing);
        advancedPanel.Children.Add(regex);
        advancedPanel.Children.Add(enabled);
        var advanced = new Expander
        {
            Header = T("高级选项", "Advanced options"),
            Content = advancedPanel,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            IsExpanded = app != null && (app.MatchUsing is 0 or 1 or 3 || app.IsRegEx || !app.IsEnabled)
        };
        scopedPanel.Children.Add(match);
        scopedPanel.Children.Add(advanced);
        var error = new TextBlock { TextWrapping = TextWrapping.Wrap, Visibility = Visibility.Collapsed };
        void ScopeChanged() => scopedPanel.Visibility = all.IsChecked == true ? Visibility.Collapsed : Visibility.Visible;
        all.Checked += (_, _) => ScopeChanged(); all.Unchecked += (_, _) => ScopeChanged(); ScopeChanged();
        panel.Children.Add(gestures); panel.Children.Add(all); panel.Children.Add(scopedPanel); panel.Children.Add(error);
        bool Validate()
        {
            error.Visibility = Visibility.Collapsed;
            if (gestures.SelectedItem is not ComboBoxItem) return false;
            if (all.IsChecked != true && string.IsNullOrWhiteSpace(match.Text))
            {
                error.Text = T("请选择所有程序，或填写程序匹配文本。", "Select all applications or enter application match text.");
                error.Visibility = Visibility.Visible;
                return false;
            }
            if (regex.IsChecked == true && all.IsChecked != true)
            {
                try { _ = new System.Text.RegularExpressions.Regex(match.Text, System.Text.RegularExpressions.RegexOptions.IgnoreCase, TimeSpan.FromMilliseconds(100)); }
                catch (ArgumentException)
                {
                    error.Text = T("正则表达式无效。", "Invalid regular expression.");
                    error.Visibility = Visibility.Visible;
                    advanced.IsExpanded = true;
                    return false;
                }
            }
            return true;
        }
        if (!await ConfirmDialogAsync(T("手势排除", "Gesture exclusion"), panel, T("保存", "Save"), Validate)) return;
        if (gestures.SelectedItem is not ComboBoxItem selected) return;
        _legacyData.SaveIgnoredGesture(app, (string)selected.Tag, all.IsChecked == true ? 4 : matchUsing.SelectedIndex switch { 0 => 1, 2 => 0, _ => 2 }, match.Text.Trim(), regex.IsChecked == true, enabled.IsChecked == true);
        ReloadData();
    }
}
