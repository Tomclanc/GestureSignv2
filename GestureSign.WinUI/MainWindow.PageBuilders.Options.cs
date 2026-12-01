using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace GestureSign.WinUI;

public sealed partial class MainWindow
{
    private readonly HashSet<string> _expandedOptionGroups = new(StringComparer.Ordinal);

    private UIElement BuildOptionsPageCore()
    {
        var root = NewSection();
        var options = _legacyData.Options;
        root.Children.Add(MarkSearchTarget(NewAccessibilitySettings(), "accessibility"));
        root.Children.Add(NewCollapsibleOptionGroup("visual", L("视觉反馈", "Visual Feedback", "視覺回饋", "시각 피드백"),
            OptionSummary(L("轨迹宽度", "Trail width", "軌跡寬度", "궤적 너비"),
                L("轨迹颜色", "Trail color", "軌跡色彩", "궤적 색상")),
        [
            NewToggleRow(L("显示手势轨迹", "Show gesture trail", "顯示手勢軌跡", "제스처 궤적 표시"), options.VisualFeedbackWidth > 0, "VisualFeedbackWidth", options.VisualFeedbackWidth == 0 ? "9" : options.VisualFeedbackWidth.ToString(), "0"),
            NewToggleRow(L("显示触发的手势操作", "Show triggered gesture action", "顯示觸發的手勢動作", "실행된 제스처 동작 표시"), options.ShowGestureActionHint, "ShowGestureActionHint"),
            NewSliderRow(L("轨迹透明度", "Trail opacity", "軌跡透明度", "궤적 투명도"), options.Opacity, 0.05, 1, 0.01, "Opacity", value => value.ToString("0.00", CultureInfo.InvariantCulture), value => $"{Math.Round(value * 100)}%"),
            NewSliderRow(L("轨迹宽度", "Trail width", "軌跡寬度", "궤적 너비"), options.VisualFeedbackWidth, 0, 30, 1, "VisualFeedbackWidth", value => ((int)Math.Round(value)).ToString(CultureInfo.InvariantCulture), value => $"{(int)Math.Round(value)} px"),
            NewSliderRow(L("最小点距离", "Minimum point distance", "最小點距離", "최소 지점 거리"), options.MinimumPointDistance, 1, 100, 1, "MinimumPointDistance", value => ((int)Math.Round(value)).ToString(CultureInfo.InvariantCulture), value => $"{(int)Math.Round(value)} px"),
            MarkSearchTarget(NewVisualFeedbackColorRow(options.VisualFeedbackColor), "trail-color")
        ], "VisualFeedbackWidth", "ShowGestureActionHint", "Opacity", "VisualFeedbackWidth-slider", "MinimumPointDistance", "trail-color"));
        root.Children.Add(NewCollapsibleOptionGroup("input", L("输入设备", "Input Devices", "輸入裝置", "입력 장치"),
            OptionSummary(T("鼠标", "Mouse"), T("触摸屏", "Touchscreen"), T("触控板", "Touchpad"), T("触控笔", "Pen")),
        [
            NewToggleRow(L("Edge 优先使用自带鼠标手势", "Prefer built-in Edge mouse gestures", "Edge 優先使用內建滑鼠手勢", "Edge 기본 마우스 제스처 우선 사용"), options.PreferEdgeMouseGestures, "PreferEdgeMouseGestures"),
            NewMouseDrawingButtons(options.DrawingButton),
            NewToggleRow(L("启用触摸屏手势", "Enable touchscreen gestures", "啟用觸控螢幕手勢", "터치스크린 제스처 사용"), options.RegisterTouchScreen, "RegisterTouchScreen"),
            NewTouchScreenBlockedAreaRow(options),
            NewToggleRow(L("启用触控板手势", "Enable touchpad gestures", "啟用觸控板手勢", "터치패드 제스처 사용"), options.RegisterTouchPad, "RegisterTouchPad"),
            NewToggleRow(L("优先使用 Windows 触控板系统手势", "Prefer Windows touchpad gestures", "優先使用 Windows 觸控板系統手勢", "Windows 터치패드 제스처 우선 사용"), options.PreferWindowsTouchPadGestures, "PreferWindowsTouchPadGestures"),
            NewToggleRow(L("启用触控笔手势", "Enable pen gestures", "啟用觸控筆手勢", "펜 제스처 사용"), options.PenGestureButton != 0, "PenGestureButton", options.PenGestureButton == 0 ? "5" : options.PenGestureButton.ToString(CultureInfo.InvariantCulture), "0"),
            MarkSearchTarget(NewPenButtonRow(options.PenGestureButton), "pen-buttons")
        ], "PreferEdgeMouseGestures", "mouse-gestures", "mouse-gesture-buttons", "RegisterTouchScreen",
            "touchscreen-blocked-area", "RegisterTouchPad", "PreferWindowsTouchPadGestures", "PenGestureButton", "pen-buttons"));
        var languageValues = new[] { "" }.Concat(UiTranslationCatalog.SupportedCultureNames).ToArray();
        var languageItems = new[] { L("跟随系统", "Follow system", "跟隨系統", "시스템 설정 따르기") }.Concat(UiTranslationCatalog.SupportedCultureNames.Select(UiTranslationCatalog.GetNativeDisplayName)).ToArray();
        var systemRows = new List<FrameworkElement>
        {
            NewComboRow(L("语言", "Language", "語言", "언어"), languageItems, languageValues, "CultureName", CultureIndex(_uiCultureName)),
            NewGlobalSearchToggleRow(),
            NewToggleRow(L("启用初始超时", "Enable initial timeout", "啟用初始逾時", "초기 시간 제한 사용"), options.InitialTimeout > 0, "InitialTimeout", options.InitialTimeout == 0 ? "1000" : options.InitialTimeout.ToString(), "0"),
            NewSliderRow(L("初始超时", "Initial timeout", "初始逾時", "초기 시간 제한"), options.InitialTimeout / 1000d, 0, 2, 0.1, "InitialTimeout", value => ((int)Math.Round(value * 1000)).ToString(CultureInfo.InvariantCulture), value => $"{value:0.0} {L("秒", "sec", "秒", "초")}"),
            MarkSearchTarget(NewStartupToggleRow(), "startup"), MarkSearchTarget(NewAdminStartupToggleRow(), "admin-startup"),
            NewToggleRow(L("排除全屏游戏/应用", "Ignore fullscreen games/apps", "排除全螢幕遊戲/應用程式", "전체 화면 게임/앱 제외"), options.IgnoreFullScreen, "IgnoreFullScreen"),
            NewToggleRow(L("排除全屏播放视频（试验）", "Ignore fullscreen video playback (experimental)", "排除全螢幕影片播放（實驗）", "전체 화면 동영상 재생 제외(실험)"), options.IgnoreFullScreenVideo, "IgnoreFullScreenVideo"),
            NewToggleRow(L("使用笔时忽略触摸输入", "Ignore touch input while using pen", "使用筆時忽略觸控輸入", "펜 사용 중 터치 입력 무시"), options.IgnoreTouchInputWhenUsingPen, "IgnoreTouchInputWhenUsingPen"),
            NewToggleRow(L("显示托盘图标", "Show tray icon", "顯示系統匣圖示", "트레이 아이콘 표시"), options.ShowTrayIcon, "ShowTrayIcon"),
            MarkSearchTarget(NewOneDriveSyncRow(), "onedrive"), MarkSearchTarget(NewOpenSettingsHotKeyRow(options.OpenSettingsHotKey), "open-settings"),
            NewToggleRow(L("错误日志提示", "Error log notifications", "錯誤記錄提示", "오류 로그 알림"), options.SendErrorReport, "SendErrorReport"),
            MarkSearchTarget(NewButtonRow(L("配置文件", "Configuration files", "設定檔", "구성 파일"), [L("备份", "Backup", "備份", "백업"), L("恢复", "Restore", "還原", "복원"), L("打开配置文件夹", "Open config folder", "開啟設定檔資料夾", "구성 폴더 열기")], ["config.backup", "config.restore", "config.open-folder"]), "configuration"),
            NewButtonRow(L("退出", "Exit", "結束", "종료"), [L("退出", "Exit", "結束", "종료")], ["Exit"])
        };
        if (_adminStartupToggle is { } adminStartup)
            PublishStartupDiagnostic(adminStartup.IsOn);
        if (!IsPackagedInstallation()) systemRows.Insert(systemRows.Count - 2, MarkSearchTarget(NewUpdateSettingsRow(options), "updates"));
        root.Children.Add(NewCollapsibleOptionGroup("system", L("系统", "System", "系統", "시스템"),
            OptionSummary(L("语言", "Language", "語言", "언어"),
                L("配置文件", "Configuration files", "設定檔", "구성 파일")), systemRows.ToArray(),
            "CultureName", "ShowGlobalSearch", "InitialTimeout", "InitialTimeout-slider", "startup", "admin-startup",
            "IgnoreFullScreen", "IgnoreFullScreenVideo", "IgnoreTouchInputWhenUsingPen", "ShowTrayIcon",
            "onedrive", "open-settings", "SendErrorReport", "configuration", "updates"));
        return root;
    }

    private static string OptionSummary(params string[] parts) => string.Join(" · ", parts);

    private FrameworkElement NewCollapsibleOptionGroup(string key, string title, string summary,
        FrameworkElement[] rows, params string[] searchAnchors)
    {
        var header = new StackPanel { Spacing = 4 };
        header.Children.Add(new TextBlock { Text = title, Style = BodyStrongTextBlockStyle });
        header.Children.Add(new TextBlock { Text = summary, TextWrapping = TextWrapping.Wrap, Opacity = 0.72 });
        var content = NewCardPanel(8);
        foreach (var row in rows)
            content.Children.Add(row);

        var expander = new Expander
        {
            Header = header,
            Content = content,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            HorizontalContentAlignment = HorizontalAlignment.Stretch,
            IsExpanded = _expandedOptionGroups.Contains(key) ||
                (_searchTarget is { Page: "options", Anchor: string anchor } && searchAnchors.Contains(anchor, StringComparer.Ordinal))
        };
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(expander, title);
        expander.Expanding += (_, _) => _expandedOptionGroups.Add(key);
        expander.Collapsed += (_, _) => _expandedOptionGroups.Remove(key);
        return expander;
    }
}
