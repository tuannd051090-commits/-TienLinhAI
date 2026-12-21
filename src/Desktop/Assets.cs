#if NET10_0_OR_GREATER
using System.IO;
using System.Windows.Threading;
namespace TienLinh;

public sealed class Assets
{
    public static Assets Shared {get;private set;}=new(Locate());
    internal static void IsolatePreviewTest(){
        var fixture=Path.Combine(Program.Folder,"fixture");
        var source=Path.Combine(Locate(),"vfx");
        if(Directory.Exists(source)){
            Directory.CreateDirectory(Path.Combine(fixture,"vfx","textures"));
            File.Copy(Path.Combine(source,"effects.json"),Path.Combine(fixture,"vfx","effects.json"));
            foreach(var file in Directory.EnumerateFiles(Path.Combine(source,"textures"),"*.png"))
                File.Copy(file,Path.Combine(fixture,"vfx","textures",Path.GetFileName(file)));
        }
        Shared=new(fixture);
    }
    public bool LoadFailed{get;private set;}
    public string Root{get;}
    public SpritePack? Pack{get;private set;}
    public string Status{get;private set;}="Đang kiểm tra tài nguyên…";
    public event Action? Changed;
    readonly DispatcherTimer timer=new(){Interval=TimeSpan.FromSeconds(1)};
    int divisor=2;
    public void SetDisplayHeight(double pixels){
        int next=pixels<=280?3:pixels<=420?2:1;
        if(divisor==next)return;
        divisor=next;
        previous=null;
    }
    bool busy;
    string? previous;
    internal static string Locate(){
        const string path="assets/characters/thanh-y";
        string local=Path.Combine(AppContext.BaseDirectory,path);
        if(Directory.Exists(local))return local;
        for(var dir=new DirectoryInfo(AppContext.BaseDirectory);dir!=null;dir=dir.Parent)
            if(File.Exists(Path.Combine(dir.FullName,"TienLinhAI.sln")))return Path.Combine(dir.FullName,path);
        return local;
    }
    public Assets(string root){Root=root;timer.Tick+=async (_,_)=>await Reload(false);}
    public void Start(){if(timer.IsEnabled)return;timer.Start();_=Reload();}
    string Fingerprint(){
        var manifest=new FileInfo(Path.Combine(Root,"animations.json"));
        if(!manifest.Exists)return "";
        var files=new List<FileInfo>{manifest};
        foreach(string dir in new[]{"sprites","sheets","atlases"}){
            var folder=new DirectoryInfo(Path.Combine(Root,dir));
            if(folder.Exists&&!folder.Attributes.HasFlag(FileAttributes.ReparsePoint))
                files.AddRange(folder.EnumerateFiles("*.png"));
        }
        return string.Join("|",files.OrderBy(f=>f.FullName).Select(f=>$"{f.FullName}:{f.Length}:{f.LastWriteTimeUtc.Ticks}"));
    }
    public async Task Reload(bool force=true){
        if(busy)return;
        busy=true;
        try{
            string snapshot=await Task.Run(Fingerprint);
            if(!force&&snapshot==previous)return;
            previous=snapshot;LoadFailed=false;
            if(snapshot==""){
                Pack=null;Status="Chưa có animations.json • Dùng nhân vật tích hợp";
            }else{
                int requested=divisor;
                var candidate=await Task.Run(()=>SpritePack.Load(Root,requested));
                if(requested!=divisor){previous=null;return;}
                if(snapshot!=await Task.Run(Fingerprint)){previous=null;return;}
                Pack=candidate;Status=$"Đã nạp {Pack.Count} hoạt ảnh";
            }
        }catch(Exception e){
            LoadFailed=true;
            Status=(Pack==null?"Dùng nhân vật tích hợp":"Giữ bộ ảnh hợp lệ trước đó")+" • "+e.Message;
        }finally{busy=false;}
        Changed?.Invoke();
    }
}
#endif
