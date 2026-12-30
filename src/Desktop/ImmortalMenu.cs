#if NET10_0_OR_GREATER
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using Forms = System.Windows.Forms;

namespace TienLinh;

internal sealed class ImmortalMenu : Window
{
    readonly StackPanel itemsPanel = new();
    readonly Forms.ContextMenuStrip source;
    ImmortalMenu? subMenu;
    readonly List<Action> releaseMenuRows = new();

    public ImmortalMenu(Forms.ContextMenuStrip source)
    {
        this.source = source;
        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.NoResize;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        ShowInTaskbar = false;
        Topmost = true;
        SizeToContent = SizeToContent.WidthAndHeight;

        var root = new Border
        {
            Background = ImmortalUi.CardBg,
            BorderBrush = ImmortalUi.GoldBrush,
            BorderThickness = new Thickness(1.3),
            CornerRadius = new CornerRadius(18),
            Margin = new Thickness(10),
            Padding = new Thickness(8, 8, 8, 10),
            MinWidth = 240,
            Effect = new DropShadowEffect { Color = Color.FromRgb(15, 10, 32), BlurRadius = 18, ShadowDepth = 4, Opacity = 0.6 }
        };

        var outer = new StackPanel();
        var head = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(8, 2, 8, 6) };
        var lotus = ImmortalUi.LotusGlyph(17);
        if (lotus is FrameworkElement fe) fe.Margin = new Thickness(0, 0, 7, 0);
        head.Children.Add(lotus);
        head.Children.Add(new TextBlock { Text = "Tiểu Thanh Y", Foreground = ImmortalUi.GoldText, FontSize = 13, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center });
        outer.Children.Add(head);
        outer.Children.Add(new Border { Height = 1, Margin = new Thickness(4, 0, 4, 6), Background = new SolidColorBrush(Color.FromArgb(90, 243, 215, 146)) });
        outer.Children.Add(new ScrollViewer { MaxHeight = Math.Max(320, SystemParameters.WorkArea.Height - 90), VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = itemsPanel });

        root.Child = outer;
        Content = root;
        Closed += (_, _) =>
        {
            foreach (var release in releaseMenuRows) release();
            releaseMenuRows.Clear();
        };
        Deactivated += (_, _) => Dispatcher.BeginInvoke(() =>
        {
            if (IsActive || subMenu?.IsActive == true) return;
            CloseSub();
            Hide();
        });
    }

    void CloseSub()
    {
        if (subMenu != null) { subMenu.Close(); subMenu = null; }
    }

    public void ShowAt(System.Drawing.Point screenPx, Action? beforeOpen = null)
    {
        beforeOpen?.Invoke();
        CloseSub();
        BuildItems(source.Items);
        UpdateLayout();

        var dpi = VisualTreeHelper.GetDpi(this);
        var work = Forms.Screen.FromPoint(screenPx).WorkingArea;
        double w = ActualWidth > 0 ? ActualWidth : 260;
        double h = ActualHeight > 0 ? ActualHeight : 420;
        double px = screenPx.X / dpi.DpiScaleX;
        double py = screenPx.Y / dpi.DpiScaleY;
        double maxX = work.Right / dpi.DpiScaleX - w;
        double maxY = work.Bottom / dpi.DpiScaleY - h;
        Left = Math.Clamp(px, work.Left / dpi.DpiScaleX, Math.Max(work.Left / dpi.DpiScaleX, maxX));
        Top = Math.Clamp(py, work.Top / dpi.DpiScaleY, Math.Max(work.Top / dpi.DpiScaleY, maxY));
        Show();
        Activate();
    }

    void BuildItems(Forms.ToolStripItemCollection collection)
    {
        itemsPanel.Children.Clear();
        foreach (Forms.ToolStripItem item in collection)
        {
            if (!item.Available) continue;
            if (item is Forms.ToolStripSeparator)
            {
                itemsPanel.Children.Add(new Border { Height = 1, Margin = new Thickness(8, 4, 8, 4), Background = new SolidColorBrush(Color.FromArgb(70, 243, 215, 146)) });
                continue;
            }
            if (item is not Forms.ToolStripMenuItem mi) continue;

            var row = new Border
            {
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(10, 6, 10, 6),
                Margin = new Thickness(0, 1, 0, 1),
                Background = Brushes.Transparent,
                Cursor = mi.Enabled ? Cursors.Hand : Cursors.Arrow
            };
            var dp = new DockPanel();
            var checkSlot = new TextBlock
            {
                Text = mi.Checked ? "✓" : "",
                Width = 18,
                Foreground = ImmortalUi.GoldBrush,
                FontWeight = FontWeights.Bold,
                FontSize = 12,
                VerticalAlignment = VerticalAlignment.Center
            };
            dp.Children.Add(checkSlot);

            if (mi.HasDropDownItems)
            {
                var arrow = new TextBlock { Text = "▸", Foreground = ImmortalUi.GoldBrush, FontSize = 12, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 0, 0, 0) };
                DockPanel.SetDock(arrow, Dock.Right);
                dp.Children.Add(arrow);
            }

            dp.Children.Add(new TextBlock
            {
                Text = mi.Text,
                Foreground = mi.Enabled ? Brushes.White : new SolidColorBrush(Color.FromArgb(120, 210, 200, 240)),
                FontSize = 12.5,
                VerticalAlignment = VerticalAlignment.Center
            });
            row.Child = dp;

            if (mi.Enabled)
            {
                row.MouseEnter += (_, _) =>
                {
                    row.Background = ImmortalUi.PillBg;
                    if (mi.HasDropDownItems) OpenSubMenu(mi, row);
                    else CloseSub();
                };
                row.MouseLeave += (_, _) => row.Background = Brushes.Transparent;
                row.MouseLeftButtonUp += (_, _) =>
                {
                    if (mi.HasDropDownItems) { OpenSubMenu(mi, row); return; }
                    CloseSub();
                    Hide();
                    mi.PerformClick();
                };
            }
            itemsPanel.Children.Add(row);
        }
    }

    void OpenSubMenu(Forms.ToolStripMenuItem parent, FrameworkElement anchor)
    {
        CloseSub();
        var subStrip = new Forms.ContextMenuStrip();
        var sub = new ImmortalMenu(subStrip)
        {
            Owner = this,
            ShowActivated = false
        };
        subMenu = sub;
        sub.BuildItemsFromDropDown(parent.DropDownItems, () => { sub.Close(); subMenu = null; Hide(); });
        sub.UpdateLayout();

        var dpi = VisualTreeHelper.GetDpi(this);
        var wa = SystemParameters.WorkArea;
        double sw = sub.ActualWidth > 0 ? sub.ActualWidth : 240;
        double sh = sub.ActualHeight > 0 ? sub.ActualHeight : 200;

        var rightPt = anchor.PointToScreen(new Point(anchor.ActualWidth + 6, -6));
        double leftDip = rightPt.X / dpi.DpiScaleX;
        if (leftDip + sw > wa.Right)
        {
            var leftPt = anchor.PointToScreen(new Point(-6, -6));
            leftDip = leftPt.X / dpi.DpiScaleX - sw;
        }
        double topDip = Math.Clamp(rightPt.Y / dpi.DpiScaleY, wa.Top, Math.Max(wa.Top, wa.Bottom - sh));
        sub.Left = Math.Clamp(leftDip, wa.Left, Math.Max(wa.Left, wa.Right - sw));
        sub.Top = topDip;
        sub.Show();
    }

    void BuildItemsFromDropDown(Forms.ToolStripItemCollection collection, Action closeParent)
    {
        itemsPanel.Children.Clear();
        foreach (Forms.ToolStripItem item in collection)
        {
            if (item is Forms.ToolStripSeparator)
            {
                itemsPanel.Children.Add(new Border { Height = 1, Margin = new Thickness(8, 4, 8, 4), Background = new SolidColorBrush(Color.FromArgb(70, 243, 215, 146)) });
                continue;
            }
            if (item is not Forms.ToolStripMenuItem mi) continue;
            var row = new Border { CornerRadius = new CornerRadius(10), Padding = new Thickness(10, 6, 10, 6), Margin = new Thickness(0, 1, 0, 1), Background = Brushes.Transparent, Cursor = mi.Enabled ? Cursors.Hand : Cursors.Arrow };
            var dp = new DockPanel();
            dp.Children.Add(new TextBlock { Text = mi.Checked ? "✓" : "", Width = 18, Foreground = ImmortalUi.GoldBrush, FontWeight = FontWeights.Bold, FontSize = 12 });
            var label = new TextBlock { FontSize = 12.5 };
            dp.Children.Add(label);
            row.Child = dp;

            // Cooldowns and availability continue changing while the submenu is open.
            void Refresh(object? sender, EventArgs args)
            {
                label.Text = mi.Text;
                label.Foreground = mi.Enabled ? Brushes.White : new SolidColorBrush(Color.FromArgb(120, 210, 200, 240));
                row.Cursor = mi.Enabled ? Cursors.Hand : Cursors.Arrow;
                if (!mi.Enabled) row.Background = Brushes.Transparent;
            }
            Refresh(null, EventArgs.Empty);
            mi.TextChanged += Refresh;
            mi.EnabledChanged += Refresh;
            releaseMenuRows.Add(() =>
            {
                mi.TextChanged -= Refresh;
                mi.EnabledChanged -= Refresh;
            });
            row.MouseEnter += (_, _) => { if (mi.Enabled) row.Background = ImmortalUi.PillBg; };
            row.MouseLeave += (_, _) => row.Background = Brushes.Transparent;
            row.MouseLeftButtonUp += (_, _) =>
            {
                if (!mi.Enabled) return;
                closeParent();
                mi.PerformClick();
            };
            itemsPanel.Children.Add(row);
        }
    }
}
#endif
