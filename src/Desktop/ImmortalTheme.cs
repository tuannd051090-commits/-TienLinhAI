#if NET10_0_OR_GREATER
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Shapes;

namespace TienLinh;

internal static class ImmortalUi
{
    public static bool UseOpaqueFallback { get; set; }

    public static readonly Brush GoldBrush = Frozen(Color.FromRgb(249, 219, 152));
    public static readonly Brush GoldText = Frozen(Color.FromRgb(255, 241, 193));
    public static readonly Brush TextPrimary = Frozen(Color.FromRgb(255, 249, 241));
    public static readonly Brush MutedText = Frozen(Color.FromRgb(229, 216, 241));
    public static readonly Brush DisabledText = Frozen(Color.FromRgb(182, 166, 197));
    public static readonly Brush CardBgGlass = FrozenGradient(Color.FromArgb(206, 56, 43, 84), Color.FromArgb(220, 74, 57, 104));
    public static readonly Brush CardBgOpaque = Frozen(Color.FromRgb(64, 53, 87));
    public static Brush CardBg => IsOpaque ? CardBgOpaque : CardBgGlass;
    public static readonly Brush PillBg = FrozenGradient(Color.FromRgb(154, 99, 220), Color.FromRgb(107, 63, 176));
    public static readonly Brush ItemBg = Frozen(Color.FromArgb(145, 92, 75, 126));
    public static readonly Brush OutlineBg = Frozen(Color.FromArgb(95, 81, 67, 104));
    public static readonly Brush ItemBorder = Frozen(Color.FromArgb(165, 249, 219, 152));
    public static readonly Brush SubtleBorder = Frozen(Color.FromArgb(145, 172, 150, 206));
    public static readonly Brush FocusRingBrush = Frozen(Color.FromRgb(255, 226, 166));
    public static readonly Brush ChartBarBrush = FrozenGradient(Color.FromRgb(196, 154, 241), Color.FromRgb(133, 81, 189));

    static readonly Dictionary<string, Point> SavedPositions = [];

    static SolidColorBrush Frozen(Color c) { var b = new SolidColorBrush(c); b.Freeze(); return b; }
    static LinearGradientBrush FrozenGradient(Color a, Color b)
    {
        var g = new LinearGradientBrush(a, b, 35);
        g.Freeze();
        return g;
    }

    static bool IsOpaque => UseOpaqueFallback || SystemParameters.HighContrast;

    public static UIElement LotusGlyph(double size = 24, bool goldTint = false)
    {
        double w = Math.Round(size * 1.32, 1);
        var g = new Grid { Width = w, Height = size };

        var outerBrush = goldTint
            ? FrozenGradient(Color.FromArgb(195, 255, 232, 180), Color.FromArgb(205, 235, 185, 115))
            : FrozenGradient(Color.FromArgb(195, 212, 98, 206), Color.FromArgb(230, 255, 184, 146));
        var innerBrush = goldTint
            ? FrozenGradient(Color.FromArgb(220, 255, 248, 225), Color.FromArgb(225, 245, 210, 145))
            : FrozenGradient(Color.FromArgb(205, 204, 96, 210), Color.FromArgb(238, 255, 206, 152));
        var gemBrush = FrozenGradient(Color.FromRgb(255, 236, 178), Color.FromRgb(255, 198, 150));
        var stroke = Frozen(Color.FromArgb(250, 255, 236, 248));

        System.Windows.Shapes.Path Petal(string d, Brush fill, double strokeW = 1.0) => new()
        {
            Data = Geometry.Parse(d),
            Fill = fill,
            Stroke = stroke,
            StrokeThickness = strokeW,
            StrokeLineJoin = PenLineJoin.Miter,
            Stretch = Stretch.None
        };

        // All 5 slender pointed petals converge at (15.0, 15.5)
        UIElement BuildLotus() => new Viewbox
        {
            Width = w,
            Height = size,
            Child = new Grid
            {
                Width = 30,
                Height = 22,
                Children =
                {
                    Petal("M15.0,13.6 L17.0,16.1 L15.0,18.6 L13.0,16.1 Z", gemBrush, 0.95),
                    Petal("M15.0,12.6 C11.4,15.8 5.2,15.6 1.4,10.6 C6.2,9.8 11.0,10.6 15.0,12.6 Z", outerBrush),
                    Petal("M15.0,12.6 C18.6,15.8 24.8,15.6 28.6,10.6 C23.8,9.8 19.0,10.6 15.0,12.6 Z", outerBrush),
                    Petal("M15.0,12.6 C8.8,12.4 5.6,8.4 5.6,3.8 C9.8,5.6 12.6,9.2 15.0,12.6 Z", innerBrush),
                    Petal("M15.0,12.6 C21.2,12.4 24.4,8.4 24.4,3.8 C20.2,5.6 17.4,9.2 15.0,12.6 Z", innerBrush),
                    Petal("M15.0,12.6 C10.8,9.6 11.2,4.6 15.0,0.6 C18.8,4.6 19.2,9.6 15.0,12.6 Z", innerBrush, 1.1)
                }
            }
        };

        if (!IsOpaque)
        {
            // Soft outer aura behind crisp foreground paths so outlines stay razor-sharp
            var aura = BuildLotus();
            aura.Opacity = 0.7;
            aura.Effect = new DropShadowEffect
            {
                Color = goldTint ? Color.FromRgb(255, 224, 150) : Color.FromRgb(255, 162, 228),
                BlurRadius = 9,
                ShadowDepth = 0,
                Opacity = 0.9
            };
            g.Children.Add(aura);
        }
        g.Children.Add(BuildLotus());
        return g;
    }

    static UIElement CornerCloud(bool flip, bool topRight = false)
    {
        var g = new Grid
        {
            Width = topRight ? 74 : 104,
            Height = topRight ? 22 : 32,
            IsHitTestVisible = false,
            HorizontalAlignment = (flip || topRight) ? HorizontalAlignment.Right : HorizontalAlignment.Left,
            VerticalAlignment = topRight ? VerticalAlignment.Top : VerticalAlignment.Bottom,
            Margin = topRight ? new Thickness(0, 46, 4, 0) : new Thickness(4, 0, 4, 3),
            Opacity = topRight ? 0.55 : 0.82
        };
        var fillSoft = Frozen(Color.FromArgb(42, 198, 182, 255));
        var goldLine = Frozen(Color.FromArgb(105, 249, 219, 152));
        g.Children.Add(new System.Windows.Shapes.Path
        {
            Data = Geometry.Parse("M2,32 Q12,14 28,20 Q38,8 56,17 Q72,12 84,23 Q95,20 104,32 Z"),
            Fill = fillSoft,
            Stroke = goldLine,
            StrokeThickness = 0.8,
            Stretch = Stretch.Fill
        });
        g.Children.Add(new System.Windows.Shapes.Path
        {
            Data = Geometry.Parse("M18,26 C18,21 25,20 26,24 C27,27 23,28 22,25 M48,22 C49,17 56,17 57,21"),
            Stroke = goldLine,
            StrokeThickness = 0.75,
            StrokeStartLineCap = PenLineCap.Round,
            StrokeEndLineCap = PenLineCap.Round,
            Stretch = Stretch.Fill
        });
        if (flip || topRight)
        {
            g.RenderTransformOrigin = new Point(0.5, 0.5);
            g.RenderTransform = new ScaleTransform(-1, topRight ? -1 : 1);
        }
        return g;
    }

    static UIElement CornerBlossom()
    {
        var canvas = new Canvas
        {
            Width = 54,
            Height = 42,
            IsHitTestVisible = false,
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Bottom,
            Margin = new Thickness(0, 0, 4, 2),
            Opacity = 0.85
        };
        var pink = FrozenGradient(Color.FromRgb(255, 224, 242), Color.FromRgb(236, 174, 213));
        var center = Frozen(Color.FromRgb(255, 238, 178));

        void AddFlower(double cx, double cy, double r)
        {
            for (int i = 0; i < 5; i++)
            {
                double a = i * 72 * Math.PI / 180;
                var petal = new Ellipse { Width = r, Height = r * 1.25, Fill = pink };
                petal.RenderTransformOrigin = new Point(0.5, 0.9);
                petal.RenderTransform = new RotateTransform(i * 72);
                Canvas.SetLeft(petal, cx - r / 2 + Math.Sin(a) * r * 0.35);
                Canvas.SetTop(petal, cy - r * 0.9 - Math.Cos(a) * r * 0.35);
                canvas.Children.Add(petal);
            }
            var dot = new Ellipse { Width = r * 0.45, Height = r * 0.45, Fill = center };
            Canvas.SetLeft(dot, cx - r * 0.22);
            Canvas.SetTop(dot, cy - r * 0.22);
            canvas.Children.Add(dot);
        }

        AddFlower(36, 26, 7.5);
        AddFlower(22, 32, 5.5);
        return canvas;
    }

    public static UIElement LotusDivider()
    {
        var g = new Grid { Margin = new Thickness(0, 8, 0, 8) };
        var line = new Grid { VerticalAlignment = VerticalAlignment.Center };
        line.ColumnDefinitions.Add(new ColumnDefinition());
        line.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(28) });
        line.ColumnDefinitions.Add(new ColumnDefinition());
        Border FadeLine(bool left) => new()
        {
            Height = 1,
            VerticalAlignment = VerticalAlignment.Center,
            Background = new LinearGradientBrush
            {
                StartPoint = new Point(0, 0.5),
                EndPoint = new Point(1, 0.5),
                GradientStops = left
                    ? [new(Colors.Transparent, 0), new(Color.FromArgb(185, 249, 219, 152), 1)]
                    : [new(Color.FromArgb(185, 249, 219, 152), 0), new(Colors.Transparent, 1)]
            }
        };
        var l = FadeLine(true);
        var r = FadeLine(false);
        Grid.SetColumn(r, 2);
        line.Children.Add(l);
        line.Children.Add(r);
        g.Children.Add(line);
        var badge = LotusGlyph(16, goldTint: true);
        if (badge is FrameworkElement bfe) bfe.HorizontalAlignment = HorizontalAlignment.Center;
        g.Children.Add(badge);
        return g;
    }

    public static void ApplyControlStyles(Window host)
    {
        var focusVisual = (Style)XamlReader.Parse("""
            <Style xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation">
                <Setter Property="Control.Template">
                    <Setter.Value>
                        <ControlTemplate>
                            <Rectangle Stroke="#FFE2A6" StrokeThickness="1.6" StrokeDashArray="3 2" RadiusX="8" RadiusY="8" Margin="-2"/>
                        </ControlTemplate>
                    </Setter.Value>
                </Setter>
            </Style>
            """);

        var chkStyle = new Style(typeof(CheckBox));
        chkStyle.Setters.Add(new Setter(Control.ForegroundProperty, TextPrimary));
        chkStyle.Setters.Add(new Setter(Control.FontSizeProperty, 13.5));
        chkStyle.Setters.Add(new Setter(FrameworkElement.CursorProperty, Cursors.Hand));
        chkStyle.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, focusVisual));
        var tpl = new ControlTemplate(typeof(CheckBox));
        var sp = new FrameworkElementFactory(typeof(StackPanel));
        sp.SetValue(StackPanel.OrientationProperty, Orientation.Horizontal);
        var box = new FrameworkElementFactory(typeof(Border));
        box.Name = "Box";
        box.SetValue(FrameworkElement.WidthProperty, 18.0);
        box.SetValue(FrameworkElement.HeightProperty, 18.0);
        box.SetValue(Border.CornerRadiusProperty, new CornerRadius(5));
        box.SetValue(Border.BorderThicknessProperty, new Thickness(1.3));
        box.SetValue(Border.BorderBrushProperty, GoldBrush);
        box.SetValue(Border.BackgroundProperty, Frozen(Color.FromArgb(40, 255, 255, 255)));
        box.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        box.SetValue(FrameworkElement.MarginProperty, new Thickness(0, 0, 9, 0));
        var mark = new FrameworkElementFactory(typeof(System.Windows.Shapes.Path));
        mark.Name = "CheckMark";
        mark.SetValue(System.Windows.Shapes.Path.DataProperty, Geometry.Parse("M3.5,9 L7,12.5 L14,5"));
        mark.SetValue(Shape.StrokeProperty, Brushes.White);
        mark.SetValue(Shape.StrokeThicknessProperty, 2.0);
        mark.SetValue(Shape.StrokeStartLineCapProperty, PenLineCap.Round);
        mark.SetValue(Shape.StrokeEndLineCapProperty, PenLineCap.Round);
        mark.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
        box.AppendChild(mark);
        sp.AppendChild(box);
        var cp = new FrameworkElementFactory(typeof(ContentPresenter));
        cp.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        sp.AppendChild(cp);
        tpl.VisualTree = sp;
        var checkedTrig = new Trigger { Property = ToggleButton.IsCheckedProperty, Value = true };
        checkedTrig.Setters.Add(new Setter(Border.BackgroundProperty, PillBg, "Box"));
        checkedTrig.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, "CheckMark"));
        tpl.Triggers.Add(checkedTrig);
        chkStyle.Setters.Add(new Setter(Control.TemplateProperty, tpl));
        host.Resources[typeof(CheckBox)] = chkStyle;

        var tbStyle = (Style)XamlReader.Parse("""
            <Style xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                   xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                   TargetType="TextBox">
                <Setter Property="Foreground" Value="#FFF9F1"/>
                <Setter Property="CaretBrush" Value="#FFF9DB98"/>
                <Setter Property="Background" Value="#AA514368"/>
                <Setter Property="BorderBrush" Value="#96F9DB98"/>
                <Setter Property="BorderThickness" Value="1"/>
                <Setter Property="Padding" Value="10,7"/>
                <Setter Property="FontSize" Value="13.5"/>
                <Setter Property="Template">
                    <Setter.Value>
                        <ControlTemplate TargetType="TextBox">
                            <Border x:Name="Bd" Background="{TemplateBinding Background}" BorderBrush="{TemplateBinding BorderBrush}"
                                    BorderThickness="{TemplateBinding BorderThickness}" CornerRadius="10">
                                <ScrollViewer x:Name="PART_ContentHost" Margin="0"/>
                            </Border>
                            <ControlTemplate.Triggers>
                                <Trigger Property="IsKeyboardFocused" Value="True">
                                    <Setter TargetName="Bd" Property="BorderBrush" Value="#FFFFE2A6"/>
                                    <Setter TargetName="Bd" Property="BorderThickness" Value="1.4"/>
                                </Trigger>
                                <Trigger Property="IsEnabled" Value="False">
                                    <Setter TargetName="Bd" Property="Opacity" Value="0.55"/>
                                </Trigger>
                            </ControlTemplate.Triggers>
                        </ControlTemplate>
                    </Setter.Value>
                </Setter>
            </Style>
            """);
        host.Resources[typeof(TextBox)] = tbStyle;

        var cbStyle = (Style)XamlReader.Parse("""
            <Style xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                   xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                   TargetType="ComboBox">
                <Setter Property="Foreground" Value="#FFF9F1"/>
                <Setter Property="FontSize" Value="13"/>
                <Setter Property="Cursor" Value="Hand"/>
                <Setter Property="Template">
                    <Setter.Value>
                        <ControlTemplate TargetType="ComboBox">
                            <Grid>
                                <ToggleButton Name="ToggleButton" Focusable="False" ClickMode="Press"
                                              IsChecked="{Binding IsDropDownOpen, Mode=TwoWay, RelativeSource={RelativeSource TemplatedParent}}">
                                    <ToggleButton.Template>
                                        <ControlTemplate TargetType="ToggleButton">
                                            <Border x:Name="Bd" Background="#AA514368" BorderBrush="#96F9DB98" BorderThickness="1.1" CornerRadius="10" Padding="10,6,28,6"/>
                                            <ControlTemplate.Triggers>
                                                <Trigger Property="IsMouseOver" Value="True">
                                                    <Setter TargetName="Bd" Property="Background" Value="#CC61517D"/>
                                                    <Setter TargetName="Bd" Property="BorderBrush" Value="#FFF9DB98"/>
                                                </Trigger>
                                            </ControlTemplate.Triggers>
                                        </ControlTemplate>
                                    </ToggleButton.Template>
                                </ToggleButton>
                                <ContentPresenter IsHitTestVisible="False"
                                                  Content="{TemplateBinding SelectionBoxItem}"
                                                  ContentTemplate="{TemplateBinding SelectionBoxItemTemplate}"
                                                  Margin="11,6,28,6" VerticalAlignment="Center" HorizontalAlignment="Left"/>
                                <Path IsHitTestVisible="False" Data="M0,0 L4.5,4.5 L9,0" Stroke="#FFF9DB98" StrokeThickness="1.6"
                                      StrokeStartLineCap="Round" StrokeEndLineCap="Round"
                                      VerticalAlignment="Center" HorizontalAlignment="Right" Margin="0,1,11,0"/>
                                <Popup Name="PART_Popup" Placement="Bottom" IsOpen="{TemplateBinding IsDropDownOpen}"
                                       AllowsTransparency="True" Focusable="False" PopupAnimation="Fade">
                                    <Border Margin="0,4,0,0" MinWidth="{TemplateBinding ActualWidth}" MaxHeight="220"
                                            Background="#F5403557" BorderBrush="#FFF9DB98" BorderThickness="1.1" CornerRadius="10" Padding="3">
                                        <ScrollViewer SnapsToDevicePixels="True" VerticalScrollBarVisibility="Auto">
                                            <StackPanel IsItemsHost="True" KeyboardNavigation.DirectionalNavigation="Contained"/>
                                        </ScrollViewer>
                                    </Border>
                                </Popup>
                            </Grid>
                        </ControlTemplate>
                    </Setter.Value>
                </Setter>
            </Style>
            """);
        host.Resources[typeof(ComboBox)] = cbStyle;

        var cbiStyle = (Style)XamlReader.Parse("""
            <Style xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                   xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                   TargetType="ComboBoxItem">
                <Setter Property="Foreground" Value="#FFF9F1"/>
                <Setter Property="FontSize" Value="13"/>
                <Setter Property="Cursor" Value="Hand"/>
                <Setter Property="Template">
                    <Setter.Value>
                        <ControlTemplate TargetType="ComboBoxItem">
                            <Border x:Name="Bd" Background="Transparent" CornerRadius="7" Padding="9,6" Margin="1">
                                <ContentPresenter/>
                            </Border>
                            <ControlTemplate.Triggers>
                                <Trigger Property="IsSelected" Value="True">
                                    <Setter TargetName="Bd" Property="Background" Value="#668551BD"/>
                                </Trigger>
                                <Trigger Property="IsHighlighted" Value="True">
                                    <Setter TargetName="Bd" Property="Background" Value="#AA8551BD"/>
                                </Trigger>
                            </ControlTemplate.Triggers>
                        </ControlTemplate>
                    </Setter.Value>
                </Setter>
            </Style>
            """);
        host.Resources[typeof(ComboBoxItem)] = cbiStyle;

        var sliderStyle = (Style)XamlReader.Parse("""
            <Style xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                   xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                   TargetType="Slider">
                <Setter Property="Cursor" Value="Hand"/>
                <Setter Property="Template">
                    <Setter.Value>
                        <ControlTemplate TargetType="Slider">
                            <Grid Height="22" VerticalAlignment="Center">
                                <Border Height="5" CornerRadius="2.5" Background="#30FFFFFF" VerticalAlignment="Center"/>
                                <Track Name="PART_Track">
                                    <Track.DecreaseRepeatButton>
                                        <RepeatButton Command="Slider.DecreaseLarge">
                                            <RepeatButton.Template>
                                                <ControlTemplate TargetType="RepeatButton">
                                                    <Border Height="5" CornerRadius="2.5" VerticalAlignment="Center">
                                                        <Border.Background>
                                                            <LinearGradientBrush StartPoint="0,0.5" EndPoint="1,0.5">
                                                                <GradientStop Color="#FF8551BD" Offset="0"/>
                                                                <GradientStop Color="#FFF9DB98" Offset="1"/>
                                                            </LinearGradientBrush>
                                                        </Border.Background>
                                                    </Border>
                                                </ControlTemplate>
                                            </RepeatButton.Template>
                                        </RepeatButton>
                                    </Track.DecreaseRepeatButton>
                                    <Track.IncreaseRepeatButton>
                                        <RepeatButton Command="Slider.IncreaseLarge">
                                            <RepeatButton.Template>
                                                <ControlTemplate TargetType="RepeatButton">
                                                    <Border Height="5" Background="Transparent"/>
                                                </ControlTemplate>
                                            </RepeatButton.Template>
                                        </RepeatButton>
                                    </Track.IncreaseRepeatButton>
                                    <Track.Thumb>
                                        <Thumb>
                                            <Thumb.Template>
                                                <ControlTemplate TargetType="Thumb">
                                                    <Border Width="14" Height="14" CornerRadius="7" BorderBrush="#FFF9DB98" BorderThickness="1.4" Background="#FF8551BD"/>
                                                </ControlTemplate>
                                            </Thumb.Template>
                                        </Thumb>
                                    </Track.Thumb>
                                </Track>
                            </Grid>
                        </ControlTemplate>
                    </Setter.Value>
                </Setter>
            </Style>
            """);
        host.Resources[typeof(Slider)] = sliderStyle;

        var scrollStyle = (Style)XamlReader.Parse("""
            <Style xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                   xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                   TargetType="ScrollBar">
                <Setter Property="Width" Value="5"/>
                <Setter Property="MinWidth" Value="5"/>
                <Setter Property="Background" Value="Transparent"/>
                <Setter Property="Template">
                    <Setter.Value>
                        <ControlTemplate TargetType="ScrollBar">
                            <Grid Background="Transparent">
                                <Track Name="PART_Track" IsDirectionReversed="True">
                                    <Track.Thumb>
                                        <Thumb>
                                            <Thumb.Template>
                                                <ControlTemplate TargetType="Thumb">
                                                    <Border Background="#66C49AF1" CornerRadius="2.5" Margin="0,2"/>
                                                </ControlTemplate>
                                            </Thumb.Template>
                                        </Thumb>
                                    </Track.Thumb>
                                </Track>
                            </Grid>
                        </ControlTemplate>
                    </Setter.Value>
                </Setter>
            </Style>
            """);
        host.Resources[typeof(ScrollBar)] = scrollStyle;

        var tipStyle = (Style)XamlReader.Parse("""
            <Style xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                   TargetType="ToolTip">
                <Setter Property="Background" Value="#F5403557"/>
                <Setter Property="Foreground" Value="#FFF9F1"/>
                <Setter Property="BorderBrush" Value="#FFF9DB98"/>
                <Setter Property="BorderThickness" Value="1"/>
                <Setter Property="Padding" Value="8,5"/>
                <Setter Property="FontSize" Value="12"/>
            </Style>
            """);
        host.Resources[typeof(ToolTip)] = tipStyle;
    }

    public static ToggleButton ToggleSwitch(bool isChecked, string accessibleName, Action<bool> onChanged)
    {
        var tb = new ToggleButton
        {
            IsChecked = isChecked,
            Cursor = Cursors.Hand,
            Width = 44,
            Height = 24,
            Template = (ControlTemplate)XamlReader.Parse("""
                <ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                                 xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                                 TargetType="ToggleButton">
                    <Border x:Name="Track" Width="44" Height="24" CornerRadius="12" Background="#66514368" BorderBrush="#88749F" BorderThickness="1">
                        <Ellipse x:Name="Knob" Width="18" Height="18" Fill="#FFF9F1" HorizontalAlignment="Left" Margin="2,0,2,0"/>
                    </Border>
                    <ControlTemplate.Triggers>
                        <Trigger Property="IsChecked" Value="True">
                            <Setter TargetName="Track" Property="Background" Value="#FF8551BD"/>
                            <Setter TargetName="Track" Property="BorderBrush" Value="#FFF9DB98"/>
                            <Setter TargetName="Knob" Property="HorizontalAlignment" Value="Right"/>
                        </Trigger>
                        <Trigger Property="IsKeyboardFocused" Value="True">
                            <Setter TargetName="Track" Property="BorderBrush" Value="#FFFFE2A6"/>
                        </Trigger>
                    </ControlTemplate.Triggers>
                </ControlTemplate>
                """)
        };
        AutomationProperties.SetName(tb, accessibleName);
        tb.Checked += (_, _) => onChanged(true);
        tb.Unchecked += (_, _) => onChanged(false);
        return tb;
    }

    public static Border CreateCard(Window host, string title, out StackPanel body, string? subtitle = null, string? panelKey = null)
    {
        host.WindowStyle = WindowStyle.None;
        host.ResizeMode = ResizeMode.NoResize;
        host.AllowsTransparency = true;
        host.Background = Brushes.Transparent;
        host.ShowInTaskbar = false;
        host.FontFamily = new FontFamily("Segoe UI");
        ApplyControlStyles(host);

        var layer = new Grid { Margin = new Thickness(12) };
        var root = new Border
        {
            Background = IsOpaque ? CardBgOpaque : CardBgGlass,
            BorderBrush = GoldBrush,
            BorderThickness = new Thickness(1.25),
            CornerRadius = new CornerRadius(22),
            Effect = IsOpaque ? null : new DropShadowEffect { Color = Color.FromRgb(12, 6, 26), BlurRadius = 18, ShadowDepth = 4, Opacity = 0.5 }
        };

        var rootContent = new Grid();
        var outer = new DockPanel();
        var header = new Border
        {
            Height = 60,
            Padding = new Thickness(18, 10, 14, 10),
            BorderBrush = new LinearGradientBrush
            {
                StartPoint = new Point(0, 0.5),
                EndPoint = new Point(1, 0.5),
                GradientStops = [new(Colors.Transparent, 0), new(Color.FromArgb(145, 249, 219, 152), 0.5), new(Colors.Transparent, 1)]
            },
            BorderThickness = new Thickness(0, 0, 0, 1),
            Background = Brushes.Transparent
        };
        header.MouseLeftButtonDown += (_, e) =>
        {
            if (e.ButtonState == MouseButtonState.Pressed)
            {
                host.DragMove();
                ClampToWorkArea(host);
                if (panelKey != null) SavedPositions[panelKey] = new Point(host.Left, host.Top);
            }
        };

        var headPanel = new DockPanel();
        Button WinBtn(string glyph, string tip, RoutedEventHandler onClick)
        {
            var b = new Button
            {
                Content = glyph,
                Width = 30,
                Height = 30,
                Foreground = MutedText,
                Background = Brushes.Transparent,
                BorderThickness = new Thickness(0),
                Cursor = Cursors.Hand,
                FontSize = 13,
                ToolTip = tip
            };
            AutomationProperties.SetName(b, tip);
            b.Click += onClick;
            return b;
        }
        var closeBtn = WinBtn("✕", "Đóng", (_, _) => { AudioManager.Shared.PlayClick(); host.Hide(); });
        var minBtn = WinBtn("—", "Thu gọn", (_, _) => { AudioManager.Shared.PlayClick(); host.Hide(); });
        bool wasShown = false;
        host.IsVisibleChanged += (_, _) =>
        {
            if (host.IsVisible)
            {
                wasShown = true;
                AudioManager.Shared.PlayOpenPanel();
            }
            else if (wasShown)
            {
                AudioManager.Shared.PlayClosePanel();
            }
        };
        host.StateChanged += (_, _) =>
        {
            if (host.WindowState == WindowState.Minimized && !host.ShowInTaskbar)
            {
                host.WindowState = WindowState.Normal;
                host.Hide();
            }
        };
        DockPanel.SetDock(closeBtn, Dock.Right);
        DockPanel.SetDock(minBtn, Dock.Right);
        headPanel.Children.Add(closeBtn);
        headPanel.Children.Add(minBtn);

        var titleRow = new DockPanel { VerticalAlignment = VerticalAlignment.Center };
        var lotus = LotusGlyph(29);
        if (lotus is FrameworkElement fe) fe.Margin = new Thickness(0, 0, 10, 0);
        titleRow.Children.Add(lotus);
        titleRow.Children.Add(new TextBlock
        {
            Text = title,
            Foreground = TextPrimary,
            FontSize = 21,
            FontWeight = FontWeights.SemiBold,
            VerticalAlignment = VerticalAlignment.Center,
            TextTrimming = TextTrimming.CharacterEllipsis
        });
        if (!string.IsNullOrEmpty(subtitle))
        {
            var subTb = new TextBlock
            {
                Text = subtitle,
                Foreground = GoldText,
                FontSize = 12.5,
                Margin = new Thickness(10, 2, 6, 0),
                VerticalAlignment = VerticalAlignment.Center,
                TextTrimming = TextTrimming.CharacterEllipsis,
                ToolTip = subtitle
            };
            DockPanel.SetDock(subTb, Dock.Right);
            titleRow.Children.Add(subTb);
        }
        headPanel.Children.Add(titleRow);
        header.Child = headPanel;
        DockPanel.SetDock(header, Dock.Top);
        outer.Children.Add(header);

        body = new StackPanel { Margin = new Thickness(18, 12, 18, 18) };
        outer.Children.Add(body);
        rootContent.Children.Add(CornerCloud(false));
        rootContent.Children.Add(CornerCloud(true));
        rootContent.Children.Add(CornerCloud(true, topRight: true));
        rootContent.Children.Add(CornerBlossom());
        rootContent.Children.Add(outer);
        root.Child = rootContent;
        layer.Children.Add(root);

        if (!IsOpaque)
        {
            layer.Children.Add(new Border
            {
                BorderBrush = GoldBrush,
                BorderThickness = new Thickness(1.3),
                CornerRadius = new CornerRadius(22),
                IsHitTestVisible = false,
                Effect = new DropShadowEffect { Color = Color.FromRgb(255, 224, 140), BlurRadius = 12, ShadowDepth = 0, Opacity = 0.65 }
            });
        }
        layer.Children.Add(new Border
        {
            Margin = new Thickness(3.5),
            BorderBrush = Frozen(Color.FromArgb(65, 249, 219, 152)),
            BorderThickness = new Thickness(0.75),
            CornerRadius = new CornerRadius(18.5),
            IsHitTestVisible = false
        });
        host.Content = layer;

        host.KeyDown += (_, e) => { if (e.Key == Key.Escape) host.Hide(); };
        host.Loaded += (_, _) =>
        {
            if (panelKey != null && SavedPositions.TryGetValue(panelKey, out var pt))
            {
                host.Left = pt.X;
                host.Top = pt.Y;
            }
            ClampToWorkArea(host);
        };
        return root;
    }

    public static void PositionNearMascot(Window w, double petLeftPx, double petRightPx, double petTopPx, double petBottomPx, Rect workAreaPx, string? panelKey = null)
    {
        if (panelKey != null && SavedPositions.ContainsKey(panelKey)) return;
        var dpi = VisualTreeHelper.GetDpi(w);
        double waLeft = workAreaPx.Left / dpi.DpiScaleX;
        double waTop = workAreaPx.Top / dpi.DpiScaleY;
        double waRight = workAreaPx.Right / dpi.DpiScaleX;
        double waBottom = workAreaPx.Bottom / dpi.DpiScaleY;

        double petLeft = petLeftPx / dpi.DpiScaleX;
        double petRight = petRightPx / dpi.DpiScaleX;
        double petBottom = petBottomPx / dpi.DpiScaleY;
        double petMidX = (petLeft + petRight) / 2;

        double pw = w.Width > 0 ? w.Width : 400;
        double ph = w.Height > 0 ? w.Height : 545;

        bool petOnRight = petMidX > (waLeft + waRight) / 2;
        double targetLeft = petOnRight ? petLeft - pw - 12 : petRight + 12;
        double targetTop = petBottom - ph + 10;

        w.WindowStartupLocation = WindowStartupLocation.Manual;
        w.Left = Math.Clamp(targetLeft, waLeft, Math.Max(waLeft, waRight - pw));
        w.Top = Math.Clamp(targetTop, waTop, Math.Max(waTop, waBottom - ph));
    }

    public static void PlayOpenEffect(Window w)
    {
        if (IsOpaque || w.Content is not FrameworkElement fe) return;
        var scale = new ScaleTransform(0.95, 0.95);
        fe.RenderTransformOrigin = new Point(0.5, 0.5);
        fe.RenderTransform = scale;
        fe.Opacity = 0;

        var dur = TimeSpan.FromMilliseconds(200);
        var ease = new System.Windows.Media.Animation.CubicEase { EasingMode = System.Windows.Media.Animation.EasingMode.EaseOut };
        fe.BeginAnimation(UIElement.OpacityProperty, new System.Windows.Media.Animation.DoubleAnimation(0, 1, dur) { EasingFunction = ease });
        scale.BeginAnimation(ScaleTransform.ScaleXProperty, new System.Windows.Media.Animation.DoubleAnimation(0.95, 1, dur) { EasingFunction = ease });
        scale.BeginAnimation(ScaleTransform.ScaleYProperty, new System.Windows.Media.Animation.DoubleAnimation(0.95, 1, dur) { EasingFunction = ease });
    }

    public static void ClampToWorkArea(Window w)
    {
        var wa = SystemParameters.WorkArea;
        double width = w.ActualWidth > 0 ? w.ActualWidth : w.Width;
        double height = w.ActualHeight > 0 ? w.ActualHeight : w.Height;
        if (double.IsNaN(width) || width <= 0) width = 400;
        if (double.IsNaN(height) || height <= 0) height = 420;
        if (double.IsNaN(w.Left) || double.IsNaN(w.Top))
        {
            w.Left = wa.Left + Math.Max(0, (wa.Width - width) / 2);
            w.Top = wa.Top + Math.Max(0, (wa.Height - height) / 2);
        }
        w.Left = Math.Clamp(w.Left, wa.Left, Math.Max(wa.Left, wa.Right - width));
        w.Top = Math.Clamp(w.Top, wa.Top, Math.Max(wa.Top, wa.Bottom - height));
    }

    public static Button PillButton(string text, bool primary, RoutedEventHandler onClick, double radius = 20)
    {
        var btn = new Button
        {
            Content = text,
            Foreground = TextPrimary,
            Background = primary ? PillBg : OutlineBg,
            BorderBrush = primary ? GoldBrush : SubtleBorder,
            BorderThickness = new Thickness(1.15),
            MinHeight = 38,
            Padding = new Thickness(14, 7, 14, 7),
            FontSize = 13,
            FontWeight = FontWeights.SemiBold,
            Cursor = Cursors.Hand
        };
        AutomationProperties.SetName(btn, text);
        string rStr = radius.ToString(System.Globalization.CultureInfo.InvariantCulture);
        btn.Template = (ControlTemplate)XamlReader.Parse($$"""
            <ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                             TargetType="Button">
                <Border x:Name="Bd" Background="{TemplateBinding Background}" BorderBrush="{TemplateBinding BorderBrush}"
                        BorderThickness="{TemplateBinding BorderThickness}" CornerRadius="{{rStr}}" Padding="{TemplateBinding Padding}">
                    <ContentPresenter HorizontalAlignment="Center" VerticalAlignment="Center"/>
                </Border>
                <ControlTemplate.Triggers>
                    <Trigger Property="IsMouseOver" Value="True">
                        <Setter TargetName="Bd" Property="Opacity" Value="0.92"/>
                        <Setter TargetName="Bd" Property="BorderBrush" Value="#FFFFF1C1"/>
                    </Trigger>
                    <Trigger Property="IsPressed" Value="True">
                        <Setter TargetName="Bd" Property="RenderTransform">
                            <Setter.Value><ScaleTransform ScaleX="0.98" ScaleY="0.98"/></Setter.Value>
                        </Setter>
                    </Trigger>
                    <Trigger Property="IsEnabled" Value="False">
                        <Setter TargetName="Bd" Property="Opacity" Value="0.45"/>
                    </Trigger>
                </ControlTemplate.Triggers>
            </ControlTemplate>
            """);
        btn.MouseEnter += (_, _) => AudioManager.Shared.PlayHover();
        btn.Click += (_, _) => AudioManager.Shared.PlayClick();
        btn.Click += onClick;
        return btn;
    }

    public static bool Confirm(Window owner, string title, string message)
    {
        bool ok = false;
        var dlg = new Window
        {
            Owner = owner,
            Width = 320,
            SizeToContent = SizeToContent.Height,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Topmost = owner.Topmost
        };
        CreateCard(dlg, title, out var body);
        body.Children.Add(new TextBlock
        {
            Text = message,
            Foreground = TextPrimary,
            FontSize = 13.5,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 2, 0, 14)
        });
        var row = new Grid();
        row.ColumnDefinitions.Add(new ColumnDefinition());
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
        row.ColumnDefinitions.Add(new ColumnDefinition());
        var cancel = PillButton("Hủy", false, (_, _) => dlg.Close());
        var yes = PillButton("Xác nhận", true, (_, _) => { ok = true; dlg.Close(); });
        Grid.SetColumn(yes, 2);
        row.Children.Add(cancel);
        row.Children.Add(yes);
        body.Children.Add(row);
        dlg.ShowDialog();
        return ok;
    }

    public static StackPanel TimePickerRow(int initialHour, int initialMinute, out Func<TimeSpan> getTime)
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 4, 0, 10) };
        var hours = Enumerable.Range(0, 24).Select(h => $"{h:D2}").ToArray();
        var mins = Enumerable.Range(0, 60).Select(m => $"{m:D2}").ToArray();
        var hBox = new ComboBox { ItemsSource = hours, SelectedIndex = Math.Clamp(initialHour, 0, 23), Width = 68 };
        var mBox = new ComboBox { ItemsSource = mins, SelectedIndex = Math.Clamp(initialMinute, 0, 59), Width = 68 };
        row.Children.Add(hBox);
        row.Children.Add(new TextBlock { Text = ":", Foreground = GoldText, FontSize = 15, FontWeight = FontWeights.Bold, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(6, 0, 6, 0) });
        row.Children.Add(mBox);
        getTime = () => new TimeSpan(Math.Max(0, hBox.SelectedIndex), Math.Max(0, mBox.SelectedIndex), 0);
        return row;
    }

    public static StackPanel DatePickerRow(DateTime initialDate, out Func<DateTime> getDate)
    {
        var root = new StackPanel { Margin = new Thickness(0, 4, 0, 10) };
        var row = new StackPanel { Orientation = Orientation.Horizontal };
        int startYear = Math.Min(DateTime.Today.Year - 1, initialDate.Year);
        int endYear = Math.Max(DateTime.Today.Year + 5, initialDate.Year + 1);
        var years = Enumerable.Range(startYear, endYear - startYear + 1).ToArray();
        var months = Enumerable.Range(1, 12).Select(m => $"Tháng {m:D2}").ToArray();

        var dBox = new ComboBox { Width = 68 };
        var mBox = new ComboBox { ItemsSource = months, Width = 104, Margin = new Thickness(6, 0, 6, 0) };
        var yBox = new ComboBox { ItemsSource = years, Width = 80 };

        void SyncDays(int preferredDay)
        {
            int yr = yBox.SelectedItem is int y ? y : initialDate.Year;
            int mo = mBox.SelectedIndex >= 0 ? mBox.SelectedIndex + 1 : initialDate.Month;
            int maxDay = DateTime.DaysInMonth(yr, mo);
            var days = Enumerable.Range(1, maxDay).Select(d => $"{d:D2}").ToArray();
            dBox.ItemsSource = days;
            dBox.SelectedIndex = Math.Clamp(preferredDay - 1, 0, maxDay - 1);
        }

        void SetDate(DateTime dt)
        {
            yBox.SelectedItem = dt.Year;
            mBox.SelectedIndex = dt.Month - 1;
            SyncDays(dt.Day);
        }

        mBox.SelectionChanged += (_, _) => SyncDays((dBox.SelectedIndex >= 0 ? dBox.SelectedIndex + 1 : initialDate.Day));
        yBox.SelectionChanged += (_, _) => SyncDays((dBox.SelectedIndex >= 0 ? dBox.SelectedIndex + 1 : initialDate.Day));
        SetDate(initialDate);

        row.Children.Add(dBox);
        row.Children.Add(mBox);
        row.Children.Add(yBox);
        root.Children.Add(row);

        var quick = new WrapPanel { Margin = new Thickness(0, 6, 0, 0) };
        var todayBtn = PillButton("Hôm nay", false, (_, _) => SetDate(DateTime.Today), 11);
        todayBtn.MinHeight = 26;
        todayBtn.Padding = new Thickness(10, 2, 10, 2);
        todayBtn.Margin = new Thickness(0, 0, 6, 0);
        var tomorrowBtn = PillButton("Ngày mai", false, (_, _) => SetDate(DateTime.Today.AddDays(1)), 11);
        tomorrowBtn.MinHeight = 26;
        tomorrowBtn.Padding = new Thickness(10, 2, 10, 2);
        quick.Children.Add(todayBtn);
        quick.Children.Add(tomorrowBtn);
        root.Children.Add(quick);

        getDate = () =>
        {
            int yr = yBox.SelectedItem is int y ? y : initialDate.Year;
            int mo = mBox.SelectedIndex >= 0 ? mBox.SelectedIndex + 1 : initialDate.Month;
            int maxDay = DateTime.DaysInMonth(yr, mo);
            int dy = Math.Clamp((dBox.SelectedIndex >= 0 ? dBox.SelectedIndex + 1 : initialDate.Day), 1, maxDay);
            return new DateTime(yr, mo, dy);
        };
        return root;
    }
}
#endif
