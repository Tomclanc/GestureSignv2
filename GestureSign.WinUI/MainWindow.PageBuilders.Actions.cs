using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using GestureSign.WinUI.Services;
using GestureSign.WinUI.ViewModels;

namespace GestureSign.WinUI;

public sealed partial class MainWindow
{
    private UIElement BuildActionsPage()
    {
        var root = NewSection();
        var overview = NewSection();
        overview.Children.Add(BuildGestureBindingGuide());
        overview.Children.Add(NewRecognitionCard());
        root.Children.Add(overview);
        foreach (var element in BuildActionsContent())
            root.Children.Add(element);
        return root;
    }

    private FrameworkElement BuildGestureBindingGuide()
    {
        var panel = NewCardPanel(8);
        panel.Children.Add(new TextBlock
        {
            Text = $"{GestureBindingScopes()}  →  {L("手势", "Gestures", "手勢", "제스처")}  →  {T("执行命令", "Command to execute")}",
            TextWrapping = TextWrapping.Wrap,
            Opacity = 0.72
        });
        var start = NewPillButton(L("新动作", "New Action", "新增動作", "새 동작"), false);
        start.HorizontalAlignment = HorizontalAlignment.Left;
        if (ThemeStyle("AccentButtonStyle") is { } accentStyle) start.Style = accentStyle;
        start.Click += async (_, _) =>
        {
            start.IsEnabled = false;
            try { await RunUiActionAsync(AddGuidedGestureBindingAsync); }
            finally { start.IsEnabled = true; }
        };
        panel.Children.Add(start);
        return NewCard(panel);
    }

    private async Task AddGuidedGestureBindingAsync()
    {
        var applications = _legacyData.Applications.Where(app => app.Type != "忽略").ToArray();
        if (applications.Length == 0)
        {
            await AddActionAsync(null);
            return;
        }

        var title = GestureBindingScopes();
        var picker = new ComboBox
        {
            HorizontalAlignment = HorizontalAlignment.Stretch,
            ItemsSource = applications.Select(app => app.Type == "全局"
                ? MatchSummary(app)
                : $"{ApplicationDisplayName(app)} · {MatchSummary(app)}").ToArray()
        };
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(picker, title);
        var next = new ContentDialog
        {
            XamlRoot = Root.XamlRoot,
            Title = title,
            Content = picker,
            PrimaryButtonText = L("确定", "OK", "確定", "확인"),
            CloseButtonText = L("取消", "Cancel", "取消", "취소"),
            DefaultButton = ContentDialogButton.Primary,
            IsPrimaryButtonEnabled = false
        };
        picker.SelectionChanged += (_, _) => next.IsPrimaryButtonEnabled = picker.SelectedIndex >= 0;
        if (await ShowDialogAsync(next) == ContentDialogResult.Primary && picker.SelectedIndex >= 0)
            await AddActionAsync(applications[picker.SelectedIndex]);
    }

    private string GestureBindingScopes() =>
        $"{L("全局动作", "Global Actions", "全域動作", "전역 동작")} / {L("程序", "Applications", "程式", "프로그램")}";

    private MainWindowPageService CreatePageService()
    {
        return new MainWindowPageService(new[]
        {
            RegisterPage("actions", L("动作", "Actions", "動作", "동작"), L("按程序管理手势动作。", "Manage gesture actions by application.", "依程式管理手勢動作。", "프로그램별로 제스처 동작을 관리합니다."), BuildActionsPage),
            RegisterPage("ignored", L("忽略", "Ignored", "忽略", "무시"), T("设置程序忽略和手势忽略规则。", "Configure application and gesture exclusions."), BuildIgnoredPageFromService),
            RegisterPage("gestures", L("手势", "Gestures", "手勢", "제스처"), L("查看、导入和整理可用手势。", "View, import, and organize available gestures.", "檢視、匯入與整理可用手勢。", "사용 가능한 제스처를 보고 가져오고 정리합니다."), BuildGesturesPageFromService),
            RegisterPage("actionLibrary", T("动作库", "Action library"), T("可复用的动作，手势和边缘交互都可以调用。", "Reusable actions for the radial menu, gestures and edge swipes."), BuildActionLibraryPage),
            // Subtitle reuses the translated "Pie menu · optional component" caption so
            // the two ring-menu pages stay distinguishable in every locale.
            RegisterPage("quickActions", L("快捷操作", "Quick Actions", "快捷操作", "빠른 작업"), T("环形菜单 · 可选组件", "Pie menu · optional component"), BuildQuickActionsPageFromService),
            RegisterPage("touchpad", L("边缘交互", "Edge Interaction", "邊緣互動", "가장자리 상호작용"), L("设置触控板和触摸屏边缘点击、滑动动作。", "Configure touchpad and touchscreen edge taps and swipes.", "設定觸控板與觸控螢幕邊緣點擊、滑動動作。", "터치패드와 터치스크린 가장자리 탭 및 스와이프 동작을 설정합니다."), BuildTouchPadPageFromService),
            RegisterPage(IntentLearningPageTag, IntentLearningPageTitle, IntentLearningPageSubtitle, BuildIntentLearningPage),
            RegisterPage("options", L("选项", "Options", "選項", "옵션"), L("调整识别方式、轨迹反馈、启动项和设备开关。", "Adjust recognition, visual feedback, startup, and device switches.", "調整辨識方式、軌跡回饋、啟動項與裝置開關。", "인식 방식, 궤적 표시, 시작 항목 및 장치 스위치를 조정합니다."), BuildOptionsPageFromService),
            RegisterPage("about", L("关于", "About", "關於", "정보"), L("GestureSign 的版本、项目和维护信息。", "Version, project, and maintenance information for GestureSign.", "GestureSign 的版本、專案與維護資訊。", "GestureSign의 버전, 프로젝트 및 유지 관리 정보입니다."), BuildAboutPage)
        }, "actions");
    }

    private static MainWindowPageRegistration RegisterPage(string tag, string title, string subtitle, Func<UIElement> build)
        => new(new MainWindowPageViewModel(tag, title, title, subtitle), build);

    private IEnumerable<UIElement> BuildActionsContent(
        IReadOnlyDictionary<string, double>? scrollOffsetsToRestore = null,
        double? mainScrollOffsetToRestore = null)
    {
        _actionsScopeRefreshTimer.Stop();
        _actionsPageActionsPanel = null;
        _actionsPageScopeRows.Clear();
        var grid = new Grid { ColumnSpacing = 16, RowSpacing = 16 };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(320) });
        grid.ColumnDefinitions.Add(new ColumnDefinition());

        var appsPanel = NewCardPanel(12);
        var userApps = _legacyData.Applications.Where(app => app.Type != "忽略").ToList();
        var dataSourceText = _legacyData.DataSource == "Defaults"
            ? T("默认配置", "Default configuration") : T("用户配置", "User configuration");
        appsPanel.Children.Add(NewCardHeader(L("程序", "Applications", "程式", "프로그램"), $"{L("添加、编辑、删除或按分组管理匹配程序。数据源:", "Add, edit, delete, or group matching applications. Source:", "新增、編輯、刪除或依群組管理比對程式。資料來源:", "매칭 프로그램을 추가, 편집, 삭제하거나 그룹별로 관리합니다. 데이터 원본:")} {dataSourceText}", L("添加程序", "Add App", "新增程式", "프로그램 추가"), "添加程序"));
        AddActionScopeRow(appsPanel, "all", NewListRow(L("全部动作", "All Actions", "全部動作", "모든 동작"), CountText(userApps.Sum(app => app.Actions.Count), L("个动作", "actions", "個動作", "개 동작")), null, _selectedActionScope == "all", () => SelectActionScope("all")));
        foreach (var group in userApps.GroupBy(app => string.IsNullOrWhiteSpace(app.Group) ? "(默认)" : app.Group))
        {
            var groupKey = $"group:{group.Key}";
            if (ShouldShowApplicationGroup(group.Key))
            {
                AddActionScopeRow(appsPanel, groupKey, NewListRow($"{group.Key}  {CountText(group.Count(), L("程序", "apps", "程式", "개 프로그램"))}", CountText(group.Sum(app => app.Actions.Count), L("个动作", "actions", "個動作", "개 동작")), null, _selectedActionScope == groupKey, () => SelectActionScope(groupKey)));
            }
            foreach (var app in group)
            {
                var appKey = ActionScopeKey(app);
                var buttons = NewInlineButtonsWithContext(
                    (L("编辑", "Edit", "編輯", "편집"), async _ => await EditApplicationAsync(app)),
                    (app.Source.BoolValue("IsEnabled", true) ? L("停用", "Disable", "停用", "사용 안 함") : L("启用", "Enable", "啟用", "사용"), async button => await ToggleApplicationEnabledAsync(app, button)),
                    (L("新动作", "New Action", "新增動作", "새 동작"), async _ => await AddActionAsync(app)),
                    (L("删除", "Delete", "刪除", "삭제"), async _ => await DeleteApplicationAsync(app)));
                AddActionScopeRow(appsPanel, appKey, MarkSearchTarget(NewApplicationRow(ApplicationDisplayName(app), $"{MatchSummary(app)} · {CountText(app.Actions.Count, L("个动作", "actions", "個動作", "개 동작"))}", buttons, _selectedActionScope == appKey, () => SelectActionScope(appKey)), app.Source));
            }
        }

        var actionsPanel = NewCardPanel(12);
        _actionsPageActionsPanel = actionsPanel;
        PopulateActionsScopePanel(actionsPanel, userApps, scrollOffsetsToRestore: scrollOffsetsToRestore, mainScrollOffsetToRestore: mainScrollOffsetToRestore);

        var appsCard = NewCard(NewActionsPageScrollViewer(appsPanel, hideScrollBar: true, name: ActionsPageAppsScrollViewerName), new Thickness(14));
        var actionsCard = NewCard(actionsPanel, new Thickness(14));
        Grid.SetColumn(actionsCard, 1);
        grid.Children.Add(appsCard);
        grid.Children.Add(actionsCard);
        ConfigureResponsiveTwoColumnGrid(grid, appsCard, actionsCard, 900, new GridLength(320));
        yield return grid;
    }

    private void AddActionScopeRow(StackPanel panel, string scopeKey, FrameworkElement row)
    {
        if (row is Border border)
            _actionsPageScopeRows[scopeKey] = border;

        panel.Children.Add(row);
    }

    private void SelectActionScope(string scopeKey)
    {
        if (string.Equals(_selectedActionScope, scopeKey, StringComparison.Ordinal))
            return;

        _selectedActionScope = scopeKey;
        UpdateActionScopeSelectionRows();
        ScheduleActionsScopePanelRefresh();
    }

    private void ScheduleActionsScopePanelRefresh()
    {
        _actionsScopeRefreshTimer.Stop();
        RefreshActionsScopePanel(preserveScroll: false);
    }

    private void UpdateActionScopeSelectionRows()
    {
        foreach (var (scopeKey, row) in _actionsPageScopeRows)
            row.Background = string.Equals(_selectedActionScope, scopeKey, StringComparison.Ordinal)
                ? SelectionBrush()
                : SubtleBrush();
    }

    private void RefreshActionsScopePanel(bool preserveScroll = true)
    {
        if (_actionsPageActionsPanel is null)
        {
            ShowSelectedPage();
            return;
        }

        var scrollOffsets = preserveScroll ? CaptureActionsPageScrollOffsets(PageHost) : null;
        var mainScrollOffset = preserveScroll ? MainContentScrollViewer.VerticalOffset : (double?)null;
        var userApps = _legacyData.Applications.Where(app => app.Type != "忽略").ToList();
        PopulateActionsScopePanel(_actionsPageActionsPanel, userApps, ++_actionsScopeRenderVersion, scrollOffsets, mainScrollOffset);
    }

    private void PopulateActionsScopePanel(
        StackPanel actionsPanel,
        IReadOnlyList<LegacyApplication> userApps,
        int renderVersion = 0,
        IReadOnlyDictionary<string, double>? scrollOffsetsToRestore = null,
        double? mainScrollOffsetToRestore = null)
    {
        if (renderVersion == 0)
            renderVersion = ++_actionsScopeRenderVersion;

        actionsPanel.Children.Clear();

        var selectedApps = FilterApplicationsByScope(userApps).ToList();
        var allActions = selectedApps.SelectMany(app => app.Actions.Select(action => (Application: app, Action: action))).ToList();
        actionsPanel.Children.Add(NewCardHeader(ActionScopeTitle(userApps), $"{L("当前范围", "Current scope", "目前範圍", "현재 범위")} {CountText(selectedApps.Count, L("个程序", "apps", "個程式", "개 프로그램"))}、{CountText(allActions.Count, L("个动作", "actions", "個動作", "개 동작"))}", L("新动作", "New Action", "新增動作", "새 동작"), "新动作"));
        // actionsPanel.Children.Add(NewSmallCommandBar([(L("导入", "Import", "匯入", "インポート", "가져오기"), "导入"), (L("导出", "Export", "匯出", "エクスポート", "내보내기"), "导出"), (L("备份", "Backup", "備份", "バックアップ", "백업"), "备份"), (L("恢复", "Restore", "還原", "復元", "복원"), "恢复")]));
        var actionList = NewCardPanel(12);
        actionsPanel.Children.Add(NewActionsPageScrollViewer(actionList, name: ActionsPageActionListScrollViewerName));
        PopulateActionRowsInBatches(actionList, allActions, renderVersion, 0, scrollOffsetsToRestore, mainScrollOffsetToRestore);
    }

    private void PopulateActionRowsInBatches(
        StackPanel actionList,
        IReadOnlyList<(LegacyApplication Application, LegacyAction Action)> actions,
        int renderVersion,
        int startIndex,
        IReadOnlyDictionary<string, double>? scrollOffsetsToRestore = null,
        double? mainScrollOffsetToRestore = null)
    {
        if (renderVersion != _actionsScopeRenderVersion || _currentNavigationPage != "actions")
            return;

        const int batchSize = 3;
        var endIndex = Math.Min(actions.Count, startIndex + batchSize);
        for (var index = startIndex; index < endIndex; index++)
            actionList.Children.Add(NewActionRow(actions[index].Application, actions[index].Action));

        if (endIndex >= actions.Count)
        {
            RestoreActionsPageScrollOffsetsAfterRender(renderVersion, scrollOffsetsToRestore, mainScrollOffsetToRestore);
            return;
        }

        DispatcherQueue.TryEnqueue(DispatcherQueuePriority.Low, () =>
            PopulateActionRowsInBatches(actionList, actions, renderVersion, endIndex, scrollOffsetsToRestore, mainScrollOffsetToRestore));
    }

    private void RestoreActionsPageScrollOffsetsAfterRender(
        int renderVersion,
        IReadOnlyDictionary<string, double>? scrollOffsetsToRestore,
        double? mainScrollOffsetToRestore)
    {
        if (scrollOffsetsToRestore is null && mainScrollOffsetToRestore is null)
            return;

        DispatcherQueue.TryEnqueue(DispatcherQueuePriority.Low, () =>
        {
            if (renderVersion != _actionsScopeRenderVersion || _currentNavigationPage != "actions")
                return;

            PageHost.UpdateLayout();
            if (scrollOffsetsToRestore is not null)
                RestoreActionsPageScrollOffsets(PageHost, scrollOffsetsToRestore);
            if (mainScrollOffsetToRestore is > 0 && MainContentScrollViewer.VerticalOffset == 0)
                MainContentScrollViewer.ChangeView(null, mainScrollOffsetToRestore.Value, null, disableAnimation: true);
        });
    }

    private UIElement BuildIgnoredPageCore()
    {
        var root = NewSection();
        root.Children.Add(NewCard(NewCardHeader(L("忽略列表", "Ignored List", "忽略清單", "무시 목록"), L("按窗口标题、窗口类名或可执行文件匹配。", "Match by window title, window class, or executable file.", "依視窗標題、視窗類別或可執行檔比對。", "창 제목, 창 클래스 또는 실행 파일로 매칭합니다."), L("添加忽略项", "Add Ignored Item", "新增忽略項", "무시 항목 추가"), "添加忽略项")));

        var table = NewCardPanel(10);
        var ignoredApps = _legacyData.Applications.Where(app => app.Type == "忽略" && string.IsNullOrWhiteSpace(app.IgnoredGesture)).ToList();
        table.Children.Add(NewTableHeader([L("启用", "Enabled", "啟用", "사용"), L("匹配类型", "Match Type", "比對類型", "매칭 유형"), L("程序名称", "App Name", "程式名稱", "프로그램 이름"), L("匹配文本", "Match Text", "比對文字", "매칭 텍스트"), L("正则", "Regex", "正則", "정규식")]));
        foreach (var app in ignoredApps)
            table.Children.Add(MarkSearchTarget(NewTableRow([app.IsEnabled ? L("开", "On", "開", "켬") : L("关", "Off", "關", "끔"), MatchUsingText(app.MatchUsing), ApplicationDisplayName(app), app.MatchString, app.IsRegEx ? L("是", "Yes", "是", "예") : L("否", "No", "否", "아니요")], false, NewInlineButtonsWithContext(
                (L("编辑", "Edit", "編輯", "편집"), async _ => await EditApplicationAsync(app)),
                (app.IsEnabled ? L("停用", "Disable", "停用", "사용 안 함") : L("启用", "Enable", "啟用", "사용"), async button =>
                {
                    await ToggleApplicationEnabledAsync(app, button);
                    ReloadData();
                }),
                (L("删除", "Delete", "刪除", "삭제"), async _ => await DeleteApplicationAsync(app)))), app.Source));
        if (ignoredApps.Count == 0)
            table.Children.Add(NewTableRow(["-", "-", L("暂无忽略项", "No ignored items", "暫無忽略項", "무시 항목 없음"), L("可以从这里添加窗口标题、类名或 exe 匹配", "Add title, class, or exe matches here.", "可在此新增標題、類別或 exe 比對。", "여기서 제목, 클래스 또는 exe 매칭을 추가할 수 있습니다."), "-"]));
        table.Children.Add(NewSmallCommandBar([(L("导入", "Import", "匯入", "가져오기"), "导入"), (L("导出", "Export", "匯出", "내보내기"), "导出"), (L("下载列表", "Download List", "下載清單", "목록 다운로드"), "下载列表")]));
        root.Children.Add(NewCard(table, new Thickness(14)));
        root.Children.Add(BuildIgnoredGestureCard());
        return root;
    }

    private IEnumerable<LegacyApplication> FilterApplicationsByScope(IReadOnlyList<LegacyApplication> applications)
    {
        if (_selectedActionScope.StartsWith("group:", StringComparison.Ordinal))
        {
            var groupName = _selectedActionScope["group:".Length..];
            return applications.Where(app => string.Equals(string.IsNullOrWhiteSpace(app.Group) ? "(默认)" : app.Group, groupName, StringComparison.Ordinal));
        }

        if (_selectedActionScope.StartsWith("app:", StringComparison.Ordinal))
            return applications.Where(app => string.Equals(ActionScopeKey(app), _selectedActionScope, StringComparison.Ordinal));

        return applications;
    }

    private string ActionScopeTitle(IReadOnlyList<LegacyApplication> applications)
    {
        if (_selectedActionScope.StartsWith("group:", StringComparison.Ordinal))
            return $"{_selectedActionScope["group:".Length..]} {L("分组", "Group", "群組", "그룹")}";

        if (_selectedActionScope.StartsWith("app:", StringComparison.Ordinal))
            return applications.FirstOrDefault(app => string.Equals(ActionScopeKey(app), _selectedActionScope, StringComparison.Ordinal)) is { } app
                ? ApplicationDisplayName(app)
                : L("程序动作", "App Actions", "程式動作", "프로그램 동작");

        return L("全部动作", "All Actions", "全部動作", "모든 동작");
    }

    private LegacyApplication? ResolveDefaultActionTarget()
    {
        var userApps = _legacyData.Applications
            .Where(app => app.Type != "忽略")
            .ToList();

        if (_selectedActionScope.StartsWith("app:", StringComparison.Ordinal))
            return userApps.FirstOrDefault(app => string.Equals(ActionScopeKey(app), _selectedActionScope, StringComparison.Ordinal));

        if (_selectedActionScope.StartsWith("group:", StringComparison.Ordinal))
            return FilterApplicationsByScope(userApps).FirstOrDefault();

        return userApps.FirstOrDefault();
    }

    private LegacyApplication? FindMatchingApplication(LegacyApplication app)
        => _legacyData.Applications.FirstOrDefault(candidate =>
            ReferenceEquals(candidate.Source, app.Source) ||
            string.Equals(candidate.Name, app.Name, StringComparison.OrdinalIgnoreCase) &&
            string.Equals(candidate.Type, app.Type, StringComparison.OrdinalIgnoreCase) &&
            string.Equals(candidate.MatchString, app.MatchString, StringComparison.OrdinalIgnoreCase));

    private LegacyApplication? FindApplicationForAction(LegacyAction action)
        => _legacyData.Applications.FirstOrDefault(app =>
            app.Actions.Any(candidate => ReferenceEquals(candidate.Source, action.Source)));

    private static string ActionScopeKey(LegacyApplication app)
        => $"app:{app.Name}|{app.MatchUsing}|{app.MatchString}";

    private static bool ShouldShowApplicationGroup(string groupName)
        => !string.Equals(groupName, "(默认)", StringComparison.OrdinalIgnoreCase) &&
           !string.Equals(groupName, "Internet", StringComparison.OrdinalIgnoreCase);

    private UIElement BuildGesturesPageCore()
    {
        var root = NewSection();
        var header = NewCardPanel(10);
        header.Children.Add(NewCardHeader(L("手势库", "Gesture Library", "手勢庫", "제스처 라이브러리"), L("支持大图标、绘制训练和详细信息视图。", "Supports large icons, drawing training, and detailed views.", "支援大圖示、繪製訓練與詳細資訊檢視。", "큰 아이콘, 그리기 훈련 및 상세 보기 지원."), L("新建手势", "New Gesture", "新增手勢", "새 제스처"), "新建手势"));
        header.Children.Add(NewSmallCommandBar([(L("绘制手势", "Draw Gesture", "繪製手勢", "제스처 그리기"), "绘制手势"), (L("后台训练手势", "Background Training", "背景訓練手勢", "백그라운드 훈련"), "后台训练手势"), (L("导入手势文件", "Import Gesture File", "匯入手勢檔案", "제스처 파일 가져오기"), "导入手势文件"), (L("导出手势文件", "Export Gesture File", "匯出手勢檔案", "제스처 파일 내보내기"), "导出手势文件")]));
        root.Children.Add(NewCard(header));

        var viewMode = new ComboBox
        {
            Header = IntentText("显示方式", "View"),
            MinWidth = 160,
            HorizontalAlignment = HorizontalAlignment.Left
        };
        foreach (var name in new[] { IntentText("列表", "List"), IntentText("网格", "Grid"), IntentText("磁贴", "Tiles") })
            viewMode.Items.Add(name);
        var mode = _pendingOptionUpdates.TryGetValue("GestureLibraryViewMode", out var pendingMode)
            && int.TryParse(pendingMode, out var pendingIndex) ? Math.Clamp(pendingIndex, 0, 2) : _legacyData.Options.GestureLibraryViewMode;
        viewMode.SelectedIndex = mode;
        // Selection toolbar, finger filter and search sit above the gesture groups.
        // groups is assigned before the toolbar's callback captures RenderGroups (CS0165).
        var groups = NewSection();
        var toolbar = NewGestureLibraryToolbar(viewMode, () => RenderGroups());
        root.Children.Add(toolbar);
        void RenderGroups()
        {
            groups.Children.Clear();
            _gestureTiles.Clear();
            var gestures = _legacyData.Gestures.Where(GestureMatchesLibraryFilter).ToArray();
            var filtered = _gestureFingerFilter != 0 || !string.IsNullOrWhiteSpace(_gestureSearch);
            void Group(string title, LegacyGesture[] items)
            {
                // While filtering, empty groups are noise.
                if (filtered && items.Length == 0) return;
                groups.Children.Add(viewMode.SelectedIndex == 0
                    ? NewGestureGroup(title, items, 0)
                    : NewGestureTileGroup(title, items, viewMode.SelectedIndex));
            }
            Group(L("1-2 指手势", "1-2 Finger Gestures", "1-2 指手勢", "1-2 손가락 제스처"), gestures.Where(g => g.FingerCount <= 2).ToArray());
            Group(L("3 指手势", "3 Finger Gestures", "3 指手勢", "3 손가락 제스처"), gestures.Where(g => g.FingerCount == 3).ToArray());
            var more = gestures.Where(g => g.FingerCount >= 4).ToArray();
            if (more.Length > 0)
                Group(L("更多手势", "More Gestures", "更多手勢", "더 많은 제스처"), more);
            if (filtered && groups.Children.Count == 0)
                groups.Children.Add(new TextBlock { Text = T("没有符合条件的手势", "No matching gestures"), Opacity = 0.68, Margin = new Thickness(4, 8, 4, 8) });
            UpdateGestureSelectionToolbar();
        }
        RenderGroups();
        viewMode.SelectionChanged += (_, _) =>
        {
            RenderGroups();
            UpdateOptionAndReload("GestureLibraryViewMode", viewMode.SelectedIndex.ToString(System.Globalization.CultureInfo.InvariantCulture));
        };
        root.Children.Add(groups);
        return root;
    }

}

