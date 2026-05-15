using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace QuickNote.Helpers;

public static class AnimationHelper
{
    public static void FadeIn(FrameworkElement element, double durationMs = 200)
    {
        var anim = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(durationMs))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        };
        element.BeginAnimation(UIElement.OpacityProperty, anim);
    }

    public static void FadeOut(FrameworkElement element, double durationMs = 150, Action? onComplete = null)
    {
        var anim = new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(durationMs))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseIn }
        };
        if (onComplete != null)
            anim.Completed += (_, _) => onComplete();
        element.BeginAnimation(UIElement.OpacityProperty, anim);
    }

    public static void SlideFromRight(FrameworkElement element, double fromX = 380, double durationMs = 250)
    {
        element.Margin = new Thickness(fromX, 0, -fromX, 0);
        var anim = new ThicknessAnimation(
            new Thickness(fromX, 0, -fromX, 0),
            new Thickness(0, 0, 0, 0),
            TimeSpan.FromMilliseconds(durationMs))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseInOut }
        };
        element.BeginAnimation(FrameworkElement.MarginProperty, anim);
        FadeIn(element, (int)durationMs);
    }

    public static void ElasticGrow(FrameworkElement element, double fromScale, double toScale, double durationMs = 300)
    {
        var scaleTransform = new ScaleTransform(fromScale, fromScale);
        element.RenderTransform = scaleTransform;
        element.RenderTransformOrigin = new System.Windows.Point(0.5, 0.5);

        var anim = new DoubleAnimation(fromScale, toScale, TimeSpan.FromMilliseconds(durationMs))
        {
            EasingFunction = new ElasticEase
            {
                EasingMode = EasingMode.EaseOut,
                Oscillations = 1,
                Springiness = 5
            }
        };
        scaleTransform.BeginAnimation(ScaleTransform.ScaleXProperty, anim);
        scaleTransform.BeginAnimation(ScaleTransform.ScaleYProperty, anim);
    }
}
