#if NET10_0_OR_GREATER
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Effects;

namespace TienLinh;

internal sealed class SpeechBubble : Window
{
    readonly TextBlock label = new()
    {
        FontSize = 13,
        FontWeight = FontWeights.Medium,
        Foreground = new SolidColorBrush(Color.FromRgb(58, 40, 92)),
        TextWrapping = TextWrapping.Wrap,
        MaxWidth = 220,
        TextAlignment = TextAlignment.Center
    };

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

        var row = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        row.Children.Add(label);
        var closeBtn = new Button
        {
            Content = "✕",
            FontSize = 10.5,
            Foreground = new SolidColorBrush(Color.FromRgb(120, 96, 160)),
            Background = Brushes.Transparent,
            BorderThickness = new Thickness(0),
            Margin = new Thickness(8, 0, 0, 0),
            Padding = new Thickness(2, 0, 2, 0),
            Cursor = System.Windows.Input.Cursors.Hand,
            ToolTip = "Tắt thoại"
        };
        closeBtn.Click += (_, _) => Hide();
        row.Children.Add(closeBtn);

        var border = new Border
        {
            Background = new SolidColorBrush(Color.FromArgb(245, 253, 247, 255)),
            BorderBrush = new SolidColorBrush(Color.FromRgb(230, 198, 124)),
            BorderThickness = new Thickness(1.5),
            CornerRadius = new CornerRadius(16),
            Padding = new Thickness(12, 7, 10, 7),
            Margin = new Thickness(8),
            Child = row,
            Effect = new DropShadowEffect { Color = Color.FromRgb(42, 31, 77), BlurRadius = 10, ShadowDepth = 2, Opacity = 0.25 }
        };
        Content = border;
    }

    public void ShowMessage(string text, double petCenterX, double petTopY, Rect workArea, bool topmost)
    {
        label.Text = text;
        Topmost = topmost;
        UpdateLayout();
        double w = ActualWidth > 0 ? ActualWidth : 180;
        double h = ActualHeight > 0 ? ActualHeight : 44;
        var dpi = VisualTreeHelper.GetDpi(this);
        double dipX = petCenterX / dpi.DpiScaleX - w / 2;
        double dipY = petTopY / dpi.DpiScaleY - h + 12;
        double minX = workArea.Left / dpi.DpiScaleX;
        double maxX = workArea.Right / dpi.DpiScaleX - w;
        double minY = workArea.Top / dpi.DpiScaleY;
        Left = Math.Clamp(dipX, minX, Math.Max(minX, maxX));
        Top = Math.Max(minY, dipY);
        if (!IsVisible) Show();
    }
}
#endif
