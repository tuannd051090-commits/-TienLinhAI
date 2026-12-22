using System.Windows;
using System.Windows.Controls;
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
            (s.Index+1<design.colors.Length?$"Sắp mở   {design.costumes[s.Index+1]} và {design.artifacts[s.Index+1]}":"Đã mở toàn bộ bộ sưu tập");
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
        var stack=new StackPanel{Margin=new Thickness(24)};
        panel=new Window{Title="Tiên Linh  •  Hồ sơ",Width=475,Height=Math.Min(740,SystemParameters.WorkArea.Height-40),WindowStartupLocation=WindowStartupLocation.CenterScreen,
            Background=new SolidColorBrush(Color.FromRgb(249,246,255)),DataContext=model,Content=new ScrollViewer{Content=stack,VerticalScrollBarVisibility=ScrollBarVisibility.Auto}};
        panel.Closed+=(_,_)=>{panel=null;reloadRewards=null;shownRealm=-1;};
        void Title(string text)=>stack.Children.Add(new TextBlock{Text=text,FontSize=19,FontWeight=FontWeights.SemiBold,Foreground=Brushes.Indigo,Margin=new Thickness(0,12,0,9)});
        var preview=new CharacterRenderer{Height=126};
        preview.Equip(p.Dress,p.Sword);preview.Draw(Pose.Fly,1.15,false,false);
        stack.Children.Add(preview);
        Title("Tiểu Thanh Y   ✧   Nhật ký tu luyện");
        var status=new TextBlock{FontSize=15,LineHeight=23,TextWrapping=TextWrapping.Wrap};
        status.SetBinding(TextBlock.TextProperty,"Summary");stack.Children.Add(status);
        var bar=new ProgressBar{Height=8,Margin=new Thickness(0,14,0,8),Foreground=Brushes.MediumPurple};
        bar.SetBinding(ProgressBar.ValueProperty,new System.Windows.Data.Binding("Percent"){Mode=System.Windows.Data.BindingMode.OneWay});stack.Children.Add(bar);
        Title("Tiên y và pháp bảo");
        var choices=new StackPanel();stack.Children.Add(choices);
        void Choice(string[] items,int selected,Action<int> set){
            var box=new ComboBox{ItemsSource=items.Take(Stage.At(p.Total).Index+1).ToArray(),SelectedIndex=selected,Padding=new Thickness(7),Margin=new Thickness(0,0,0,6)};
            box.SelectionChanged+=(_,_)=>{if(box.SelectedIndex<0)return;set(box.SelectedIndex);fairy.Equip(p.Dress,p.Sword);preview.Equip(p.Dress,p.Sword);Save();};
            choices.Children.Add(box);
        }
        var history=new TextBlock();
        reloadRewards=()=>{
        shownRealm=Stage.At(p.Total).Index;
        choices.Children.Clear();
        history.Text=p.History.Count==0?"Đang tích lũy cho lần đột phá đầu tiên":string.Join("\n",p.History.AsEnumerable().Reverse());
        Choice(fairy.Design.costumes,p.Dress,i=>p.Dress=i);
        Choice(fairy.Design.artifacts,p.Sword,i=>p.Sword=i);
        };
        void SliderRow(string label,double min,double max,double current,Action<double> apply){
            stack.Children.Add(new TextBlock{Text=label,Margin=new Thickness(0,7,0,4)});
            var control=new Slider{Minimum=min,Maximum=max,Value=current};
            control.ValueChanged+=(_,_)=>apply(control.Value);
            stack.Children.Add(control);
        }
        SliderRow("Chiều cao",120,340,Height,v=>{Height=p.Size=v;Width=v*180/210;Place();});
        SliderRow("Độ rõ",.25,1,Opacity,v=>Opacity=p.Alpha=v);
#if NET10_0_OR_GREATER
        Title("Hiệu ứng linh lực");
        var v=p.Effects;
        void Switch(string label,bool value,Action<bool> apply){
            var item=new CheckBox{Content=label,IsChecked=value,Margin=new Thickness(0,5,0,5)};
            item.Click+=(_,_)=>{apply(item.IsChecked==true);StopEffects();Save();};
            stack.Children.Add(item);
        }
        Switch("Bật hiệu ứng",v.Enabled,b=>v.Enabled=b);
        string[] levels=["low","balanced","high"];
        var quality=new ComboBox{ItemsSource=new[]{"Thấp","Trung bình","Cao"},SelectedIndex=Array.IndexOf(levels,v.Quality),Padding=new Thickness(6)};
        quality.SelectionChanged+=(_,_)=>{v.Quality=levels[quality.SelectedIndex];Save();};
        stack.Children.Add(quality);
        SliderRow("Độ sáng hiệu ứng",0,1,v.Brightness,n=>v.Brightness=n);
        SliderRow("Mật độ hạt linh khí",0,1,v.Density,n=>v.Density=n);
        Switch("Vệt ngự kiếm",v.Trail,b=>v.Trail=b);
        Switch("Thiên lôi",v.Lightning,b=>v.Lightning=b);
        Switch("Giảm chuyển động",v.ReduceMotion,b=>v.ReduceMotion=b);
        Switch("Giảm hiệu ứng khi ứng dụng toàn màn hình trên màn hình khác",v.AutoReduce,b=>v.AutoReduce=b);
#endif
        Title("Lịch sử đột phá");
        stack.Children.Add(history);
        panel.Closing+=(_,_)=>Save();RefreshProfile();panel.Show();
    }
    void Backup(){
        var file=System.IO.Path.Combine(Program.Folder,$"backup-{DateTime.Now:yyyyMMdd-HHmmss-fff}.db");
        try{Save();db.Backup(file);MessageBox.Show("Đã sao lưu tại "+file);}
        catch(Exception e){Program.Log(e);MessageBox.Show("Không thể sao lưu. Hãy kiểm tra thư mục dữ liệu.");}
    }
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
            bool realmOk=Testing||spellTestUnlock||unlocked>=req;
            item.Enabled=realmOk&&(Testing||spellTestUnlock||ready);
            item.Text=realmOk?(wait>0&&!Testing&&!spellTestUnlock?$"{label} ({wait}s)":label):$"{label} ({Stage.All[req].Name})";
        }
#endif
    }
    void ReplayRealm(int index){
        if(index<1||index>Stage.At(p.Total).Index||!CanReplay)return;
        Select(Pose.Breakthrough,BreakthroughSeconds);
        replayRealm=index;
    }
    void SetupTray(){
        var menu=new Forms.ContextMenuStrip();
        void Add(string text,Action run)=>menu.Items.Add(text,null,(_,_)=>run());
        void Toggle(string text,bool value,Action<bool> run){
            var item=new Forms.ToolStripMenuItem(text){Checked=value,CheckOnClick=true};
            item.Click+=(_,_)=>{run(item.Checked);Save();};menu.Items.Add(item);
        }
        Add("Tiểu Thanh Y  •  Hồ sơ và cài đặt",Profile);
#if NET10_0_OR_GREATER
        Add("Xem trước hoạt ảnh",()=>OpenPreview());
        Add("Tải lại tài nguyên",async ()=>await Task.WhenAll(Assets.Shared.Reload(),VfxPack.Reload(),SpellPack.Reload()));
#endif
        Toggle("Ẩn nhân vật",false,b=>{hidden=b;if(b)Hide();else if(!full)Show();ResetClock();});
        Toggle("Tạm dừng di chuyển",false,b=>paused=b);
        Toggle("Yên tĩnh",p.Quiet,b=>{p.Quiet=b;Select(Pose.Idle,1);});
        Toggle("Luôn trên cùng",p.Top,b=>Topmost=p.Top=b);
        Toggle("Cho chuột xuyên qua",false,b=>Native.Style(handle,through=b));
        menu.Items.Add(new Forms.ToolStripSeparator());
        Add("Ghé con trỏ",CursorTrip);Add("Thăm biểu tượng",Explore);Add("Đậu trên cửa sổ",Edge);
        Add("Ngự kiếm",()=>Move(Pose.Fly,x>work.Left+work.Width/2?work.Left+20:work.Right-W-20,work.Bottom-H,Pose.Fly));
        Add("Đả tọa",()=>Select(Pose.Meditation,30));Add("Ngủ trên mây",()=>Select(Pose.Sleep,30));
        Add("Thi triển pháp thuật",()=>Select(Pose.Magic,CastSeconds));
#if NET10_0_OR_GREATER
        var spellsMenu=new Forms.ToolStripMenuItem("Pháp thuật");
        foreach(var (id,label) in new[]{(SpellId.WanJian,"Vạn Kiếm Quy Tông"),(SpellId.ZiXiao,"Tử Tiêu Thần Lôi"),(SpellId.FaXiang,"Thiên Địa Pháp Tướng")}){
            var item=new Forms.ToolStripMenuItem(label);
            item.Click+=(_,_)=>CastSpell(id);
            spellsMenu.DropDownItems.Add(item);
            spellItems.Add((id,label,item));
        }
        spellsMenu.DropDownItems.Add(new Forms.ToolStripSeparator());
        var unlockSpells=new Forms.ToolStripMenuItem("Mở khóa thử nghiệm"){CheckOnClick=true};
        unlockSpells.Click+=(_,_)=>{spellTestUnlock=unlockSpells.Checked;UpdateRealmMenu();};
        spellsMenu.DropDownItems.Add(unlockSpells);
        menu.Items.Add(spellsMenu);
#endif
        foreach(int index in Enumerable.Range(1,Stage.All.Length-1)){
            var item=new Forms.ToolStripMenuItem("Hiệu ứng đột phá "+Stage.All[index].Name);
            item.Click+=(_,_)=>ReplayRealm(index);
            realmItems.Add(item);
            menu.Items.Add(item);
        }
        menu.Opening+=(_,_)=>UpdateRealmMenu();
        UpdateRealmMenu();
        menu.Items.Add(new Forms.ToolStripSeparator());Add("Sao lưu tiến trình",Backup);Add("Thoát",Close);
        tray.Icon=System.Drawing.SystemIcons.Application;tray.Text="Tiểu Thanh Y";tray.ContextMenuStrip=menu;
        tray.DoubleClick+=(_,_)=>Profile();tray.Visible=true;
    }
}
