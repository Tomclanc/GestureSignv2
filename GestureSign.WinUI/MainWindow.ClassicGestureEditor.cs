using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GestureSign.PointPatterns;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Windows.UI.ViewManagement;
using DrawingPoint = System.Drawing.Point;

namespace GestureSign.WinUI;

public sealed partial class MainWindow
{
    private sealed record ClassicGestureResult(string Name,
        IReadOnlyList<IReadOnlyList<IReadOnlyList<(double X, double Y)>>>? Stages, LegacyGesture? Similar);

    private string NewClassicGestureName()
    {
        string name;
        do { name = Guid.NewGuid().ToString("N")[..6].ToUpperInvariant(); }
        while (_legacyData.Gestures.Any(gesture => string.Equals(gesture.Name, name, StringComparison.OrdinalIgnoreCase)));
        return name;
    }

    private async Task<ClassicGestureResult?> ShowClassicGestureEditorAsync(string title, LegacyGesture? original,
        string? initialBinding = null, UIElement? gestureOptions = null, StackPanel? advanced = null,
        Func<string?>? validateSettings = null, bool allowEmpty = false, Action<string, bool>? gestureChanged = null)
    {
        var status = new TextBlock { TextWrapping = TextWrapping.Wrap };
        var validation = new TextBlock { TextWrapping = TextWrapping.Wrap };
        var stagePicker = NewGestureStagePicker();
        var points = new List<List<(double X, double Y)>>();
        var captureGate = new SemaphoreSlim(1, 1);
        var previewStages = original is null ? [] : LegacyDataStore.ReadGestureStages(original);
        IReadOnlyList<IReadOnlyList<IReadOnlyList<(double X, double Y)>>>? captured = null;
        IReadOnlyList<IReadOnlyList<IReadOnlyList<(double X, double Y)>>> prefix = [];
        LegacyGesture? similar = null;
        var name = initialBinding ?? original?.Name ?? "";
        var captureRequested = true;
        var localDrawing = false;
        var open = false;
        var active = true;
        var gestureTabSelected = true;
        Action<string>? refreshLibrarySelection = null;
        Storyboard? tabTransition = null;
        var width = Root.ActualWidth > 0 ? Math.Clamp(Root.ActualWidth - 88, 340, 580) : ActionDialogContentWidth;
        var gestureNameInput = initialBinding is null ? null : new TextBox();
        var gestureNameCard = gestureNameInput is null ? null :
            NewActionSettingsCard(NewActionSettingRow(T("手势名称", "Gesture name"), gestureNameInput));

        // The callbacks run after the drawing surface and its redraw control have been created.
        FrameworkElement drawing = null!;
        Action<IReadOnlyList<IReadOnlyList<(double X, double Y)>>> showPreview = null!;
        Button redraw = null!;
        drawing = NewInlineGestureDrawingPanel(points, out showPreview, out redraw,
            width: width - (advanced is null ? 20 : 42), inputDetected: (_, _) => PauseForLocalDrawing(),
            drawingCompleted: () => ApplyRecording([points.Where(stroke => stroke.Count >= 2)
                .Select(stroke => (IReadOnlyList<(double X, double Y)>)stroke.ToArray()).ToArray()]),
            drawingAborted: ResumeAfterLocalDrawing, useActionEditorSurface: advanced is not null);
        var frame = new Border { Child = drawing, Background = advanced is null ? SubtleBrush() : null };
        redraw.Content = L("重训", "Retrain", "重訓", "다시 훈련");

        bool CanCapture() => open && active && gestureTabSelected && captureRequested && !localDrawing;

        void UpdatePreview()
        {
            drawing.IsHitTestVisible = captureRequested;
            redraw.Visibility = captureRequested ? Visibility.Collapsed : Visibility.Visible;
            if (gestureNameCard is not null)
                gestureNameCard.Visibility = captured is not null && similar is null ? Visibility.Visible : Visibility.Collapsed;
            if (previewStages.Count > 0)
                showPreview(previewStages[0]);
            refreshLibrarySelection?.Invoke(name);
            gestureChanged?.Invoke(name, previewStages.Any(stage => stage.Count > 1));
        }

        void BeginRedraw(bool append)
        {
            prefix = append ? previewStages : [];
            validation.Text = "";
            captureRequested = true;
            UpdatePreview();
            _ = UpdateCaptureAsync(restart: true);
        }

        void ApplyRecording(IReadOnlyList<IReadOnlyList<IReadOnlyList<(double X, double Y)>>> stages)
        {
            localDrawing = false;
            var recording = prefix.Concat(stages).ToArray();
            prefix = [];
            similar = FindClassicGestureMatch(recording);
            var reuseOther = similar is not null && !ReferenceEquals(similar.Source, original?.Source);
            captured = reuseOther ? null : recording;
            previewStages = reuseOther ? LegacyDataStore.ReadGestureStages(similar!) : recording;
            name = similar?.Name ?? "";
            if (gestureNameInput is not null && similar is null &&
                string.IsNullOrEmpty(gestureNameInput.PlaceholderText))
                gestureNameInput.PlaceholderText = NewClassicGestureName();
            status.Text = reuseOther
                ? F("已录制手势 {0}。点击保存后应用。", "Recorded gesture {0}. Click Save to apply it.", GestureDisplayName(similar!))
                : F("已录制 {0} 段，保存动作后生效。", "Recorded {0} stage(s). Save the action to apply.", previewStages.Count);
            validation.Text = "";
            captureRequested = false;
            UpdatePreview();
        }

        async Task UpdateCaptureAsync(bool restart = false)
        {
            await captureGate.WaitAsync();
            try
            {
                if (ReferenceEquals(_pendingTrainingStatus, status) && (restart || !CanCapture()))
                    await StopEditorTrainingAsync();
                if (!CanCapture() || _trainingPipeServer.IsRunning) return;
                await _editorTrainingStop;
                if (!CanCapture() || _trainingPipeServer.IsRunning) return;
                // Double-click appends one new stage to the existing preview, as in GestureSign 8.1.
                var stagesToCapture = prefix.Count > 0 ? 1 : stagePicker.SelectedIndex + 1;
                await StartGestureTrainingForNameAsync("", stagesToCapture, status, input =>
                {
                    if (CanCapture()) ApplyRecording(input.Stages);
                }, onTimeout: () => UpdateCaptureAsync());
            }
            finally { captureGate.Release(); }
        }

        void PauseForLocalDrawing()
        {
            localDrawing = true;
            _ = UpdateCaptureAsync();
        }

        void ResumeAfterLocalDrawing()
        {
            localDrawing = false;
            UpdatePreview();
            _ = UpdateCaptureAsync();
        }

        void UseLibraryGesture(string selectedName, LegacyGesture? gesture)
        {
            prefix = [];
            captured = null;
            similar = null;
            previewStages = gesture is null ? [] : LegacyDataStore.ReadGestureStages(gesture);
            name = selectedName;
            if (gestureNameInput is not null)
            {
                gestureNameInput.Text = "";
                gestureNameInput.PlaceholderText = "";
            }
            captureRequested = true;
            status.Text = "";
            validation.Text = "";
            UpdatePreview();
            if (previewStages.Count == 0) showPreview([]);
            _ = UpdateCaptureAsync(restart: true);
        }

        redraw.Click += (_, _) => BeginRedraw(append: false);
        frame.DoubleTapped += (_, _) =>
        {
            if (previewStages.Count is 0 or >= 3) return;
            BeginRedraw(append: true);
        };
        frame.Tapped += (_, _) =>
        {
            if (CanCapture() && !_trainingPipeServer.IsRunning)
                _ = UpdateCaptureAsync();
        };
        stagePicker.SelectionChanged += async (_, _) => await UpdateCaptureAsync(restart: true);
        UpdatePreview();

        var capturePanel = NewCardPanel(8);
        if (advanced is null)
        {
            capturePanel.Children.Add(frame);
            capturePanel.Children.Add(status);
            capturePanel.Children.Add(redraw);
        }
        else
        {
            redraw.HorizontalAlignment = HorizontalAlignment.Right;
            redraw.HorizontalContentAlignment = HorizontalAlignment.Center;
            redraw.VerticalContentAlignment = VerticalAlignment.Center;
            status.Visibility = Visibility.Collapsed;
            status.RegisterPropertyChangedCallback(TextBlock.TextProperty, (_, _) =>
                status.Visibility = string.IsNullOrWhiteSpace(status.Text) ? Visibility.Collapsed : Visibility.Visible);
            capturePanel.Children.Add(NewActionSettingsCard(NewActionSettingRow(T("预览", "Preview"), redraw), frame, status));
        }
        if (initialBinding is not null)
            capturePanel.Children.Add(NewActionSettingsCard(NewActionGestureLibrary(name, UseLibraryGesture, out refreshLibrarySelection)));
        if (gestureNameCard is not null)
            capturePanel.Children.Add(gestureNameCard);
        if (gestureOptions is not null)
            capturePanel.Children.Add(NewActionSettingsCard(gestureOptions));

        var panel = NewCardPanel(8);
        panel.Width = width;
        Action? selectAdvancedTab = null;
        UIElement dialogContent;
        if (advanced is null)
        {
            panel.Children.Add(capturePanel);
            panel.Children.Add(stagePicker);
            panel.Children.Add(validation);
            dialogContent = NewDialogScrollContent(panel);
        }
        else
        {
            var stageLabel = (string)stagePicker.Header;
            stagePicker.Header = null;
            stagePicker.HorizontalAlignment = HorizontalAlignment.Right;
            advanced.Children.Insert(0, NewActionSettingsCard(NewActionSettingRow(stageLabel, stagePicker)));
            capturePanel.Padding = advanced.Padding = new Thickness(8, 12, 8, 6);
            var gestureScroll = NewDialogScrollContent(capturePanel);
            var advancedScroll = NewDialogScrollContent(advanced);
            gestureScroll.Height = advancedScroll.Height = Math.Min(510, gestureScroll.MaxHeight - 56);
            var gestureTab = new TabViewItem
            {
                Header = L("手势", "Gestures", "手勢", "제스처"),
                HorizontalContentAlignment = HorizontalAlignment.Center,
                VerticalContentAlignment = VerticalAlignment.Center,
                IsClosable = false,
                Content = gestureScroll
            };
            var advancedTab = new TabViewItem
            {
                Header = T("高级选项", "Advanced options"),
                HorizontalContentAlignment = HorizontalAlignment.Center,
                VerticalContentAlignment = VerticalAlignment.Center,
                IsClosable = false,
                Content = advancedScroll
            };
            var tabs = new TabView
            {
                IsAddTabButtonVisible = false,
                CanDragTabs = false,
                CanReorderTabs = false,
                TabWidthMode = TabViewWidthMode.Equal
            };
            tabs.TabItems.Add(gestureTab);
            tabs.TabItems.Add(advancedTab);
            tabs.SelectedItem = gestureTab;
            panel.Children.Add(tabs);
            validation.Visibility = Visibility.Collapsed;
            panel.Children.Add(validation);
            dialogContent = panel;
            var effects = new UISettings();
            tabs.SelectionChanged += async (_, _) =>
            {
                var selectGesture = ReferenceEquals(tabs.SelectedItem, gestureTab);
                if (gestureTabSelected == selectGesture) return;
                gestureTabSelected = selectGesture;
                tabTransition?.Stop();
                if (open && effects.AnimationsEnabled)
                {
                    var direction = selectGesture ? -1 : 1;
                    if (tabs.FlowDirection == FlowDirection.RightToLeft) direction = -direction;
                    tabTransition = CreateActionTabTransition(selectGesture ? gestureScroll : advancedScroll, direction);
                    tabTransition.Begin();
                }
                await UpdateCaptureAsync();
            };
            selectAdvancedTab = () => tabs.SelectedItem = advancedTab;
        }
        var dialog = new ContentDialog
        {
            Title = title,
            Content = dialogContent,
            PrimaryButtonText = T("保存", "Save"),
            CloseButtonText = L("取消", "Cancel", "取消", "취소"),
            DefaultButton = ContentDialogButton.Primary
        };
        dialog.Resources["ContentDialogMaxWidth"] = width + 48;
        if (advanced is not null)
        {
            dialog.PrimaryButtonStyle = NewCenteredActionDialogButtonStyle("AccentButtonStyle");
            dialog.CloseButtonStyle = NewCenteredActionDialogButtonStyle("DefaultButtonStyle");
        }
        dialog.PrimaryButtonClick += (_, args) =>
        {
            var error = validateSettings?.Invoke();
            if (error is not null) selectAdvancedTab?.Invoke();
            if (error is null && !allowEmpty && previewStages.Count == 0)
                error = T("请先画一个手势。", "Draw a gesture first.");
            args.Cancel = error is not null;
            validation.Text = error ?? "";
            if (advanced is not null)
                validation.Visibility = error is null ? Visibility.Collapsed : Visibility.Visible;
            if (error is not null) validation.StartBringIntoView();
        };
        dialog.Opened += async (_, _) =>
        {
            open = true;
            await UpdateCaptureAsync();
        };
        dialog.Closing += (_, _) =>
        {
            open = false;
            _ = UpdateCaptureAsync();
        };
        void ActivationChanged(object sender, WindowActivatedEventArgs args)
        {
            active = args.WindowActivationState != WindowActivationState.Deactivated;
            _ = UpdateCaptureAsync();
        }
        Activated += ActivationChanged;
        try
        {
            if (await ShowDialogAsync(dialog) != ContentDialogResult.Primary) return null;
            if (gestureNameInput is not null && captured is not null && similar is null)
            {
                name = gestureNameInput.Text.Trim();
                if (name.Length == 0) name = gestureNameInput.PlaceholderText;
                if (Enumerable.Range(1, 36).Any(index =>
                        string.Equals(BuiltInGestureNameFromIndex(index), name, StringComparison.OrdinalIgnoreCase)))
                    name += " 2";
            }
            return new ClassicGestureResult(name, captured, similar);
        }
        finally
        {
            open = false;
            tabTransition?.Stop();
            Activated -= ActivationChanged;
            await UpdateCaptureAsync();
        }
    }

    private static Storyboard CreateActionTabTransition(ScrollViewer content, int direction)
    {
        var slide = new TranslateTransform();
        content.RenderTransform = slide;
        var transition = new Storyboard { FillBehavior = FillBehavior.Stop };

        void AddAnimation(DependencyObject target, string property, double from, double to)
        {
            var animation = new DoubleAnimation
            {
                From = from,
                To = to,
                Duration = new Duration(TimeSpan.FromMilliseconds(180)),
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut },
                EnableDependentAnimation = true
            };
            Storyboard.SetTarget(animation, target);
            Storyboard.SetTargetProperty(animation, property);
            transition.Children.Add(animation);
        }

        AddAnimation(slide, nameof(TranslateTransform.X), direction * 10, 0);
        AddAnimation(content, nameof(UIElement.Opacity), 0.7, 1);
        return transition;
    }

    private static Style NewCenteredActionDialogButtonStyle(string baseStyle)
    {
        var style = new Style(typeof(Button)) { BasedOn = ThemeStyle(baseStyle) };
        style.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Center));
        style.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Center));
        style.Setters.Add(new Setter(Control.PaddingProperty, new Thickness(11, 5, 11, 5)));
        return style;
    }

    private LegacyGesture? FindClassicGestureMatch(IReadOnlyList<IReadOnlyList<IReadOnlyList<(double X, double Y)>>> stages)
    {
        const double threshold = 80;
        var analyzer = new PointPatternAnalyzer();
        var capture = stages.Select(MatchStrokes).ToArray();
        LegacyGesture? best = null;
        double bestScore = 0;
        foreach (var gesture in _legacyData.Gestures)
        {
            var template = LegacyDataStore.ReadGestureStages(gesture);
            if (template.Count != capture.Length) continue;
            double total = 0;
            for (var stage = 0; stage < capture.Length; stage++)
            {
                var strokes = MatchStrokes(template[stage]);
                if (strokes.Length != capture[stage].Length || strokes.Length == 0)
                {
                    total = 0;
                    break;
                }

                var probabilities = strokes.Select((stroke, index) =>
                    analyzer.GetPointPatternMatchResult(stroke, capture[stage][index]).Probability).ToArray();
                if (probabilities.Any(probability => !(probability > threshold)))
                {
                    total = 0;
                    break;
                }
                total += probabilities.Sum();
            }
            if (total <= bestScore) continue;
            best = gesture;
            bestScore = total;
        }
        return best;

        static PointsPatternSet[] MatchStrokes(IEnumerable<IReadOnlyList<(double X, double Y)>> strokes) =>
            GestureSign.Shared.GestureStrokeOrder.ByStart(strokes.Where(stroke => stroke.Count > 0),
                stroke => stroke[0].X, stroke => stroke[0].Y)
            .Select(stroke => new PointsPatternSet("", stroke
                .Select(point => new DrawingPoint((int)Math.Round(point.X), (int)Math.Round(point.Y))).ToArray()))
            .ToArray();
    }
}
