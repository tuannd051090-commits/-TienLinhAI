using System.Runtime.InteropServices;
using System.Text.Json;
namespace TienLinh;
public sealed partial class Store:IDisposable
{
    const string Library="winsqlite3.dll";
    [DllImport(Library,CharSet=CharSet.Unicode,ExactSpelling=true)] static extern int sqlite3_open16(string path,out IntPtr db);
    [DllImport(Library)] static extern int sqlite3_close(IntPtr db);
    [DllImport(Library,CharSet=CharSet.Unicode,ExactSpelling=true)] static extern int sqlite3_prepare16_v2(IntPtr db,string sql,int len,out IntPtr stmt,IntPtr tail);
    [DllImport(Library,CharSet=CharSet.Unicode,ExactSpelling=true)] static extern int sqlite3_bind_text16(IntPtr stmt,int index,string text,int len,IntPtr destroy);
    [DllImport(Library)] static extern int sqlite3_step(IntPtr stmt);
    [DllImport(Library)] static extern IntPtr sqlite3_column_text16(IntPtr stmt,int i);
    [DllImport(Library)] static extern int sqlite3_finalize(IntPtr stmt);
    IntPtr db;
    static void Check(int code){if(code!=0)throw new IOException($"SQLite {code}");}
    public Store(string file)
    {
        Check(sqlite3_open16(file,out db));
        Run("CREATE TABLE IF NOT EXISTS checkpoint(id INTEGER PRIMARY KEY, data TEXT NOT NULL)");
        Run("CREATE TABLE IF NOT EXISTS productivity(id INTEGER PRIMARY KEY, data TEXT NOT NULL)");
        Run("PRAGMA user_version=1");
    }
    string? Run(string sql,string? data=null)
    {
        Check(sqlite3_prepare16_v2(db,sql,-1,out var stmt,IntPtr.Zero));
        try{
            if(data!=null)Check(sqlite3_bind_text16(stmt,1,data,-1,new IntPtr(-1)));
            int rc=sqlite3_step(stmt);
            if(rc==100)return Marshal.PtrToStringUni(sqlite3_column_text16(stmt,0));
            if(rc!=101)throw new IOException($"SQLite step {rc}");
            return null;
        }finally{sqlite3_finalize(stmt);}
    }
    public Progress Load()
    {
        var raw=Run("SELECT data FROM checkpoint WHERE id=1");
        if(raw==null)return new();
        var data=System.Text.Json.Nodes.JsonNode.Parse(raw)??throw new InvalidDataException();
        var p=data.Deserialize<Progress>()??throw new InvalidDataException();
        p.Dress=data["SilkVariant"]?.GetValue<int>()??p.Dress;
        p.Sword=data["CharmVariant"]?.GetValue<int>()??p.Sword;
        if(p.Total<0||p.Days.Values.Any(t=>t<0)||p.Days.Values.Sum()!=p.Total||
            !Wardrobe.Available(p.Dress,Stage.At(p.Total).Index)||!Wardrobe.Available(p.Sword,Stage.At(p.Total).Index))
            throw new InvalidDataException();
        p.Session=0;
        return p;
    }
    public void Save(Progress p){
        Run("BEGIN IMMEDIATE");
        try{
            // Older builds only accept realm rewards in Dress and Sword.
            var data=JsonSerializer.SerializeToNode(p)!;
            if(p.Dress>=Wardrobe.RealmItems){data["SilkVariant"]=p.Dress;data["Dress"]=0;}
            if(p.Sword>=Wardrobe.RealmItems){data["CharmVariant"]=p.Sword;data["Sword"]=0;}
            Run("INSERT OR REPLACE INTO checkpoint VALUES(1,?)",data.ToJsonString());
            Run("COMMIT");
        }catch{Run("ROLLBACK");throw;}
    }
    public void Backup(string file){
        if(File.Exists(file))throw new IOException("File exists");
        Run("VACUUM INTO ?",file);
    }
    public void Dispose(){if(db!=IntPtr.Zero){sqlite3_close(db);db=IntPtr.Zero;}}
}

