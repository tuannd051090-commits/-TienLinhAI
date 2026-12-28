using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.ComponentModel;
using Forms=System.Windows.Forms;
namespace TienLinh;
public sealed class ProfileModel:INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;
    public string Summary{get;private set;}="";
    public double Percent{get;private set;}
    static string Time(long ms){
        var t=TimeSpan.FromMilliseconds(ms);
        return $"{(long)t.TotalHours:00}:{t.Minutes:00}:{t.Seconds:00}";
    }
    public void Update(Progress p,string reason,Design design){
        var s=Stage.At(p.Total);
        long start=Stage.All[s.Index].Hours*3600000L;
        Percent=s.Goal==0?100:100d*(p.Total-start)/(s.Goal-start);
        var next=s.Goal==0?"Đã đạt đỉnh phong":$"Tầng kế   {Time(s.Next-p.Total)}    •    {Stage.All[s.Index+1].Name}   {Time(s.Goal-p.Total)}";
        Summary=$"{s}    ·    {p.Total/1000:N0} tu vi\n\nTổng   {Time(p.Total)}     Hôm nay   {Time(p.Days.GetValueOrDefault(DateTime.Today.ToString("yyyy-MM-dd")))}\nPhiên này   {Time(p.Session)}     •    {reason}\n\n{next}\n"+
            (s.Index+1<Wardrobe.RealmItems?$"Sắp mở   {design.costumes[s.Index+1]} và {design.artifacts[s.Index+1]}":"Đã mở toàn bộ bộ sưu tập");
        PropertyChanged?.Invoke(this,new PropertyChangedEventArgs(null));
    }
}
public partial class Pet
{
    Window? panel;
    readonly ProfileModel model=new();
    Action? reloadRewards;
    int shownRealm=-1;
    void RefreshProfile(){if(panel==null)return;
        model.Update(p,reason,fairy.Design);
        if(shownRealm!=Stage.At(p.Total).Index)reloadRewards?.Invoke();}
    void Profile(){
        if(panel!=null){panel.Activate();return;}
        panel=new Window{Title="Tiên Linh  •  Hồ sơ",Width=456,SizeToContent=SizeToContent.Height,WindowStartupLocation=WindowStartupLocation.CenterScreen,DataContext=model};
#if NET10_0_OR_GREATER
        ImmortalUi.CreateCard(panel,"Tiên Linh",out var cardBody,"Hồ sơ & Cài đặt");
        var titleColor=ImmortalUi.GoldText;
        var textColor=Brushes.White;
        var mutedColor=ImmortalUi.MutedText;
        Border SectionCard(UIElement child,Thickness? margin=null)=>new(){
            Background=ImmortalUi.ItemBg,BorderBrush=ImmortalUi.ItemBorder,BorderThickness=new Thickness(1),
            CornerRadius=new CornerRadius(12),Padding=new Thickness(12,10,12,10),
            Margin=margin??new Thickness(0,0,0,10),Child=child
        };
#else
        var stack=new StackPanel{Margin=new Thickness(10,6,14,10)};
        var scroller=new ScrollViewer{Content=stack,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,MaxHeight=Math.Min(640,SystemParameters.WorkArea.Height-110)};
        panel.Background=new SolidColorBrush(Color.FromRgb(249,246,255));
        panel.Content=scroller;
        var titleColor=Brushes.Indigo;
        var textColor=Brushes.Black;
        var mutedColor=Brushes.DimGray;
#endif
        panel.Closed+=(_,_)=>{panel=null;reloadRewards=null;shownRealm=-1;};
        var preview=new CharacterRenderer{Height=104,Width=90};
        preview.Equip(p.Dress,p.Sword);preview.Draw(Pose.Fly,1.15,false,false);
        var status=new TextBlock{FontSize=13,LineHeight=20,TextWrapping=TextWrapping.Wrap,Foreground=textColor};
        status.SetBinding(TextBlock.TextProperty,"Summary");
        var bar=new ProgressBar{Height=7,Margin=new Thickness(0,10,0,2),Foreground=new SolidColorBrush(Color.FromRgb(186,148,255)),Background=new SolidColorBrush(Color.FromArgb(40,255,255,255)),BorderThickness=new Thickness(0)};
        bar.SetBinding(ProgressBar.ValueProperty,new System.Windows.Data.Binding("Percent"){Mode=System.Windows.Data.BindingMode.OneWay});
        var choices=new StackPanel();
        void Choice(string label,string[] items,int selected,Action<int> set){
            var row=new Grid{Margin=new Thickness(0,0,0,6)};
            row.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(86)});
            row.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(1,GridUnitType.Star)});
            var lbl=new TextBlock{Text=label,Foreground=mutedColor,FontSize=12.5,VerticalAlignment=VerticalAlignment.Center};
            var ids=Enumerable.Range(0,items.Length).Where(i=>Wardrobe.Available(i,shownRealm)).ToArray();
            var box=new ComboBox{ItemsSource=ids.Select(i=>items[i]).ToArray(),SelectedIndex=Array.IndexOf(ids,selected)};
            box.SelectionChanged+=(_,_)=>{if(box.SelectedIndex<0)return;set(ids[box.SelectedIndex]);fairy.Equip(p.Dress,p.Sword);preview.Equip(p.Dress,p.Sword);Save();};
            Grid.SetColumn(box,1);
            row.Children.Add(lbl);row.Children.Add(box);
            choices.Children.Add(row);
        }
        var history=new TextBlock{Foreground=mutedColor,TextWrapping=TextWrapping.Wrap,LineHeight=20,FontSize=12.5};
        reloadRewards=()=>{
        shownRealm=Stage.At(p.Total).Index;
        choices.Children.Clear();
        history.Text=p.History.Count==0?"Đang tích lũy cho lần đột phá đầu tiên":string.Join("\n",p.History.AsEnumerable().Reverse());
        Choice("Tiên y",fairy.Design.costumes,p.Dress,i=>p.Dress=i);
        Choice("Pháp bảo",fairy.Design.artifacts,p.Sword,i=>p.Sword=i);
        };
        void SliderRow(Panel target,string label,double min,double max,double current,Action<double> apply){
            var row=new Grid{Margin=new Thickness(0,4,0,4)};
            row.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(136)});
            row.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(1,GridUnitType.Star)});
            var lbl=new TextBlock{Text=label,Foreground=mutedColor,FontSize=12.5,VerticalAlignment=VerticalAlignment.Center};
            var control=new Slider{Minimum=min,Maximum=max,Value=current,VerticalAlignment=VerticalAlignment.Center};
            control.ValueChanged+=(_,_)=>apply(control.Value);
            Grid.SetColumn(control,1);
            row.Children.Add(lbl);row.Children.Add(control);
            target.Children.Add(row);
        }
#if NET10_0_OR_GREATER
        // Top hero card: character + realm summary + progress bar
        var heroGrid=new Grid();
        heroGrid.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Auto});
        heroGrid.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(1,GridUnitType.Star)});
        preview.Margin=new Thickness(0,0,10,0);
        heroGrid.Children.Add(preview);
        var heroInfo=new StackPanel{VerticalAlignment=VerticalAlignment.Center};
        heroInfo.Children.Add(new TextBlock{Text="Tiểu Thanh Y  ✧  Nhật ký tu luyện",FontSize=14,FontWeight=FontWeights.SemiBold,Foreground=titleColor,Margin=new Thickness(0,0,0,5)});
        heroInfo.Children.Add(status);
        Grid.SetColumn(heroInfo,1);
        heroGrid.Children.Add(heroInfo);
        var heroStack=new StackPanel();
        heroStack.Children.Add(heroGrid);
        heroStack.Children.Add(bar);
        cardBody.Children.Add(SectionCard(heroStack));

        // Clean 3-tab switcher to prevent vertical clutter
        var tabProfile=new StackPanel();
        var tabEffects=new StackPanel{Visibility=Visibility.Collapsed};
        var tabAudio=new StackPanel{Visibility=Visibility.Collapsed};
        var tabBar=new UniformGrid{Columns=3,Margin=new Thickness(0,0,0,10)};
        Button? b1=null,b2=null,b3=null;
        void SelectTab(int idx){
            tabProfile.Visibility=idx==0?Visibility.Visible:Visibility.Collapsed;
            tabEffects.Visibility=idx==1?Visibility.Visible:Visibility.Collapsed;
            tabAudio.Visibility=idx==2?Visibility.Visible:Visibility.Collapsed;
            if(b1!=null){b1.Background=idx==0?ImmortalUi.PillBg:ImmortalUi.OutlineBg;b1.BorderBrush=idx==0?ImmortalUi.GoldBrush:ImmortalUi.ItemBorder;}
            if(b2!=null){b2.Background=idx==1?ImmortalUi.PillBg:ImmortalUi.OutlineBg;b2.BorderBrush=idx==1?ImmortalUi.GoldBrush:ImmortalUi.ItemBorder;}
            if(b3!=null){b3.Background=idx==2?ImmortalUi.PillBg:ImmortalUi.OutlineBg;b3.BorderBrush=idx==2?ImmortalUi.GoldBrush:ImmortalUi.ItemBorder;}
        }
        b1=ImmortalUi.PillButton("Tiên y & Hiển thị",true,(_, _)=>SelectTab(0),12);
        b2=ImmortalUi.PillButton("Hiệu ứng & Lịch sử",false,(_, _)=>SelectTab(1),12);
        b3=ImmortalUi.PillButton("Âm thanh",false,(_, _)=>SelectTab(2),12);
        b1.Margin=new Thickness(0,0,3,0);b2.Margin=new Thickness(3,0,3,0);b3.Margin=new Thickness(3,0,0,0);
        tabBar.Children.Add(b1);tabBar.Children.Add(b2);tabBar.Children.Add(b3);
        cardBody.Children.Add(tabBar);

        // Tab 1: Costume, Artifact, Size, Opacity
        var gearStack=new StackPanel();
        gearStack.Children.Add(new TextBlock{Text="Tiên y & Pháp bảo",FontSize=13.5,FontWeight=FontWeights.SemiBold,Foreground=titleColor,Margin=new Thickness(0,0,0,8)});
        gearStack.Children.Add(choices);
        tabProfile.Children.Add(SectionCard(gearStack));

        var displayStack=new StackPanel();
        displayStack.Children.Add(new TextBlock{Text="Hiển thị nhân vật",FontSize=13.5,FontWeight=FontWeights.SemiBold,Foreground=titleColor,Margin=new Thickness(0,0,0,6)});
        SliderRow(displayStack,"Chiều cao",120,340,Height,v=>{Height=p.Size=v;Width=v*180/210;Place();});
        SliderRow(displayStack,"Độ rõ",.25,1,Opacity,v=>Opacity=p.Alpha=v);
        tabProfile.Children.Add(SectionCard(displayStack));

        var updateStack=new StackPanel();
        var curVer=GitHubUpdateChecker.GetCurrentVersion().ToString(3);
        updateStack.Children.Add(new TextBlock{Text="Cập nhật từ GitHub",FontSize=13.5,FontWeight=FontWeights.SemiBold,Foreground=titleColor,Margin=new Thickness(0,0,0,6)});
        var updateRow=new Grid();
        updateRow.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(1,GridUnitType.Star)});
        updateRow.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Auto});
        var updateStatus=new TextBlock{Text=$"Phiên bản hiện tại: v{curVer}",Foreground=mutedColor,FontSize=12,TextWrapping=TextWrapping.Wrap,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(0,0,8,0)};
        Button? checkUpdateBtn=null;
        checkUpdateBtn=ImmortalUi.PillButton("Kiểm tra cập nhật",false,async (_,_)=>{
            if(checkUpdateBtn==null)return;
            checkUpdateBtn.IsEnabled=false;
            checkUpdateBtn.Content="Đang kiểm tra...";
            updateStatus.Text="Đang kết nối GitHub...";
            try{
                await RunUpdateCheckAsync(updateStatus);
            }finally{
                checkUpdateBtn.Content="Kiểm tra cập nhật";
                checkUpdateBtn.IsEnabled=true;
            }
        },12);
        Grid.SetColumn(checkUpdateBtn,1);
        updateRow.Children.Add(updateStatus);updateRow.Children.Add(checkUpdateBtn);
        updateStack.Children.Add(updateRow);
        tabProfile.Children.Add(SectionCard(updateStack,new Thickness(0)));

        // Tab 2: VFX & Breakthrough History
        var v=p.Effects;
        var vfxStack=new StackPanel();
        vfxStack.Children.Add(new TextBlock{Text="Hiệu ứng linh lực",FontSize=13.5,FontWeight=FontWeights.SemiBold,Foreground=titleColor,Margin=new Thickness(0,0,0,8)});
        void Switch(string label,bool value,Action<bool> apply){
            var item=new CheckBox{Content=label,IsChecked=value,Foreground=textColor,Margin=new Thickness(0,4,0,4)};
            item.Click+=(_,_)=>{apply(item.IsChecked==true);StopEffects();Save();};
            vfxStack.Children.Add(item);
        }
        Switch("Bật hiệu ứng",v.Enabled,b=>v.Enabled=b);
        string[] levels=["low","balanced","high"];
        var qRow=new Grid{Margin=new Thickness(0,4,0,6)};
        qRow.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(136)});
        qRow.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(1,GridUnitType.Star)});
        qRow.Children.Add(new TextBlock{Text="Chất lượng",Foreground=mutedColor,FontSize=12.5,VerticalAlignment=VerticalAlignment.Center});
        var quality=new ComboBox{ItemsSource=new[]{"Thấp","Trung bình","Cao"},SelectedIndex=Array.IndexOf(levels,v.Quality)};
        quality.SelectionChanged+=(_,_)=>{v.Quality=levels[quality.SelectedIndex];Save();};
        Grid.SetColumn(quality,1);qRow.Children.Add(quality);
        vfxStack.Children.Add(qRow);
        SliderRow(vfxStack,"Độ sáng hiệu ứng",0,1,v.Brightness,n=>v.Brightness=n);
        SliderRow(vfxStack,"Mật độ linh khí",0,1,v.Density,n=>v.Density=n);
        Switch("Vệt ngự kiếm",v.Trail,b=>v.Trail=b);
        Switch("Thiên lôi",v.Lightning,b=>v.Lightning=b);
        Switch("Giảm chuyển động",v.ReduceMotion,b=>v.ReduceMotion=b);
        Switch("Tự giảm khi toàn màn hình",v.AutoReduce,b=>v.AutoReduce=b);
        tabEffects.Children.Add(SectionCard(vfxStack));

        var histStack=new StackPanel();
        histStack.Children.Add(new TextBlock{Text="Lịch sử đột phá",FontSize=13.5,FontWeight=FontWeights.SemiBold,Foreground=titleColor,Margin=new Thickness(0,0,0,6)});
        histStack.Children.Add(new ScrollViewer{Content=history,MaxHeight=90,VerticalScrollBarVisibility=ScrollBarVisibility.Auto});
        tabEffects.Children.Add(SectionCard(histStack,new Thickness(0)));

        // Tab 3: Audio Settings
        var aud=p.Audio;
        var audioStack=new StackPanel();
        audioStack.Children.Add(new TextBlock{Text="Hệ thống âm thanh tiên hiệp",FontSize=13.5,FontWeight=FontWeights.SemiBold,Foreground=titleColor,Margin=new Thickness(0,0,0,8)});
        var masterCb=new CheckBox{Content="Bật toàn bộ âm thanh",IsChecked=aud.Enabled,Foreground=textColor,Margin=new Thickness(0,2,0,8)};
        masterCb.Click+=(_,_)=>{
            aud.Enabled=masterCb.IsChecked==true;
            AudioManager.Shared.RefreshVolumes();
            if(aud.Enabled)SyncAmbience(force:true);
            Save();
        };
        audioStack.Children.Add(masterCb);

        void AudioSliderRow(string label,double current,Action<double> apply){
            var row=new Grid{Margin=new Thickness(0,4,0,4)};
            row.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(136)});
            row.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(1,GridUnitType.Star)});
            row.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(40)});
            var lbl=new TextBlock{Text=label,Foreground=mutedColor,FontSize=12.5,VerticalAlignment=VerticalAlignment.Center};
            var pct=new TextBlock{Text=$"{Math.Round(current*100):0}%",Foreground=mutedColor,FontSize=12,HorizontalAlignment=HorizontalAlignment.Right,VerticalAlignment=VerticalAlignment.Center};
            var control=new Slider{Minimum=0,Maximum=1,Value=AudioOptions.Clamp01(current),VerticalAlignment=VerticalAlignment.Center};
            control.ValueChanged+=(_,_)=>{
                apply(control.Value);
                pct.Text=$"{Math.Round(control.Value*100):0}%";
                AudioManager.Shared.RefreshVolumes();
                if(aud.Enabled&&aud.AmbienceVolume>0.001&&AudioManager.Shared.CurrentAmbienceEvent==null)SyncAmbience(force:true);
                Save();
            };
            Grid.SetColumn(control,1);
            Grid.SetColumn(pct,2);
            row.Children.Add(lbl);row.Children.Add(control);row.Children.Add(pct);
            audioStack.Children.Add(row);
        }
        AudioSliderRow("Âm lượng tổng",aud.MasterVolume,v=>aud.MasterVolume=v);
        AudioSliderRow("Nhạc nền",aud.AmbienceVolume,v=>aud.AmbienceVolume=v);
        AudioSliderRow("Tương tác UI",aud.UiVolume,v=>aud.UiVolume=v);
        AudioSliderRow("Tu luyện",aud.CultivationVolume,v=>aud.CultivationVolume=v);
        AudioSliderRow("Chiêu thức",aud.SkillVolume,v=>aud.SkillVolume=v);
        tabAudio.Children.Add(SectionCard(audioStack));

        var previewAudioStack=new StackPanel();
        previewAudioStack.Children.Add(new TextBlock{Text="Nghe thử âm thanh",FontSize=13.5,FontWeight=FontWeights.SemiBold,Foreground=titleColor,Margin=new Thickness(0,0,0,8)});
        var previewSamples=new (string Label,string Event)[]{
            ("Tương tác • Thông báo","notification"),
            ("Tương tác • Thành công","success"),
            ("Tu luyện • Tụ khí","cultivation_start"),
            ("Tu luyện • Đột phá","breakthrough"),
            ("Chiêu thức • Vạn kiếm quy tông","ten_thousand_swords"),
            ("Chiêu thức • Thiên lôi","heavenly_thunder"),
            ("Chiêu thức • Liên hoa hộ thể","lotus_shield"),
            ("Nhạc nền • Liên Hoa Linh Trì","lotus_pond"),
            ("Nhạc nền • Tiên Sơn","mountain_sanctuary"),
            ("Nhạc nền • Thiên Cung","celestial_palace"),
            ("Nhạc nền • Đêm Tu Luyện","night_cultivation"),
            ("Nhạc nền • Động Phủ","immortal_cave")
        };
        var previewRow=new Grid();
        previewRow.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(1,GridUnitType.Star)});
        previewRow.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Auto});
        var sampleBox=new ComboBox{ItemsSource=previewSamples.Select(s=>s.Label).ToArray(),SelectedIndex=0,Margin=new Thickness(0,0,8,0),VerticalAlignment=VerticalAlignment.Center};
        var testBtn=ImmortalUi.PillButton("Nghe thử",true,(_, _)=>{
            int i=sampleBox.SelectedIndex;
            if(i>=0&&i<previewSamples.Length)
                AudioManager.Shared.Play(previewSamples[i].Event);
        },14);
        testBtn.MinHeight=32;
        testBtn.Padding=new Thickness(14,5,14,5);
        Grid.SetColumn(testBtn,1);
        previewRow.Children.Add(sampleBox);previewRow.Children.Add(testBtn);
        previewAudioStack.Children.Add(previewRow);
        tabAudio.Children.Add(SectionCard(previewAudioStack,new Thickness(0)));

        cardBody.Children.Add(tabProfile);
        cardBody.Children.Add(tabEffects);
        cardBody.Children.Add(tabAudio);
#else
        void Title(string text)=>stack.Children.Add(new TextBlock{Text=text,FontSize=15.5,FontWeight=FontWeights.SemiBold,Foreground=titleColor,Margin=new Thickness(0,4,0,8)});
        stack.Children.Add(preview);
        Title("Tiểu Thanh Y   ✧   Nhật ký tu luyện");
        stack.Children.Add(status);stack.Children.Add(bar);
        Title("Tiên y và pháp bảo");stack.Children.Add(choices);
        SliderRow(stack,"Chiều cao",120,340,Height,v=>{Height=p.Size=v;Width=v*180/210;Place();});
        SliderRow(stack,"Độ rõ",.25,1,Opacity,v=>Opacity=p.Alpha=v);
        Title("Lịch sử đột phá");stack.Children.Add(history);
#endif
        panel.Closing+=(_,_)=>Save();RefreshProfile();panel.Show();
    }
    void Backup(){
        var file=System.IO.Path.Combine(Program.Folder,$"backup-{DateTime.Now:yyyyMMdd-HHmmss-fff}.db");
        try{Save();db.Backup(file);AudioManager.Shared.PlaySuccess();MessageBox.Show("Đã sao lưu tại "+file);}
        catch(Exception e){Program.Log(e);AudioManager.Shared.PlayError();MessageBox.Show("Không thể sao lưu. Hãy kiểm tra thư mục dữ liệu.");}
    }
#if NET10_0_OR_GREATER
    async Task RunUpdateCheckAsync(TextBlock? statusTarget=null){
        var res=await GitHubUpdateChecker.CheckForUpdatesAsync();
        if(!res.Success){
            AudioManager.Shared.PlayError();
            string err=res.ErrorMessage??"Không thể kiểm tra cập nhật.";
            if(statusTarget!=null)statusTarget.Text=err;
            else MessageBox.Show(err,"Kiểm tra cập nhật");
            return;
        }
        if(res.UpdateAvailable){
            AudioManager.Shared.PlayNotification();
            string msg=$"Đã có bản mới v{res.LatestVersion} (hiện tại v{res.CurrentVersion}).";
            if(statusTarget!=null)statusTarget.Text=msg;
            string url=res.InstallerDownloadUrl??res.ReleaseUrl;
            var ans=MessageBox.Show(
                $"{msg}\n\n{res.ReleaseName}\n\nMở trang tải bản cài đặt từ GitHub ngay?",
                "Cập nhật Tiên Linh AI",
                MessageBoxButton.YesNo,
                MessageBoxImage.Information);
            if(ans==MessageBoxResult.Yes){
                try{System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(url){UseShellExecute=true});}
                catch(Exception ex){Program.Log(ex);}
            }
        }else{
            AudioManager.Shared.PlaySuccess();
            string msg=res.ErrorMessage??$"Bạn đang dùng bản mới nhất (v{res.CurrentVersion}).";
            if(statusTarget!=null)statusTarget.Text=msg;
            else MessageBox.Show(msg,"Kiểm tra cập nhật");
        }
    }
#endif
#if NET10_0_OR_GREATER
    AnimationPreview? viewer;
    void OpenPreview(){
        if(viewer!=null){viewer.Activate();return;}
        viewer=new AnimationPreview();
        previewing=true;ResetClock();
        viewer.Closed+=(_,_)=>{viewer=null;previewing=false;ResetClock();};
        viewer.Show();
    }
#endif
    readonly List<Forms.ToolStripMenuItem> realmItems=new();
    bool CanReplay=>IsVisible&&!hidden&&!full&&!locked&&!asleep&&!dark&&
        !drag&&!PreviewActive()&&reward==null&&pose is not (Pose.Breakthrough or Pose.Celebration);
    readonly List<(SpellId Id,string Label,Forms.ToolStripMenuItem Item)> spellItems=new();
    void UpdateRealmMenu(){
        int unlocked=Stage.At(p.Total).Index;
        bool enabled=unlocked>0&&CanReplay;
        for(int i=0;i<realmItems.Count;i++){
            realmItems[i].Available=i<unlocked;
            realmItems[i].Enabled=i<unlocked&&enabled;
        }
#if NET10_0_OR_GREATER
        long now=Environment.TickCount64;
        long wait=Math.Max(0,(spellCooldownUntil-now+999)/1000);
        bool ready=SpellPack.Shared!=null&&p.Effects.Enabled&&activeSpell==null&&!drag&&!hidden&&!full&&wait==0;
        foreach(var (id,label,item) in spellItems){
            int req=SpellRealm(id);
            bool realmOk=Testing||unlocked>=req;
            item.Enabled=realmOk&&(Testing||ready);
            item.Text=realmOk?(wait>0&&!Testing?$"{label} ({wait}s)":label):$"{label} ({Stage.All[req].Name})";
        }
#endif
    }
    void ReplayRealm(int index){
        if(index<1||index>Stage.At(p.Total).Index||!CanReplay)return;
        Select(Pose.Breakthrough,BreakthroughSeconds);
        replayRealm=index;
    }
    void SetupTray(){
        var menu=new Forms.ContextMenuStrip{
            Renderer=new ImmortalMenuRenderer(),
            ShowImageMargin=true,
            BackColor=System.Drawing.Color.FromArgb(41,33,70),
            ForeColor=System.Drawing.Color.FromArgb(245,240,255)
        };
        void AddTo(Forms.ToolStripItemCollection items,string text,Action run)=>items.Add(text,null,(_,_)=>run());
        void ToggleTo(Forms.ToolStripItemCollection items,string text,bool value,Action<bool> run){
            var item=new Forms.ToolStripMenuItem(text){Checked=value,CheckOnClick=true};
            item.Click+=(_,_)=>{run(item.Checked);Save();};items.Add(item);
        }
#if NET10_0_OR_GREATER
        AddTo(menu.Items,"Linh Lịch",OpenCalendar);
        AddTo(menu.Items,"Việc hôm nay",OpenTasks);
        AddTo(menu.Items,"Đả tọa tập trung",OpenFocus);
        AddTo(menu.Items,"Linh Chung",OpenAlarms);
        AddTo(menu.Items,"Ghi chú",OpenNotes);
        AddTo(menu.Items,"Nhật ký tu luyện",OpenJournal);
        menu.Items.Add(new Forms.ToolStripSeparator());
#endif
        AddTo(menu.Items,"Ngự kiếm",()=>Move(Pose.Fly,x>work.Left+work.Width/2?work.Left+20:work.Right-W-20,work.Bottom-H,Pose.Fly));
        AddTo(menu.Items,"Đả tọa",()=>Select(Pose.Meditation,30));
#if NET10_0_OR_GREATER
        var spellsMenu=new Forms.ToolStripMenuItem("Pháp thuật");
        var basicCast=new Forms.ToolStripMenuItem("Thi triển pháp thuật");
        basicCast.Click+=(_,_)=>Select(Pose.Magic,CastSeconds);
        spellsMenu.DropDownItems.Add(basicCast);
        spellsMenu.DropDownItems.Add(new Forms.ToolStripSeparator());
        foreach(var (id,label) in new[]{(SpellId.WanJian,"Vạn Kiếm Quy Tông"),(SpellId.ZiXiao,"Tử Tiêu Thần Lôi"),(SpellId.FaXiang,"Thiên Địa Pháp Tướng")}){
            var item=new Forms.ToolStripMenuItem(label);
            item.Click+=(_,_)=>CastSpell(id);
            spellsMenu.DropDownItems.Add(item);
            spellItems.Add((id,label,item));
        }
        menu.Items.Add(spellsMenu);
#endif
        menu.Items.Add(new Forms.ToolStripSeparator());

        var settingsMenu=new Forms.ToolStripMenuItem("Cài đặt");
        AddTo(settingsMenu.DropDownItems,"Tiểu Thanh Y  •  Hồ sơ và cài đặt",Profile);
#if NET10_0_OR_GREATER
        AddTo(settingsMenu.DropDownItems,"Tiên Cảnh & Hình nền động",OpenWallpaperSettings);
        AddTo(settingsMenu.DropDownItems,"Tương tác cửa sổ",OpenWindowInteractionSettings);
        AddTo(settingsMenu.DropDownItems,"Combo Studio",OpenComboStudio);
#endif
        settingsMenu.DropDownItems.Add(new Forms.ToolStripSeparator());
        ToggleTo(settingsMenu.DropDownItems,"Ẩn nhân vật",false,b=>{hidden=b;if(b)Hide();else if(!full)Show();ResetClock();});
        ToggleTo(settingsMenu.DropDownItems,"Tạm dừng di chuyển",false,b=>paused=b);
        ToggleTo(settingsMenu.DropDownItems,"Yên tĩnh",p.Quiet,b=>{p.Quiet=b;Select(Pose.Idle,1);});
        ToggleTo(settingsMenu.DropDownItems,"Luôn trên cùng",p.Top,b=>Topmost=p.Top=b);
        ToggleTo(settingsMenu.DropDownItems,"Cho chuột xuyên qua",through,b=>{through=b;SyncClickThrough();});
        settingsMenu.DropDownItems.Add(new Forms.ToolStripSeparator());
        foreach(int index in Enumerable.Range(1,Stage.All.Length-1)){
            var item=new Forms.ToolStripMenuItem("Hiệu ứng đột phá "+Stage.All[index].Name);
            item.Click+=(_,_)=>ReplayRealm(index);
            realmItems.Add(item);
            settingsMenu.DropDownItems.Add(item);
        }
#if NET10_0_OR_GREATER
        AddTo(settingsMenu.DropDownItems,"Xem trước hoạt ảnh",()=>OpenPreview());
        AddTo(settingsMenu.DropDownItems,"Tải lại tài nguyên",async ()=>await Task.WhenAll(Assets.Shared.Reload(),VfxPack.Reload(),SpellPack.Reload()));
#endif
        AddTo(settingsMenu.DropDownItems,"Sao lưu tiến trình",Backup);
#if NET10_0_OR_GREATER
        AddTo(settingsMenu.DropDownItems,"Kiểm tra cập nhật",async ()=>await RunUpdateCheckAsync());
#endif
        menu.Items.Add(settingsMenu);

        menu.Opening+=(_,_)=>UpdateRealmMenu();
        UpdateRealmMenu();
        menu.Items.Add(new Forms.ToolStripSeparator());
        AddTo(menu.Items,"Thoát",()=>Dispatcher.BeginInvoke(RequestExit));
        tray.Icon=(!string.IsNullOrEmpty(Environment.ProcessPath)?System.Drawing.Icon.ExtractAssociatedIcon(Environment.ProcessPath):null)??System.Drawing.SystemIcons.Application;tray.Text="Tiểu Thanh Y";tray.ContextMenuStrip=menu;
        tray.DoubleClick+=(_,_)=>Profile();tray.Visible=true;
    }

    Window? interactionWin;
    void OpenWindowInteractionSettings(){
        if(interactionWin!=null){interactionWin.Activate();return;}
        var w=new Window{Title="Tương tác cửa sổ",Width=410,SizeToContent=SizeToContent.Height,Topmost=Topmost};
        ImmortalUi.CreateCard(w,"Tương tác cửa sổ",out var body,"Đồng hành cùng ứng dụng",panelKey:"interaction");
        var opt=p.WindowInteraction;

        var enableCb=new CheckBox{Content="Bật tương tác cửa sổ",IsChecked=opt.Enabled,Foreground=ImmortalUi.GoldText,Margin=new Thickness(0,0,0,10)};
        var levelBox=new ComboBox{ItemsSource=new[]{"Yên tĩnh","Bình thường","Năng động"},SelectedIndex=(int)opt.Level,Width=150};
        var levelRow=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(0,0,0,10)};
        levelRow.Children.Add(new TextBlock{Text="Mức độ:",Foreground=ImmortalUi.MutedText,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(0,0,10,0)});
        levelRow.Children.Add(levelBox);

        var fullCb=new CheckBox{Content="Tự ẩn khi toàn màn hình",IsChecked=opt.AutoHideFullscreen,Foreground=ImmortalUi.MutedText,Margin=new Thickness(0,0,0,8)};
        var dlgCb=new CheckBox{Content="Bật lời thoại tự động",IsChecked=opt.AutoDialogue,Foreground=ImmortalUi.MutedText,Margin=new Thickness(0,0,0,8)};
        var ctCb=new CheckBox{Content="Click-through khi đồng hành làm việc",IsChecked=opt.ClickThroughWhileWorking,Foreground=ImmortalUi.MutedText,Margin=new Thickness(0,0,0,12)};

        void Apply(){
            opt.Enabled=enableCb.IsChecked==true;
            opt.Level=(InteractionLevel)Math.Clamp(levelBox.SelectedIndex,0,2);
            opt.AutoHideFullscreen=fullCb.IsChecked==true;
            opt.AutoDialogue=dlgCb.IsChecked==true;
            opt.ClickThroughWhileWorking=ctCb.IsChecked==true;
            if(!opt.Enabled&&perch!=0)FallFromEdge();
            SyncClickThrough();
            Save();
        }

        enableCb.Click+=(_,_)=>Apply();
        levelBox.SelectionChanged+=(_,_)=>Apply();
        fullCb.Click+=(_,_)=>Apply();
        dlgCb.Click+=(_,_)=>Apply();
        ctCb.Click+=(_,_)=>Apply();

        body.Children.Add(enableCb);
        body.Children.Add(levelRow);
        body.Children.Add(fullCb);
        body.Children.Add(dlgCb);
        body.Children.Add(ctCb);

        var closeBtn=ImmortalUi.PillButton("Đóng",true,(_, _)=>w.Close(),12);
        closeBtn.HorizontalAlignment=HorizontalAlignment.Right;
        body.Children.Add(closeBtn);

        interactionWin=w;
        w.Closed+=(_,_)=>interactionWin=null;
        ShowPanelNearPet(w,"interaction",castPose:false);
    }
    void ShowContextMenu(){
#if NET10_0_OR_GREATER
        ctxMenu??=new ImmortalMenu(tray.ContextMenuStrip!);
        ctxMenu.ShowAt(Forms.Cursor.Position,UpdateRealmMenu);
#else
        tray.ContextMenuStrip!.Show(Forms.Cursor.Position);
#endif
    }

    sealed class ImmortalColorTable:Forms.ProfessionalColorTable
    {
        static readonly System.Drawing.Color Bg=System.Drawing.Color.FromArgb(41,33,70);
        static readonly System.Drawing.Color Hover=System.Drawing.Color.FromArgb(116,86,232);
        static readonly System.Drawing.Color Gold=System.Drawing.Color.FromArgb(235,200,128);
        public override System.Drawing.Color MenuBorder=>Gold;
        public override System.Drawing.Color ToolStripDropDownBackground=>Bg;
        public override System.Drawing.Color ImageMarginGradientBegin=>Bg;
        public override System.Drawing.Color ImageMarginGradientMiddle=>Bg;
        public override System.Drawing.Color ImageMarginGradientEnd=>Bg;
        public override System.Drawing.Color MenuItemSelected=>Hover;
        public override System.Drawing.Color MenuItemSelectedGradientBegin=>Hover;
        public override System.Drawing.Color MenuItemSelectedGradientEnd=>Hover;
        public override System.Drawing.Color MenuItemBorder=>Gold;
        public override System.Drawing.Color SeparatorDark=>System.Drawing.Color.FromArgb(85,235,200,128);
        public override System.Drawing.Color SeparatorLight=>System.Drawing.Color.Transparent;
        public override System.Drawing.Color CheckBackground=>System.Drawing.Color.FromArgb(140,116,86,232);
        public override System.Drawing.Color CheckSelectedBackground=>Hover;
    }

    sealed class ImmortalMenuRenderer():Forms.ToolStripProfessionalRenderer(new ImmortalColorTable())
    {
        protected override void OnRenderItemText(Forms.ToolStripItemTextRenderEventArgs e){
            e.TextColor=e.Item.Enabled
                ?System.Drawing.Color.FromArgb(248,244,255)
                :System.Drawing.Color.FromArgb(135,125,165);
            base.OnRenderItemText(e);
        }
        protected override void OnRenderArrow(Forms.ToolStripArrowRenderEventArgs e){
            e.ArrowColor=System.Drawing.Color.FromArgb(235,200,128);
            base.OnRenderArrow(e);
        }
        protected override void OnRenderItemCheck(Forms.ToolStripItemImageRenderEventArgs e){
            var r=e.ImageRectangle;
            using var pen=new System.Drawing.Pen(System.Drawing.Color.FromArgb(235,200,128),2f);
            e.Graphics.DrawLines(pen,[
                new System.Drawing.Point(r.Left+3,r.Top+r.Height/2),
                new System.Drawing.Point(r.Left+r.Width/2-1,r.Bottom-4),
                new System.Drawing.Point(r.Right-3,r.Top+4)
            ]);
        }
    }
}
