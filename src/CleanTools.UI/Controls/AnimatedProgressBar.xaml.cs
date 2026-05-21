using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Animation;

namespace CleanTools.UI.Controls;

public partial class AnimatedProgressBar : UserControl
{
    public static readonly DependencyProperty ProgressProperty =
        DependencyProperty.Register(
            nameof(Progress),
            typeof(double),
            typeof(AnimatedProgressBar),
            new PropertyMetadata(0.0, OnProgressChanged));

    public static readonly DependencyProperty StatusTextProperty =
        DependencyProperty.Register(
            nameof(StatusText),
            typeof(string),
            typeof(AnimatedProgressBar),
            new PropertyMetadata(string.Empty));

    public double Progress
    {
        get => (double)GetValue(ProgressProperty);
        set => SetValue(ProgressProperty, value);
    }

    public string StatusText
    {
        get => (string)GetValue(StatusTextProperty);
        set => SetValue(StatusTextProperty, value);
    }

    public AnimatedProgressBar()
    {
        InitializeComponent();
    }

    private static void OnProgressChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is AnimatedProgressBar progressBar)
        {
            progressBar.AnimateProgress((double)e.NewValue);
        }
    }

    private void AnimateProgress(double newValue)
    {
        var targetWidth = ActualWidth * (newValue / 100.0);

        var animation = new DoubleAnimation
        {
            To = targetWidth,
            Duration = TimeSpan.FromMilliseconds(300),
            EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
        };

        ProgressFill.BeginAnimation(WidthProperty, animation);
    }

    protected override void OnRenderSizeChanged(SizeChangedInfo sizeInfo)
    {
        base.OnRenderSizeChanged(sizeInfo);
        
        if (sizeInfo.WidthChanged)
        {
            // 更新进度条宽度
            var targetWidth = ActualWidth * (Progress / 100.0);
            ProgressFill.Width = targetWidth;
        }
    }
}
