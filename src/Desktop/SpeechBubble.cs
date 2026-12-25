#if NET10_0_OR_GREATER
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Shapes;

namespace TienLinh;

internal sealed class SpeechBubble : Window
{
    const double PadX = 12;
    const double PadY = 8;
    const double TailHeight = 9;
    const double ShadowMargin = 6;

    readonly Path bubblePath = new()
    {
        Stroke = Frozen(Color.FromRgb(178, 148, 228)),
        StrokeThickness = 1.8,
        StrokeLineJoin = PenLineJoin.Round,
        Fill = FrozenGradient(Color.FromArgb(250, 255, 253, 255), Color.FromArgb(248, 243, 233, 255)),
        Effect = new DropShadowEffect
        {
            Color = Color.FromRgb(64, 42, 110),
            BlurRadius = 12,
            ShadowDepth = 2,
            Opacity = 0.25
        }
    };

    readonly TextBlock label = new()
    {
        FontSize = 11,
        FontWeight = FontWeights.SemiBold,
        Foreground = Frozen(Color.FromRgb(62, 40, 99)),
        TextWrapping = TextWrapping.Wrap,
        MaxWidth = 135,
        TextAlignment = TextAlignment.Center,
        VerticalAlignment = VerticalAlignment.Center,
        HorizontalAlignment = HorizontalAlignment.Center
    };

    readonly Button closeBtn;
    readonly Grid rootGrid = new();
    readonly Border contentHost;

    static SolidColorBrush Frozen(Color c)
    {
        var b = new SolidColorBrush(c);
        b.Freeze();
        return b;
    }

    static LinearGradientBrush FrozenGradient(Color top, Color bottom)
    {
        var g = new LinearGradientBrush(top, bottom, new Point(0.2, 0), new Point(0.8, 1));
        g.Freeze();
        return g;
    }

    public SpeechBubble()
    {
        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.NoResize;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        ShowActivated = false;
        ShowInTaskbar = false;
        SizeToContent = SizeToContent.WidthAndHeight;
        Topmost = true;

        closeBtn = new Button
        {
            Content = "✕",
            FontSize = 8,
            FontWeight = FontWeights.Bold,
            Foreground = Frozen(Color.FromRgb(138, 112, 182)),
            Background = Brushes.Transparent,
            BorderThickness = new Thickness(0),
            Padding = new Thickness(3, 1, 3, 1),
            Cursor = Cursors.Hand,
            ToolTip = "Tắt thoại",
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Top,
            Opacity = 0.55
        };
        closeBtn.MouseEnter += (_, _) => closeBtn.Opacity = 1.0;
        closeBtn.MouseLeave += (_, _) => closeBtn.Opacity = 0.55;
        closeBtn.Click += (_, _) => Hide();

        contentHost = new Border
        {
            Padding = new Thickness(PadX, PadY, PadX, PadY + TailHeight),
            Child = label
        };

        rootGrid.Margin = new Thickness(ShadowMargin);
        rootGrid.Children.Add(bubblePath);
        rootGrid.Children.Add(contentHost);
        rootGrid.Children.Add(closeBtn);
        Content = rootGrid;
    }

    public void ShowMessage(string text, Rect petBoundsPx, bool facingRight, double headTopRatio, Rect workAreaPx, bool topmost, nint petHwnd = 0)
    {
        label.Text = text;
        Topmost = topmost;

        label.Measure(new Size(label.MaxWidth, double.PositiveInfinity));
        Size textSize = label.DesiredSize;

        double ovalW = Math.Max(70, Math.Ceiling(textSize.Width * 1.04 + PadX * 2));
        double ovalH = Math.Max(38, Math.Ceiling(Math.Max(textSize.Height * 1.06 + PadY * 2, ovalW * 0.45)));

        contentHost.Width = ovalW;
        contentHost.Height = ovalH + TailHeight;
        contentHost.Padding = new Thickness(PadX, PadY, PadX, PadY + TailHeight);

        closeBtn.Margin = new Thickness(0, Math.Max(4, ovalH * 0.14), Math.Max(9, ovalW * 0.12), 0);

        var dpi = VisualTreeHelper.GetDpi(this);
        double dpiX = dpi.DpiScaleX > 0 ? dpi.DpiScaleX : 1.0;
        double dpiY = dpi.DpiScaleY > 0 ? dpi.DpiScaleY : 1.0;

        double waLeft = workAreaPx.Left / dpiX;
        double waTop = workAreaPx.Top / dpiY;
        double waRight = workAreaPx.Right / dpiX;
        double waBottom = workAreaPx.Bottom / dpiY;

        double petLeft = petBoundsPx.Left / dpiX;
        double petTop = petBoundsPx.Top / dpiY;
        double petW = petBoundsPx.Width / dpiX;
        double petH = petBoundsPx.Height / dpiY;
        double petCenterX = petLeft + petW / 2;

        double winW = ovalW + ShadowMargin * 2;
        double winH = ovalH + TailHeight + ShadowMargin * 2;

        // Place close and diagonally in front of the character so it feels natural without covering her face.
        // Flip to the opposite side if the front side would be clipped by the work area.
        double frontOffset = petW * 0.01;
        double rightSideX = petCenterX + frontOffset - ShadowMargin;
        double leftSideX = petCenterX - frontOffset - ovalW - ShadowMargin;

        bool placeOnRight = facingRight;
        if (placeOnRight && rightSideX + winW > waRight && leftSideX >= waLeft)
            placeOnRight = false;
        else if (!placeOnRight && leftSideX < waLeft && rightSideX + winW <= waRight)
            placeOnRight = true;

        bubblePath.Data = BuildNaturalBubbleGeometry(ovalW, ovalH, TailHeight);
        bubblePath.RenderTransform = placeOnRight
            ? Transform.Identity
            : new ScaleTransform(-1, 1, ovalW / 2, (ovalH + TailHeight) / 2);

        double desiredX = placeOnRight ? rightSideX : leftSideX;
        double tailTipY = petTop + petH * (headTopRatio + 0.25);
        double desiredY = tailTipY - (ovalH + TailHeight + ShadowMargin);

        Left = Math.Clamp(desiredX, waLeft, Math.Max(waLeft, waRight - winW));
        Top = Math.Clamp(desiredY, waTop, Math.Max(waTop, waBottom - winH));

        UpdateLayout();
        if (!IsVisible) Show();
        if (petHwnd != 0)
        {
            nint bubbleHwnd = new WindowInteropHelper(this).Handle;
            if (bubbleHwnd != 0)
                Pet.SetWindowPos(bubbleHwnd, petHwnd, 0, 0, 0, 0, 0x0013);
        }
    }

    static Geometry BuildNaturalBubbleGeometry(double w, double h, double tailH)
    {
        double cx = w / 2;
        double cy = h / 2;
        double rx = w / 2;
        double ry = h / 2;

        // Plump, organic super-ellipse control factors (fuller corners than a rigid mathematical ellipse)
        double hx = rx * 0.65;
        double hy = ry * 0.68;

        Point top = new(cx, 0);
        Point right = new(w, cy * 0.96);
        Point bottom = new(cx * 1.02, h);
        Point left = new(0, cy * 1.03);

        // Tail anchors along the lower-left curve and compact sweeping curved tip
        Point p1 = new(w * 0.15, h * 0.87);
        Point p2 = new(w * 0.27, h * 0.97);
        Point tip = new(w * 0.06, h + tailH);

        var geom = new StreamGeometry();
        using (var ctx = geom.Open())
        {
            ctx.BeginFigure(top, isFilled: true, isClosed: true);

            // Top -> Right
            ctx.BezierTo(
                new Point(cx + hx, 0),
                new Point(w, right.Y - hy),
                right,
                isStroked: true, isSmoothJoin: true);

            // Right -> Bottom
            ctx.BezierTo(
                new Point(w, right.Y + hy * 0.95),
                new Point(bottom.X + hx, h),
                bottom,
                isStroked: true, isSmoothJoin: true);

            // Bottom -> Tail inner anchor (p2)
            ctx.BezierTo(
                new Point(bottom.X - hx * 0.38, h),
                new Point(p2.X + rx * 0.10, h * 0.985),
                p2,
                isStroked: true, isSmoothJoin: true);

            // Sweeping curved tail: p2 -> tip (deep concave inner curve)
            ctx.BezierTo(
                new Point(p2.X - w * 0.04, h + tailH * 0.52),
                new Point(tip.X + w * 0.11, tip.Y - tailH * 0.08),
                tip,
                isStroked: true, isSmoothJoin: true);

            // Sweeping curved tail: tip -> p1 (graceful outer S-curve)
            ctx.BezierTo(
                new Point(tip.X + w * 0.07, tip.Y - tailH * 0.18),
                new Point(p1.X + w * 0.02, p1.Y + tailH * 0.55),
                p1,
                isStroked: true, isSmoothJoin: true);

            // Tail outer anchor (p1) -> Left
            ctx.BezierTo(
                new Point(p1.X - w * 0.08, p1.Y - h * 0.08),
                new Point(0, left.Y + hy * 0.45),
                left,
                isStroked: true, isSmoothJoin: true);

            // Left -> Top
            ctx.BezierTo(
                new Point(0, left.Y - hy),
                new Point(cx - hx, 0),
                top,
                isStroked: true, isSmoothJoin: true);
        }
        geom.Freeze();
        return geom;
    }
}
#endif
