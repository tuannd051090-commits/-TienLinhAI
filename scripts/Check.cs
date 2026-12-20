using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
namespace TienLinh;
static class CheckRunner{
    static void Verify(bool ok){if(!ok)throw new Exception("Assertion failed");}
    [STAThread] static int Main(){
        try{
            Verify(Stage.All.Length==15);
            for(int i=1;i<15;i++){
                var t=Stage.All[i].Hours*3600000L;
                Verify(Stage.At(t-1).Level==10&&Stage.At(t).Index==i);
            }
            var p=new Progress();
            foreach(int t in new[]{0,1000,2000,3000,4000,5000,500000})
                p.Tick(t,t!=2000,DateTime.Today);
            Verify(p.Total==3000);
            p=new Progress{Total=28799000};
            p.Days.Add("old",p.Total);
            p.Tick(0,true,DateTime.Now);
            Verify(p.Tick(1000,true,DateTime.Now));
            string file=Path.GetTempFileName();
            using(var db=new Store(file)){db.Save(p);db.Save(p);}
            using(var db=new Store(file)){
                var read=db.Load();
                Verify(read.Total==28800000&&read.Session==0&&read.History.Count==1&&read.Days.Count==2);
            }
            File.Delete(file);
            Console.WriteLine("PASS: 15 realms, visibility, suspend gap, breakthrough, SQLite restart");
            var f=new Fairy();
            f.Equip(p.Dress,p.Sword);f.Measure(new Size(360,420));f.Arrange(new Rect(0,0,360,420));
            var output=Directory.CreateDirectory("dist/render-"+Guid.NewGuid()).FullName;
            foreach(Pose pose in Enum.GetValues(typeof(Pose))){
                for(int frame=0;frame<=75;frame++)f.Draw(pose,3*(int)pose+frame/30d,false,false);
                f.UpdateLayout();
                var bmp=new RenderTargetBitmap(360,420,96,96,PixelFormats.Pbgra32);
                bmp.Render(f);
                var png=new PngBitmapEncoder();
                png.Frames.Add(BitmapFrame.Create(bmp));
                using var stream=File.Create(Path.Combine(output,pose+".png"));
                png.Save(stream);
            }
            Console.WriteLine("PASS: render 23 states");
            return 0;
        }catch(Exception e){Console.WriteLine(e);return 1;}
    }
}



