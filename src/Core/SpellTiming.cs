namespace TienLinh;

public readonly record struct SpellBeat(int Frame,double Phase,double Strength,double Release,
    double Charge,double Pulse,double Meditation,double Return);

public static class SpellKeyframeTiming
{
    public const int AttackWaveCount=3;
    public const int SwordDurationMs=7500,ThunderDurationMs=5900,FireDurationMs=6900;
    public static int SwordWaveMs(int wave,int firstRelease=2570)=>firstRelease+1450*wave;
    public static int ThunderStrikeMs(int wave,int firstStrike=2060)=>firstStrike+1150*wave;
    public const int FireWavePeriodMs=1800,FireFirstLaunchMs=840;
    public static int FireWaveMs(int wave)=>FireFirstLaunchMs+FireWavePeriodMs*wave;
    public static double FireLaunchMs(int wave,int index)=>FireWaveMs(wave)+75*index;
    public static int FireImpactMs(int wave)=>FireWaveMs(wave)+1080;

    static double Ease(double x){
        x=Math.Clamp(x,0,1);
        return x*x*(3-2*x);
    }
    public static SpellBeat Sample(string id,double elapsedMs,int durationMs){
        double t=Math.Clamp(elapsedMs,0,Math.Max(1,durationMs));
        double u=t/Math.Max(1,durationMs);
        if(id=="LiuHuo")return SampleFire(t,u);
        var (release,peak)=id switch{
            "WanJian"=>(2570,.48), "ZiXiao"=>(2060,.42), "FaXiang"=>(2850,.43),
            "BingJing"=>(1840,.34), "JinZhong"=>(2130,.36),
            "BeiDou"=>(2380,.39), "LianHua"=>(2250,.36), _=>(durationMs/2,.5)
        };
        double p=t/Math.Max(1,release);
        bool sword=id=="WanJian",avatar=id=="FaXiang";
        int frame=sword?(p<.24?0:p<.54?1:p<.78?2:p<1?3:u<.87?4:5):
            p<.125?0:p<.29?1:p<.54?2:p<.81?3:p<1?4:5;
        bool retime=id is "BingJing" or "JinZhong" or "BeiDou" or "LianHua";
        double phase=!retime?u:p<1?peak*Math.Pow(p,2.15):
            peak+(1-peak)*(t-release)/Math.Max(1,durationMs-release);
        double charge=Ease((p-.27)/.49)*(1-Ease((p-.79)/.2));
        double pulse=p<1?0:Math.Exp(-(t-release)/280);
        if(sword||id=="ZiXiao"){
            pulse=0;
            for(int wave=0;wave<AttackWaveCount;wave++){
                int at=sword?SwordWaveMs(wave):ThunderStrikeMs(wave);
                if(t>=at)pulse=Math.Max(pulse,Math.Exp(-(t-at)/280));
            }
        }
        double rest=sword?0:Ease((u-.905)/.085);
        return new(avatar?Math.Min(3,frame):frame,phase,retime?.12+.88*Ease((p-.52)/.48):1,
            release,charge,pulse,avatar?Ease((p-.48)/.38):0,rest);
    }
    static SpellBeat SampleFire(double t,double u){
        int wave=Math.Clamp((int)((t-FireFirstLaunchMs)/FireWavePeriodMs),0,AttackWaveCount-1);
        double age=t-FireWaveMs(wave);
        // Complete the hand seal once. Subsequent volleys alternate only
        // between the open-hand recovery pose and the forward palm release.
        int frame=t<FireFirstLaunchMs?t<120?0:t<280?1:t<460?2:t<660?3:4:
            age<560?5:wave<AttackWaveCount-1||age<920?4:0;
        double charge=t<FireFirstLaunchMs?Ease((t-220)/400)*(1-Ease((t-660)/180)):0;
        double pulse=age<0?0:1-Ease((age-80)/520);
        return new(frame,u,1,FireFirstLaunchMs,charge,pulse,0,0);
    }

    public static int ResolveKeyframe(string spellId,double elapsedMs,int durationMs)=>
        Sample(spellId,elapsedMs,durationMs).Frame;

}
