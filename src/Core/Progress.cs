using System.Text.Json;


namespace TienLinh;
public class Realm {public string Name {get;set;}=""; public int Hours {get;set;}}
public record Stage(int Index,int Level,long Next,long Goal)
{
    public static readonly Realm[] All=JsonSerializer.Deserialize<Realm[]>(
        typeof(Stage).Assembly.GetManifestResourceStream("realms.json")!)!;
    public static Stage At(long ms)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(ms);
        int i=Array.FindLastIndex(All,r=>ms>=r.Hours*3600000L);
        if(i==All.Length-1) return new(i,10,0,0);
        long start=All[i].Hours*3600000L, end=All[i+1].Hours*3600000L;
        long step=(end-start)/10;
        int level=(int)((ms-start)/step)+1;
        return new(i,level,start+level*step,end);
    }
    public override string ToString()=> $"{All[Index].Name} · Tầng {Level}";
}
public class Progress
{
    public VfxOptions Effects {get;set;}=new();
    public WindowInteractionOptions WindowInteraction {get;set;}=new();
    public WallpaperSettings Wallpaper {get;set;}=new();
    public AudioOptions Audio {get;set;}=new();
    public long Total {get;set;}
    public long Session {get;set;}
    public Dictionary<string,long> Days {get;set;}=new();
    public List<string> History {get;set;}=new();
    public double? X {get;set;}
    public double? Y {get;set;}
    public double Size {get;set;}=200;
    public double Alpha {get;set;}=1;
    public bool Top {get;set;}=true;
    public bool Quiet {get;set;}
    public int Dress {get;set;}
    public int Sword {get;set;}
    long? last;
    bool eligible;
    DateTime lastLocal;
    public bool Tick(long now,bool visible,DateTime local)
    {
        var elapsed=now-(last??now);
        last=now;
        var prior=lastLocal;
        lastLocal=local;
        bool count=eligible && visible && elapsed is >0 and <=2000;
        eligible=visible;
        if(!count)return false;
        int before=Stage.At(Total).Index;
        Session+=elapsed;
        Total=checked(Total+elapsed);
        // Split the monotonic interval only when wall time crossed midnight normally.
        if(local.Date>prior.Date && (local-prior).TotalMilliseconds<=2000){
            long yesterday=Math.Max(0,elapsed-(long)local.TimeOfDay.TotalMilliseconds);
            if(yesterday>0){
                var previousKey=prior.ToString("yyyy-MM-dd");
                Days[previousKey]=Days.GetValueOrDefault(previousKey)+yesterday;
                elapsed-=yesterday;
            }
        }
        var key=local.ToString("yyyy-MM-dd");
        Days[key]=Days.GetValueOrDefault(key)+elapsed;
        var after=Stage.At(Total).Index;
        for(int i=before+1;i<=after;i++)History.Add($"{local:g} · {Stage.All[i].Name}");
        return after>before;
    }
}

