using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Automation;
using System.Drawing;
using System.Windows.Forms;

namespace TienLinh;
internal static class Native
{
    [StructLayout(LayoutKind.Sequential)]
    struct Box { public int L,T,R,B; }
    [DllImport("user32")] static extern bool GetWindowRect(nint h,out Box b);
    [DllImport("user32")] internal static extern nint GetForegroundWindow();
    [DllImport("user32")] internal static extern nint GetWindow(nint h,int direction);
    [DllImport("user32")] static extern bool IsWindowVisible(nint h);
    [DllImport("user32")] static extern bool IsIconic(nint h);
    [DllImport("user32")] static extern bool IsZoomed(nint h);
    [DllImport("user32")] static extern uint GetWindowThreadProcessId(nint h,out uint pid);
    [DllImport("user32",CharSet=CharSet.Unicode)] static extern int GetClassName(nint h,StringBuilder sb,int max);
    [DllImport("user32")] static extern int GetWindowLong(nint h,int index);
    [DllImport("user32")] static extern int SetWindowLong(nint h,int index,int value);
    [DllImport("user32")] static extern bool GetLastInputInfo(ref Input input);
    [DllImport("user32")] static extern nint FindWindowEx(nint h,nint prev,string cls,string? name);
    [DllImport("user32")] static extern nint RegisterPowerSettingNotification(nint h,ref Guid id,int flags);
    [DllImport("user32")] internal static extern bool UnregisterPowerSettingNotification(nint handle);
    [DllImport("user32")] internal static extern bool SetProcessDpiAwarenessContext(nint value);
    [DllImport("dwmapi")] static extern int DwmGetWindowAttribute(nint h,int attr,out int value,int size);
    [DllImport("dwmapi")] static extern int DwmGetWindowAttribute(nint h,int attr,out Box value,int size);
    [StructLayout(LayoutKind.Sequential)] struct Input {public uint Size,Time;}
    public static bool Inactive(){
        var input=new Input{Size=8};
        return GetLastInputInfo(ref input)&&unchecked((uint)Environment.TickCount-input.Time)>180000;
    }
    public static nint Power(nint h){
        Guid id=new("6fe69556-704a-47a0-8f24-c28d936fda47");
        return RegisterPowerSettingNotification(h,ref id,0);
    }
    public static void Style(nint h,bool pass){
        int style=GetWindowLong(h,-20)|0x08000080;
        SetWindowLong(h,-20,pass?style|32:style&~32);
    }
    public static Rectangle Bounds(nint h){
        if(h==0||IsIconic(h)||!IsWindowVisible(h))return Rectangle.Empty;
        if(DwmGetWindowAttribute(h,9,out Box dwm,Marshal.SizeOf<Box>())==0&&dwm.R>dwm.L&&dwm.B>dwm.T)
            return Rectangle.FromLTRB(dwm.L,dwm.T,dwm.R,dwm.B);
        if(!GetWindowRect(h,out var r))return Rectangle.Empty;
        return Rectangle.FromLTRB(r.L,r.T,r.R,r.B);
    }
    static bool Shell(nint h)=>FindWindowEx(h,0,"SHELLDLL_DefView",null)!=0||h==FindWindowEx(0,0,"Progman",null);
    static readonly int SelfPid=Environment.ProcessId;
    public static bool IsMaximized(nint h)=>h!=0&&IsZoomed(h);
    public static bool IsFullscreenAppActive(nint pet){
        var fg=GetForegroundWindow();
        if(fg==0||fg==pet||IsIconic(fg)||!IsWindowVisible(fg)||Shell(fg))return false;
        var sb=new StringBuilder(64);
        if(GetClassName(fg,sb,sb.Capacity)>0){
            var cls=sb.ToString();
            if(cls is "Progman" or "WorkerW" or "Shell_TrayWnd" or "Shell_SecondaryTrayWnd" or "NotifyIconOverflowWindow")
                return false;
        }
        var b=Bounds(fg);
        if(b.IsEmpty)return false;
        var scr=Screen.FromHandle(fg).Bounds;
        return b.Left<=scr.Left && b.Top<=scr.Top && b.Right>=scr.Right && b.Bottom>=scr.Bottom;
    }
    public static string ProcessName(nint h){
        if(h==0)return "";
        try{
            GetWindowThreadProcessId(h,out uint pid);
            if(pid==0||pid==SelfPid)return "";
            using var proc=Process.GetProcessById((int)pid);
            return proc.ProcessName;
        }catch{return "";}
    }
    public static bool IsEligibleCompanionWindow(nint h,nint pet){
        if(h==0||h==pet||IsIconic(h)||!IsWindowVisible(h)||Shell(h))return false;
        GetWindowThreadProcessId(h,out uint pid);
        if(pid==0||pid==SelfPid)return false;
        var sb=new StringBuilder(64);
        if(GetClassName(h,sb,sb.Capacity)>0){
            var cls=sb.ToString();
            if(cls is "#32770" or "Shell_TrayWnd" or "Shell_SecondaryTrayWnd" or "NotifyIconOverflowWindow" or "Windows.UI.Core.CoreWindow")
                return false;
        }
        return !Bounds(h).IsEmpty;
    }
    public static Rectangle Active(nint pet){
        var h=GetForegroundWindow();
        return h==pet||Shell(h)?Rectangle.Empty:Bounds(h);
    }
    public static bool Covered(nint pet,Rectangle r){
        if(r.IsEmpty||DwmGetWindowAttribute(pet,14,out int hidden,4)==0&&hidden!=0)return true;
        r.Inflate(-r.Width/4,-r.Height/5);
        using var region=new Region(r);
        using var matrix=new System.Drawing.Drawing2D.Matrix();
        nint h=pet;
        for(int i=0;i<150 && (h=GetWindow(h,3))!=0;i++){
            var b=Bounds(h);
            if(!b.IntersectsWith(r)||(GetWindowLong(h,-20)&0x80000)!=0||Shell(h))continue;
            if(DwmGetWindowAttribute(h,14,out int cloak,4)==0&&cloak!=0)continue;
            region.Exclude(b);
            if(region.GetRegionScans(matrix).Length==0)return true;
        }
        return false;
    }
    public static IconSpot[] Icons(){
        try{
            foreach(var cls in new[]{"Progman","WorkerW"}){
                nint host=0;
                while((host=FindWindowEx(0,host,cls,null))!=0){
                    var view=FindWindowEx(host,0,"SHELLDLL_DefView",null);
                    if(view==0)continue;
                    var list=FindWindowEx(view,0,"SysListView32",null);
                    if(list==0||!IsWindowVisible(list))continue;
                    var items=AutomationElement.FromHandle(list).FindAll(TreeScope.Children,
                        new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.ListItem));
                    return items.Cast<AutomationElement>().Take(250).Select(x=>x.Current)
                        .Where(info=>!info.BoundingRectangle.IsEmpty).Select(info=>{var r=info.BoundingRectangle;return new IconSpot(info.Name,new Rectangle((int)r.X,(int)r.Y,(int)r.Width,(int)r.Height));}).ToArray();
                }
            }
        }catch(Exception e){Program.Log(e);}
        return [];
    }
}
