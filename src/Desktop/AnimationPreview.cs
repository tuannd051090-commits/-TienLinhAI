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
    readonly ComboBox spellBox=new(){ItemsSource=Enum.GetValues<SpellId>().Select(s=>ActionRegistry.Find(s.ToString())!.DisplayName).Prepend("Hoạt ảnh thường").ToArray(),SelectedIndex=0,Width=156};
    readonly ComboBox speed=new(){ItemsSource=new[]{.25,.5,1,1.5,2},SelectedIndex=2,Width=62};
    readonly CheckBox left=new(){Content="Nhìn trái",VerticalAlignment=VerticalAlignment.Center};
    readonly ComboBox outfit=new(){Width=108,SelectedIndex=0};
    readonly ComboBox sword=new(){Width=124,SelectedIndex=0};
    readonly Border stage=new(){Background=Brushes.MidnightBlue,CornerRadius=new CornerRadius(10)};
    sealed class Plane(DrawingGroup drawing):FrameworkElement{
        protected override void OnRender(DrawingContext dc)=>dc.DrawDrawing(drawing);
    }
    readonly VfxEngine fx=new();
    readonly SpellEngine spellFx=new();
    readonly VfxOptions options=new(){Quality="high"};
    readonly Slider size=new(){Minimum=80,Maximum=340,Value=155,Width=102};
    readonly CheckBox effects=new(){Content="VFX",IsChecked=true};
    double time,previous;
    bool playing=true;
    public AnimationPreview(){
        Title="Tiểu Thanh Y • Xem trước hoạt ảnh";Width=680;SizeToContent=SizeToContent.Height;
        MinWidth=460;
        ImmortalUi.CreateCard(this,"Xem trước hoạt ảnh",out var cardBody,"Tiểu Thanh Y",panelKey:"preview");
        var body=new DockPanel{Height=Math.Min(650,SystemParameters.WorkArea.Height-140)};
        cardBody.Children.Add(body);
        void Top(UIElement e){DockPanel.SetDock(e,Dock.Top);body.Children.Add(e);}
        status.Foreground=ImmortalUi.MutedText;
        counter.Foreground=ImmortalUi.GoldText;
        Top(new TextBlock{Text=Assets.Shared.Root,Foreground=ImmortalUi.MutedText,FontSize=11.5,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,0,0,4)});
        Top(status);
        var row=new WrapPanel();
        Top(row);
        void Add(FrameworkElement e){e.Margin=new Thickness(0,4,8,4);row.Children.Add(e);}
        Button ButtonFor(string label){var b=ImmortalUi.PillButton(label,false,(_, _)=>{},12);b.MinHeight=30;b.Padding=new Thickness(10,4,10,4);Add(b);return b;}
        Add(action);Add(spellBox);Add(left);
        Add(new TextBlock{Text="Tốc độ ×",Foreground=ImmortalUi.MutedText,VerticalAlignment=VerticalAlignment.Center});Add(speed);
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
        ButtonFor("Tải lại").Click+=async (_,_)=>await Task.WhenAll(Assets.Shared.Reload(),VfxPack.Reload(),SpellPack.Reload());
        Add(effects);Add(new TextBlock{Text="Cỡ",Foreground=ImmortalUi.MutedText,VerticalAlignment=VerticalAlignment.Center});Add(size);
        effects.Click+=(_,_)=>{options.Enabled=effects.IsChecked==true;fx.Clear();spellFx.Clear();Render();};
        size.ValueChanged+=(_,_)=>{fx.Clear();spellFx.Clear();Render();};
        Top(counter);
        stage.ClipToBounds=true;
        stage.Child=new Grid{Children={new Plane(fx.Back),new Plane(spellFx.Back),actor,new Plane(fx.Front),new Plane(spellFx.Front)}};
        Loaded+=async (_,_)=>{
            if(VfxPack.Shared==null)await VfxPack.Reload();
            if(SpellPack.Shared==null)await SpellPack.Reload();
            Reset();
        };
        stage.SizeChanged+=(_,_)=>{fx.Clear();spellFx.Clear();Render();};body.Children.Add(stage);
        action.SelectionChanged+=(_,_)=>{spellBox.SelectedIndex=0;Reset();};
        spellBox.SelectionChanged+=(_,_)=>Reset();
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
        fx.Clear();spellFx.Clear();actor.Restart();time=0;previous=watch.Elapsed.TotalSeconds;
        Render();
    }
    SpellId? SelectedSpell=>spellBox.SelectedIndex>0?(SpellId)(spellBox.SelectedIndex-1):null;
    static int SpellKeyframe(SpellId id,double elapsedMs,int durationMs)=>
        SpellKeyframeTiming.ResolveKeyframe(id.ToString(),elapsedMs,durationMs);
    void Render(){
        var now=watch.Elapsed.TotalSeconds;
        if(playing)time+=(now-previous)*(double)speed.SelectedItem;
        previous=now;
        int d=left.IsChecked==true?-1:1;
        double h=size.Value;
        if(SelectedSpell is SpellId spId&&SpellPack.Shared is SpellPack sp&&sp.Spells.TryGetValue(spId.ToString(),out var def)){
            fx.Clear();
            bool fire=spId==SpellId.LiuHuo;
            if(stage.ActualHeight>0&&stage.ActualWidth>0)
                h=Math.Min(h,fire?Math.Min(stage.ActualWidth/7.1,stage.ActualHeight/3.65):
                    Math.Min(stage.ActualHeight,stage.ActualWidth)/(spId==SpellId.FaXiang?4.4:3.8));
            double shiftX=fire?-d*h:0;
            double shiftY=fire?h*.88:spId==SpellId.FaXiang?h*.65:0;
            actor.Height=h;actor.Width=h*720/840;
            actor.RenderTransform=new TranslateTransform(shiftX,shiftY);
            double elapsedMs=(time*1000)%def.DurationMs;
            if(spId==SpellId.FaXiang){
                actor.SetPinnedFrame(null);
                actor.SetSpellPose(sp.PoseImages[def.Pose]);
                actor.DrawLive(Pose.Meditation,time,left.IsChecked==true,false);
            }else{
                actor.SetSpellPose(null);
                var animPose=spId==SpellId.WanJian?Pose.SummonSword:Pose.CastHandSeal;
                actor.SetPinnedFrame(SpellKeyframe(spId,elapsedMs,def.DurationMs));
                actor.DrawLive(animPose,time,left.IsChecked==true,false);
            }
            var spellFoot=new Point(stage.ActualWidth/2+shiftX,stage.ActualHeight/2+shiftY+h*(736d/840-.5));
            spellFx.Render(sp,spId,elapsedMs,spellFoot,h,d,1,false,effects.IsChecked!=true);
            clock.Interval=TimeSpan.FromMilliseconds(Math.Clamp(16/(double)speed.SelectedItem,4,500));
            counter.Text=$"{def.Name}   •   {(int)elapsedMs}/{def.DurationMs} ms   •   {def.RequiredRealmSuggested}";
            return;
        }
        actor.SetSpellPose(null);
        actor.SetPinnedFrame(null);
        spellFx.Clear();
        var pose=(Pose)action.SelectedItem;
        var wait=actor.DrawLive(pose,time,left.IsChecked==true,false);
        if(pose is Pose.Magic or Pose.Breakthrough or Pose.CastHandSeal or Pose.SummonSword&&stage.ActualHeight>0)
            h=Math.Min(h,Math.Min(stage.ActualHeight,stage.ActualWidth)/3.35);
        actor.Height=h;actor.Width=h*720/840;
        double dx=0,dy2=0;
        if(pose is Pose.Fly or Pose.Run or Pose.RunBell){
            double phase=time%4/4;
            if(phase<.01)fx.Clear();
            if(pose==Pose.Fly)phase=Route.Flight(phase);
            dx=d*(phase-.5)*Math.Max(0,stage.ActualWidth-h);
            dy2=pose==Pose.Fly?Math.Sin(phase*2*Math.PI)*h*.25:0;
        }
        actor.RenderTransform=new TranslateTransform(dx,dy2);
        var foot=new Point(stage.ActualWidth/2+dx,stage.ActualHeight/2+dy2+h*(736d/840-.5));
        wait=Math.Min(wait,fx.Update(VfxPack.Shared,pose,time*1000,new(foot,h,d),options,.8));
        if(pose is Pose.Fly or Pose.Run or Pose.RunBell)wait=Math.Min(wait,25);
        clock.Interval=TimeSpan.FromMilliseconds(Math.Clamp(wait/(double)speed.SelectedItem,4,500));
        var pack=Assets.Shared.Pack;
        var clip=pack?.Resolve(pose,outfit.SelectedIndex,sword.SelectedIndex);
        counter.Text=clip==null?"Đồ họa tích hợp":$"{pack!.KeyOf(clip)}   •   Khung {actor.FrameIndex+1}/{clip.Frames.Length}   •   {clip.Fps} fps   •   {(clip.Loop?"Lặp":"Một lần")}";
    }
}
#endif
