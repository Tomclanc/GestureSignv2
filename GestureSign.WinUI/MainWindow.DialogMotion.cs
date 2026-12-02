using System;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Windows.UI.ViewManagement;

namespace GestureSign.WinUI;

public sealed partial class MainWindow
{
    partial void SetDialogEntrance(ContentDialog dialog)
    {
        if (!new UISettings().AnimationsEnabled) return;

        void OnOpened(ContentDialog sender, ContentDialogOpenedEventArgs args)
        {
            dialog.Opened -= OnOpened;
            if (FindDialogCard(dialog) is not { } card) return;

            // Keep the native zoom and fade. The separate transform adds a
            // small upward movement to the card while the overlay stays put.
            var nativeTransform = card.RenderTransform;
            var entrance = new TranslateTransform { Y = 12 };
            var transforms = new TransformGroup();
            if (nativeTransform is not null) transforms.Children.Add(nativeTransform);
            transforms.Children.Add(entrance);
            card.RenderTransform = transforms;

            var animation = new DoubleAnimation
            {
                From = 12,
                To = 0,
                Duration = new Duration(TimeSpan.FromMilliseconds(200)),
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut },
                EnableDependentAnimation = true
            };
            Storyboard.SetTarget(animation, entrance);
            Storyboard.SetTargetProperty(animation, nameof(TranslateTransform.Y));
            var story = new Storyboard();
            story.Children.Add(animation);

            void Finish()
            {
                dialog.Closed -= OnClosed;
                story.Stop();
                card.RenderTransform = nativeTransform;
            }
            void OnClosed(ContentDialog closedDialog, ContentDialogClosedEventArgs _) => Finish();
            story.Completed += (_, _) => Finish();
            dialog.Closed += OnClosed;
            story.Begin();
        }

        dialog.Opened += OnOpened;
    }

    private static Border? FindDialogCard(DependencyObject node)
    {
        if (node is Border { Name: "BackgroundElement" } card) return card;

        for (var index = 0; index < VisualTreeHelper.GetChildrenCount(node); index++)
        {
            if (FindDialogCard(VisualTreeHelper.GetChild(node, index)) is { } child)
                return child;
        }
        return null;
    }
}
