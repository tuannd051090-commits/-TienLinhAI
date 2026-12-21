namespace TienLinh;

// One clock for the entire trip. Integrating smoothstep velocity keeps
// speed and acceleration continuous through the cruise boundaries.
public static class SwordPath
{
    public const double Mount=.26,Dismount=.25;
    public static double Duration(double distance,double height)=>
        Math.Clamp(.64+distance/(2.35*height),.96,6.5);

    static double Ramp(double time,double ramp){
        double t=time/ramp;
        return ramp*t*t*t*(1-.5*t);
    }

    public static (double Progress,double Lift) Sample(double elapsed,double duration){
        double t=Math.Clamp(elapsed,0,duration);
        double ramp=Math.Min(.64,duration*.46);
        double area=duration-ramp;
        double progress=t<ramp?Ramp(t,ramp)/area:
            duration-t<ramp?1-Ramp(duration-t,ramp)/area:(t-.5*ramp)/area;
        double lift=Route.Flight(Math.Min(1,t/.49))*Route.Flight(Math.Min(1,(duration-t)/.53));
        return (progress,lift);
    }
}
