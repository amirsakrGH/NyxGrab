using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;

namespace NyxGrab.Views;

/// <summary>Shown while a link is being fetched. Animates only while visible, and not at all when Windows' animations are off.</summary>
public partial class LoadingIndicator : UserControl
{
    readonly Storyboard _run;

    public LoadingIndicator()
    {
        InitializeComponent();
        _run = (Storyboard)Resources["Run"];

        // seven bars of a sound wave; each one bounces a little later than the one before
        var bar = (Style)Resources["Bar"];
        for (var i = 0; i < 7; i++)
        {
            var scale = new ScaleTransform(1, 0.3);
            Wave.Children.Add(new Rectangle { Style = bar, RenderTransform = scale });
            var bounce = new DoubleAnimation(0.25, 1, TimeSpan.FromSeconds(0.45))
            {
                AutoReverse = true,
                RepeatBehavior = RepeatBehavior.Forever,
                BeginTime = TimeSpan.FromSeconds(i * 0.09),
                EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut },
            };
            Storyboard.SetTarget(bounce, Wave.Children[i]);
            Storyboard.SetTargetProperty(bounce, new PropertyPath("RenderTransform.ScaleY"));
            _run.Children.Add(bounce);
        }

        IsVisibleChanged += (_, e) =>
        {
            if ((bool)e.NewValue && SystemParameters.ClientAreaAnimation) _run.Begin(this, true);
            else _run.Stop(this);
        };
    }
}
