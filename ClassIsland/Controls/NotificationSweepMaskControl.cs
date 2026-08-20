using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace ClassIsland.Controls;

public class NotificationSweepMaskControl : Control
{
    public static readonly StyledProperty<IBrush?> FillProperty =
        AvaloniaProperty.Register<NotificationSweepMaskControl, IBrush?>(nameof(Fill));

    public static readonly StyledProperty<double> ProgressProperty =
        AvaloniaProperty.Register<NotificationSweepMaskControl, double>(nameof(Progress));

    public static readonly StyledProperty<bool> IsRevealingProperty =
        AvaloniaProperty.Register<NotificationSweepMaskControl, bool>(nameof(IsRevealing));

    public IBrush? Fill
    {
        get => GetValue(FillProperty);
        set => SetValue(FillProperty, value);
    }

    public double Progress
    {
        get => GetValue(ProgressProperty);
        set => SetValue(ProgressProperty, value);
    }

    public bool IsRevealing
    {
        get => GetValue(IsRevealingProperty);
        set => SetValue(IsRevealingProperty, value);
    }

    public NotificationSweepMaskControl()
    {
        this.GetObservable(FillProperty).Subscribe(_ => InvalidateVisual());
        this.GetObservable(ProgressProperty).Subscribe(_ => InvalidateVisual());
        this.GetObservable(IsRevealingProperty).Subscribe(_ => InvalidateVisual());
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);

        var width = Bounds.Width;
        var height = Bounds.Height;
        if (width <= 0 || height <= 0 || Fill == null)
        {
            return;
        }

        var progress = Math.Clamp(Progress, 0, 1);
        if ((!IsRevealing && progress <= 0) || (IsRevealing && progress >= 1))
        {
            return;
        }

        if ((!IsRevealing && progress >= 1) || (IsRevealing && progress <= 0))
        {
            context.FillRectangle(Fill, new Rect(Bounds.Size));
            return;
        }

        var rectangle = IsRevealing
            ? new Rect(width * progress, 0, width * (1 - progress), height)
            : new Rect(0, 0, width * progress, height);
        context.FillRectangle(Fill, rectangle);
    }
}
