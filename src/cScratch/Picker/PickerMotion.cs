using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media.Animation;
using Windows.Foundation;

namespace cScratch.Picker;

/// <summary>Names the durations and curves of the picker and of the floating find bar, and builds keyframe animations from them.</summary>
internal static class PickerMotion
{
    public const string WidthProperty = "Width";
    public const string HeightProperty = "Height";
    public const string OpacityProperty = "Opacity";
    public const string TranslateYProperty = "TranslateY";

    /// <summary>Distance the results travel while they fade in, and back while they fade out.</summary>
    public const double ResultsSlideOffset = -8;

    /// <summary>Distance a floating bar rises while it fades in, and sinks again while it fades out.</summary>
    public const double FloatSlideOffset = 16;

    /// <summary>Space kept between the open box and the window edges on narrow windows.</summary>
    public const double WindowEdgeMargin = 24;

    // Fluent decelerate: elements settle into place.
    private static readonly PickerMotionCurve decelerate = new(new Point(0.1, 0.9), new Point(0.2, 1));

    // Fluent accelerate: elements speed away when they leave.
    private static readonly PickerMotionCurve accelerate = new(new Point(0.7, 0), new Point(1, 0.5));

    public static readonly PickerMotionStep GrowIn = new(TimeSpan.Zero, TimeSpan.FromMilliseconds(250), decelerate);
    public static readonly PickerMotionStep OverlayIn = new(TimeSpan.Zero, TimeSpan.FromMilliseconds(200), decelerate);
    public static readonly PickerMotionStep ChromeIn = new(TimeSpan.Zero, TimeSpan.FromMilliseconds(200), decelerate);
    public static readonly PickerMotionStep PromptOut = new(TimeSpan.Zero, TimeSpan.FromMilliseconds(100), accelerate);
    public static readonly PickerMotionStep SearchIn = new(TimeSpan.FromMilliseconds(100), TimeSpan.FromMilliseconds(150), decelerate);
    public static readonly PickerMotionStep FloatIn = new(TimeSpan.Zero, TimeSpan.FromMilliseconds(200), decelerate);
    public static readonly PickerMotionStep MessageIn = new(TimeSpan.Zero, TimeSpan.FromMilliseconds(150), decelerate);
    public static readonly PickerMotionStep ResultsIn = new(TimeSpan.Zero, TimeSpan.FromMilliseconds(200), decelerate);
    public static readonly PickerMotionStep ResultsOpenIn = new(TimeSpan.FromMilliseconds(100), TimeSpan.FromMilliseconds(200), decelerate);

    public static readonly PickerMotionStep ShrinkOut = new(TimeSpan.Zero, TimeSpan.FromMilliseconds(150), accelerate);
    public static readonly PickerMotionStep OverlayOut = new(TimeSpan.Zero, TimeSpan.FromMilliseconds(150), accelerate);
    public static readonly PickerMotionStep ChromeOut = new(TimeSpan.Zero, TimeSpan.FromMilliseconds(150), accelerate);
    public static readonly PickerMotionStep SearchOut = new(TimeSpan.Zero, TimeSpan.FromMilliseconds(100), accelerate);
    public static readonly PickerMotionStep PromptIn = new(TimeSpan.FromMilliseconds(50), TimeSpan.FromMilliseconds(150), decelerate);
    public static readonly PickerMotionStep FloatOut = new(TimeSpan.Zero, TimeSpan.FromMilliseconds(150), accelerate);
    public static readonly PickerMotionStep MessageOut = new(TimeSpan.Zero, TimeSpan.FromMilliseconds(150), accelerate);
    public static readonly PickerMotionStep ResultsOut = new(TimeSpan.Zero, TimeSpan.FromMilliseconds(150), accelerate);

    /// <summary>Adds an animation that moves the property from wherever it is to the target value; layout properties opt in to dependent animation.</summary>
    public static void Animate(Storyboard storyboard, DependencyObject target, string property, double to, PickerMotionStep step, bool affectsLayout)
    {
        DoubleAnimationUsingKeyFrames animation = new()
        {
            BeginTime = step.Delay,
            EnableDependentAnimation = affectsLayout
        };
        animation.KeyFrames.Add(new SplineDoubleKeyFrame
        {
            KeyTime = KeyTime.FromTimeSpan(step.Duration),
            Value = to,
            KeySpline = new KeySpline { ControlPoint1 = step.Curve.First, ControlPoint2 = step.Curve.Second }
        });
        Storyboard.SetTarget(animation, target);
        Storyboard.SetTargetProperty(animation, property);
        storyboard.Children.Add(animation);
    }
}

/// <summary>The two control points of a cubic Bezier easing curve.</summary>
internal readonly record struct PickerMotionCurve(Point First, Point Second);

/// <summary>When one animation starts, how long it runs and the curve it follows.</summary>
internal readonly record struct PickerMotionStep(TimeSpan Delay, TimeSpan Duration, PickerMotionCurve Curve);
