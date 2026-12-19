using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;

namespace PcInfo.Infrastructure;

/// <summary>
/// Mjuka rörelser för stilen "Mjuk": kort som lyfter när musen är över dem, och sidor som glider in.
/// Används bara i det ljusa temat (se Themes/SoftTheme.xaml).
/// </summary>
public static class SoftMotion
{
    private static readonly Duration Fast = new(TimeSpan.FromMilliseconds(220));
    private static readonly IEasingFunction Ease = Freeze(new CubicEase { EasingMode = EasingMode.EaseOut });

    private static IEasingFunction Freeze(CubicEase e) { e.Freeze(); return e; }

    // ----- Kort som lyfter -----

    public static readonly DependencyProperty HoverLiftProperty = DependencyProperty.RegisterAttached(
        "HoverLift", typeof(bool), typeof(SoftMotion), new PropertyMetadata(false, OnHoverLiftChanged));

    public static bool GetHoverLift(DependencyObject d) => (bool)d.GetValue(HoverLiftProperty);
    public static void SetHoverLift(DependencyObject d, bool value) => d.SetValue(HoverLiftProperty, value);

    private static void OnHoverLiftChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not FrameworkElement el) return;
        el.MouseEnter -= Lift;
        el.MouseLeave -= Drop;
        if (e.NewValue is not true) return;
        el.MouseEnter += Lift;
        el.MouseLeave += Drop;
    }

    private static void Lift(object sender, System.Windows.Input.MouseEventArgs e) => Animate((FrameworkElement)sender, up: true);
    private static void Drop(object sender, System.Windows.Input.MouseEventArgs e) => Animate((FrameworkElement)sender, up: false);

    private static void Animate(FrameworkElement el, bool up)
    {
        // Egna, ofrysta objekt per kort – värden från en stil är frysta och kan inte animeras.
        if (el.RenderTransform is not TranslateTransform { IsFrozen: false } move)
            el.RenderTransform = move = new TranslateTransform();
        if (el.Effect is DropShadowEffect { IsFrozen: true } frozen)
            el.Effect = frozen.Clone();

        move.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(up ? -4 : 0, Fast) { EasingFunction = Ease });
        if (el.Effect is DropShadowEffect shadow)
        {
            shadow.BeginAnimation(DropShadowEffect.BlurRadiusProperty, new DoubleAnimation(up ? 42 : 30, Fast) { EasingFunction = Ease });
            shadow.BeginAnimation(DropShadowEffect.ShadowDepthProperty, new DoubleAnimation(up ? 14 : 8, Fast) { EasingFunction = Ease });
            shadow.BeginAnimation(DropShadowEffect.OpacityProperty, new DoubleAnimation(up ? 0.18 : 0.10, Fast) { EasingFunction = Ease });
        }
    }

    // ----- Sidor som glider in -----

    /// <summary>Tonar in en sida och låter den glida upp en bit (som på rolfit.se).</summary>
    public static void FadeIn(FrameworkElement el)
    {
        var move = new TranslateTransform(0, 10);
        el.RenderTransform = move;
        var dur = new Duration(TimeSpan.FromMilliseconds(320));
        el.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0, 1, dur) { EasingFunction = Ease });
        move.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(10, 0, dur) { EasingFunction = Ease });
    }
}
