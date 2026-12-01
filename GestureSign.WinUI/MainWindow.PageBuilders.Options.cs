using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace GestureSign.WinUI;

public sealed partial class MainWindow
{
    private UIElement BuildOptionsPageCore()
    {
        var root = NewSection();
        var options = _legacyData.Options;
        root.Children.Add(MarkSearchTarget(NewAccessibilitySettings(), "accessibility"));
        root.Children.Add(NewCollapsibleSettingsGroup(L("视觉反馈", "Visual Feedback", "視覺回饋", "시각 피드백"),
            T("手势轨迹 · 操作提示 · 透明度 · 颜色", "Gesture trail · action hint · opacity · color"),
        [
            NewToggleRow(L("显示手势轨迹", "Show gesture trail", "顯示手勢軌跡", "제스처 궤적 표시"), options.VisualFeedbackWidth > 0, "VisualFeedbackWidth", options.VisualFeedbackWidth == 0 ? "9" : options.VisualFeedbackWidth.ToString(), "0"),
            NewToggleRow(L("显示触发的手势操作", "Show triggered gesture action", "顯示觸發的手勢動作", "실행된 제스처 동작 표시"), options.ShowGestureActionHint, "ShowGestureActionHint"),
            NewSliderRow(L("轨迹透明度", "Trail opacity", "軌跡透明度", "궤적 투명도"), options.Opacity, 0.05, 1, 0.01, "Opacity", value => value.ToString("0.00", CultureInfo.InvariantCulture), value => $"{Math.Round(value * 100)}%"),
            NewSliderRow(L("轨迹宽度", "Trail width", "軌跡寬度", "궤적 너비"), options.VisualFeedbackWidth, 0, 30, 1, "VisualFeedbackWidth", value => ((int)Math.Round(value)).ToString(CultureInfo.InvariantCulture), value => $"{(int)Math.Round(value)} px"),
            NewSliderRow(L("最小点距离", "Minimum point distance", "最小點距離", "최소 지점 거리"), options.MinimumPointDistance, 1, 100, 1, "MinimumPointDistance", value => ((int)Math.Round(value)).ToString(CultureInfo.InvariantCulture), value => $"{(int)Math.Round(value)} px"),
            MarkSearchTarget(NewVisualFeedbackColorRow(options.VisualFeedbackColor), "trail-color")
        ], "VisualFeedbackWidth", "ShowGestureActionHint", "Opacity", "VisualFeedbackWidth-slider", "MinimumPointDistance", "trail-color"));
        root.Children.Add(NewCollapsibleSettingsGroup(L("输入设备", "Input Devices", "輸入裝置", "입력 장치"),
            T("鼠标 · 触摸屏 · 触控板 · 触控笔", "Mouse · touchscreen · touchpad · pen"),
        [
            NewToggleRow(L("Edge 优先使用自带鼠标手势", "Prefer built-in Edge mouse gestures", "Edge 優先使用內建滑鼠手勢", "Edge 기본 마우스 제스처 우선 사용"), options.PreferEdgeMouseGestures, "PreferEdgeMouseGestures"),
            NewMouseDrawingButtons(options.DrawingButton),
            NewToggleRow(L("启用触摸屏手势", "Enable touchscreen gestures", "啟用觸控螢幕手勢", "터치스크린 제스처 사용"), options.RegisterTouchScreen, "RegisterTouchScreen"),
            NewTouchScreenBlockedAreaRow(options),
            NewToggleRow(L("启用触控板手势", "Enable touchpad gestures", "啟用觸控板手勢", "터치패드 제스처 사용"), options.RegisterTouchPad, "RegisterTouchPad"),
            NewToggleRow(L("优先使用 Windows 触控板系统手势", "Prefer Windows touchpad gestures", "優先使用 Windows 觸控板系統手勢", "Windows 터치패드 제스처 우선 사용"), options.PreferWindowsTouchPadGestures, "PreferWindowsTouchPadGestures"),
            NewToggleRow(L("启用触控笔手势", "Enable pen gestures", "啟用觸控筆手勢", "펜 제스처 사용"), options.PenGestureButton != 0, "PenGestureButton", options.PenGestureButton == 0 ? "5" : options.PenGestureButton.ToString(CultureInfo.InvariantCulture), "0"),
            MarkSearchTarget(NewPenButtonRow(options.PenGestureButton), "pen-buttons")
        ], "PreferEdgeMouseGestures", "RegisterTouchScreen", "RegisterTouchPad", "PreferWindowsTouchPadGestures", "PenGestureButton", "pen-buttons"));
        var languageValues = new[] { "" }.Concat(UiTranslationCatalog.SupportedCultureNames).ToArray();
        var languageItems = new[] { L("跟随系统", "Follow system", "跟隨系統", "시스템 설정 따르기") }.Concat(UiTranslationCatalog.SupportedCultureNames.Select(UiTranslationCatalog.GetNativeDisplayName)).ToArray();
        var systemRows = new List<FrameworkElement>
        {
            NewComboRow(L("语言", "Language", "語言", "언어"), languageItems, languageValues, "CultureName", CultureIndex(_uiCultureName)),
            NewGlobalSearchToggleRow(),
            NewToggleRow(L("启用初始超时", "Enable initial timeout", "啟用初始逾時", "초기 시간 제한 사용"), options.InitialTimeout > 0, "InitialTimeout", options.InitialTimeout == 0 ? "1000" : options.InitialTimeout.ToString(), "0"),
            NewSliderRow(L("初始超时", "Initial timeout", "初始逾時", "초기 시간 제한"), options.InitialTimeout / 1000d, 0, 2, 0.1, "InitialTimeout", value => ((int)Math.Round(value * 1000)).ToString(CultureInfo.InvariantCulture), value => $"{value:0.0} {L("秒", "sec", "秒", "초")}"),
            MarkSearchTarget(NewStartupToggleRow(), "startup"), MarkSearchTarget(NewAdminStartupToggleRow(), "admin-startup"),
            NewToggleRow(L("排除全屏游戏/应用", "Ignore fullscreen games/apps", "排除全螢幕遊戲/應用程式", "전체 화면 게임/앱 제외"), options.IgnoreFullScreen, "IgnoreFullScreen", subtitle: L("开启后，GestureSign 在全屏窗口中不识别手势；适合游戏或全屏应用中不希望误触时使用。", "GestureSign will not recognize gestures while a window is fullscreen. Use this for games or apps where accidental gestures are disruptive.", "開啟後，GestureSign 在全螢幕視窗中不辨識手勢；適合不希望遊戲或全螢幕應用誤觸時使用。", "켜면 전체 화면 창에서 GestureSign 제스처를 인식하지 않습니다. 게임이나 앱에서 오동작을 막을 때 사용하세요.")),
            NewToggleRow(L("排除全屏播放视频（试验）", "Ignore fullscreen video playback (experimental)", "排除全螢幕影片播放（實驗）", "전체 화면 동영상 재생 제외(실험)"), options.IgnoreFullScreenVideo, "IgnoreFullScreenVideo", subtitle: L("仅在全屏视频时暂停识别；播放器兼容性因应用而异。", "Pauses recognition only during fullscreen video. Compatibility varies by player.", "僅在全螢幕影片播放時暫停辨識；不同播放器的相容性可能不同。", "전체 화면 동영상 재생 중에만 인식을 멈춥니다. 플레이어별 호환성은 다를 수 있습니다.")),
            NewToggleRow(L("使用笔时忽略触摸输入", "Ignore touch input while using pen", "使用筆時忽略觸控輸入", "펜 사용 중 터치 입력 무시"), options.IgnoreTouchInputWhenUsingPen, "IgnoreTouchInputWhenUsingPen", subtitle: L("检测到手写笔使用时暂时忽略触摸屏触点，可减少手掌误触；鼠标和笔输入不受影响。", "Temporarily ignores touchscreen contacts while a pen is in use, reducing palm touches. Mouse and pen input remain available.", "偵測到手寫筆使用時暫時忽略觸控螢幕觸點，可減少手掌誤觸；滑鼠與筆輸入不受影響。", "펜을 사용하는 동안 터치스크린 입력을 잠시 무시해 손바닥 오작동을 줄입니다. 마우스와 펜 입력은 유지됩니다.")),
            NewToggleRow(L("显示托盘图标", "Show tray icon", "顯示系統匣圖示", "트레이 아이콘 표시"), options.ShowTrayIcon, "ShowTrayIcon"),
            MarkSearchTarget(NewOneDriveSyncRow(), "onedrive"), MarkSearchTarget(NewOpenSettingsHotKeyRow(options.OpenSettingsHotKey), "open-settings"),
            NewToggleRow(L("错误日志提示", "Error log notifications", "錯誤記錄提示", "오류 로그 알림"), options.SendErrorReport, "SendErrorReport"),
            MarkSearchTarget(NewButtonRow(L("配置文件", "Configuration files", "設定檔", "구성 파일"), [L("备份", "Backup", "備份", "백업"), L("恢复", "Restore", "還原", "복원"), L("打开配置文件夹", "Open config folder", "開啟設定檔資料夾", "구성 폴더 열기")], ["config.backup", "config.restore", "config.open-folder"]), "configuration"),
            NewButtonRow(L("退出", "Exit", "結束", "종료"), [L("退出", "Exit", "結束", "종료")], ["Exit"])
        };
        if (_adminStartupToggle is { } adminStartup)
            PublishStartupDiagnostic(adminStartup.IsOn);
        if (!IsPackagedInstallation()) systemRows.Insert(systemRows.Count - 2, MarkSearchTarget(NewUpdateSettingsRow(options), "updates"));
        root.Children.Add(NewCollapsibleSettingsGroup(L("系统", "System", "系統", "시스템"),
            T("语言 · 启动 · 全屏行为 · 配置", "Language · startup · fullscreen behavior · configuration"), systemRows.ToArray(),
            "CultureName", "InitialTimeout", "InitialTimeout-slider", "IgnoreFullScreen", "IgnoreFullScreenVideo",
            "IgnoreTouchInputWhenUsingPen", "ShowTrayIcon", "SendErrorReport", "startup", "admin-startup",
            "onedrive", "open-settings", "configuration", "updates", "ShowGlobalSearch"));
        return root;
    }

    private FrameworkElement NewCollapsibleSettingsGroup(string title, string summary, FrameworkElement[] rows, params object[] searchAnchors)
    {
        var content = NewCardPanel(8);
        foreach (var row in rows)
            content.Children.Add(row);
        var header = new StackPanel { Spacing = 3 };
        header.Children.Add(new TextBlock { Text = title, Style = BodyStrongTextBlockStyle });
        header.Children.Add(new TextBlock { Text = summary, FontSize = 12, Opacity = 0.68, TextWrapping = TextWrapping.Wrap });
        var expander = new Expander
        {
            Header = header,
            Content = content,
            IsExpanded = _searchTarget is { Page: "options" } target && searchAnchors.Any(anchor => Equals(anchor, target.Anchor)),
            HorizontalAlignment = HorizontalAlignment.Stretch,
            HorizontalContentAlignment = HorizontalAlignment.Stretch
        };
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(expander, title);
        return expander;
    }
}
