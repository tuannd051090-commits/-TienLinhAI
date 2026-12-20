#if NET10_0_OR_GREATER
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using System.Diagnostics;
namespace TienLinh;

public sealed partial class AnimationPreview:Window
{
    readonly CharacterRenderer actor=new();
    readonly DispatcherTimer clock=new(){Interval=TimeSpan.FromMilliseconds(16)};
    readonly Stopwatch watch=Stopwatch.StartNew();
    readonly TextBlock status=new(){TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,8,0,8)};
    readonly TextBlock counter=new(){Margin=new Thickness(0,6,0,6)};
    readonly ComboBox action=new(){ItemsSource=Enum.GetValues<Pose>(),SelectedIndex=0,Width=128};
    readonly ComboBox speed=new(){ItemsSource=new[]{.25,.5,1,1.5,2},SelectedIndex=2,Width=62};
    readonly CheckBox left=new(){Content="Nhìn trái",VerticalAlignment=VerticalAlignment.Center};
    readonly ComboBox outfit=new(){Width=108,SelectedIndex=0};
    readonly ComboBox sword=new(){Width=124,SelectedIndex=0};
    readonly Border stage=new(){Background=Brushes.MidnightBlue,CornerRadius=new CornerRadius(10)};
    double time,previous;
    bool playing=true;
    public AnimationPreview(){
        Title="Tiểu Thanh Y • Xem trước hoạt ảnh";Width=655;Height=Math.Min(790,SystemParameters.WorkArea.Height-25);
        MinWidth=460;MinHeight=460;Background=Brushes.GhostWhite;
        var body=new DockPanel{Margin=new Thickness(18)};
        Content=body;
        void Top(UIElement e){DockPanel.SetDock(e,Dock.Top);body.Children.Add(e);}
        Top(new TextBlock{Text="Xem trước hoạt ảnh",FontSize=22,Foreground=Brushes.Indigo,FontWeight=FontWeights.SemiBold});
        Top(new TextBox{Text=Assets.Shared.Root,IsReadOnly=true,BorderThickness=new Thickness(0),Background=Brushes.Transparent,TextWrapping=TextWrapping.Wrap});
        Top(status);
        var row=new WrapPanel();
        Top(row);
        void Add(FrameworkElement e){e.Margin=new Thickness(0,4,8,4);row.Children.Add(e);}
        Button ButtonFor(string label){var b=new Button{Content=label,Padding=new Thickness(9,4,9,4)};Add(b);return b;}
        Add(action);Add(left);
        Add(new TextBlock{Text="Tốc độ ×",VerticalAlignment=VerticalAlignment.Center});Add(speed);
        var play=ButtonFor("Tạm dừng");
        play.Click+=(_,_)=>{playing=!playing;play.Content=playing?"Tạm dừng":"Phát";
            previous=watch.Elapsed.TotalSeconds;
            if(playing){Render();clock.Start();}else clock.Stop();};
        ButtonFor("Từ đầu").Click+=(_,_)=>Reset();
        row=new WrapPanel();Top(row);
        outfit.ItemsSource=actor.Design.costumes;sword.ItemsSource=actor.Design.artifacts;
        outfit.SelectedIndex=sword.SelectedIndex=0;
        Add(outfit);Add(sword);
        ButtonFor("Đổi nền").Click+=(_,_)=>stage.Background=stage.Background==Brushes.MidnightBlue?Brushes.White:Brushes.MidnightBlue;
        ButtonFor("Tải lại").Click+=async (_,_)=>await Assets.Shared.Reload();
        Top(counter);
        stage.Child=actor;body.Children.Add(stage);
        action.SelectionChanged+=(_,_)=>Reset();
        outfit.SelectionChanged+=(_,_)=>Reset();
        sword.SelectionChanged+=(_,_)=>Reset();
        left.Click+=(_,_)=>Render();
        speed.SelectionChanged+=(_,_)=>Render();
        Assets.Shared.Changed+=Reset;
        Closed+=(_,_)=>{clock.Stop();Assets.Shared.Changed-=Reset;};
        Reset();clock.Tick+=(_,_)=>Render();clock.Start();
    }
    void Reset(){
        status.Text=Assets.Shared.Status;
        actor.Equip(outfit.SelectedIndex,sword.SelectedIndex);
        actor.Restart();time=0;previous=watch.Elapsed.TotalSeconds;
        Render();
    }
    void Render(){
        var now=watch.Elapsed.TotalSeconds;
        if(playing)time+=(now-previous)*(double)speed.SelectedItem;
        previous=now;
        var pose=(Pose)action.SelectedItem;
        var wait=actor.DrawLive(pose,time,left.IsChecked==true,false);
        clock.Interval=TimeSpan.FromMilliseconds(Math.Clamp(wait/(double)speed.SelectedItem,4,500));
        var pack=Assets.Shared.Pack;
        var clip=pack?.Resolve(pose,outfit.SelectedIndex,sword.SelectedIndex);
        counter.Text=clip==null?"Đồ họa tích hợp":$"{pack!.KeyOf(clip)}   •   Khung {actor.FrameIndex+1}/{clip.Frames.Length}   •   {clip.Fps} fps   •   {(clip.Loop?"Lặp":"Một lần")}";
    }
}
#endif
