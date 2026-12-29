namespace TienLinh;

public readonly record struct SpellBeat(int Frame,double Phase,double Strength,double Release,
    double Charge,double Pulse,double Meditation,double Return);

public static class SpellKeyframeTiming
{
    static double Ease(double x){
        x=Math.Clamp(x,0,1);
        return x*x*(3-2*x);
    }
    public static SpellBeat Sample(string id,double elapsedMs,int durationMs){
        double t=Math.Clamp(elapsedMs,0,Math.Max(1,durationMs));
        double u=t/Math.Max(1,durationMs);
        var (release,peak)=id switch{
            "WanJian"=>(2570,.48), "ZiXiao"=>(2060,.42), "FaXiang"=>(2850,.43),
            "BingJing"=>(1840,.34), "LiuHuo"=>(1920,.4), "JinZhong"=>(2130,.36),
            "BeiDou"=>(2380,.39), "LianHua"=>(2250,.36), _=>(durationMs/2,.5)
        };
        double p=t/Math.Max(1,release);
        bool sword=id=="WanJian",fire=id=="LiuHuo",avatar=id=="FaXiang";
        int frame=sword?(p<.24?0:p<.54?1:p<.78?2:p<1?3:u<.87?4:5):
            fire?(t<240?0:t<560?1:t<1030?2:t<1570?3:t<1920?4:5):
            p<.125?0:p<.29?1:p<.54?2:p<.81?3:p<1?4:5;
        bool retime=id is "BingJing" or "JinZhong" or "BeiDou" or "LianHua";
        double phase=!retime?u:p<1?peak*Math.Pow(p,2.15):
            peak+(1-peak)*(t-release)/Math.Max(1,durationMs-release);
        double charge=fire?Math.Clamp((t-560)/870,0,1)*Math.Clamp((1570-t)/150,0,1):
            Ease((p-.27)/.49)*(1-Ease((p-.79)/.2));
        double pulse=fire?Math.Max(0,1-Math.Abs(t-1960)/190):p<1?0:Math.Exp(-(t-release)/280);
        double rest=sword||fire?0:Ease((u-.905)/.085);
        return new(avatar?Math.Min(3,frame):frame,phase,retime?.12+.88*Ease((p-.52)/.48):1,
            release,charge,pulse,avatar?Ease((p-.48)/.38):0,rest);
    }
    public static int ResolveKeyframe(string spellId,double elapsedMs,int durationMs)=>
        Sample(spellId,elapsedMs,durationMs).Frame;

    public static double FireLaunchMs(int wave,int index)=>wave==0?840+120*index:2064+192*index;
}
