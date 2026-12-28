namespace TienLinh;

// One clock for the entire trip. Integrating quintic smootherstep velocity keeps
// speed, acceleration, and jerk continuous through the cruise boundaries.
public static class SwordPath
{
    public const double Mount=.22,Dismount=.30;
    public static double Duration(double distance,double height)=>
        Math.Clamp(1.35+distance/(1.85*height),2.2,8.5);

    static double Ramp(double time,double ramp){
        double t=time/ramp;
        return ramp*t*t*t*t*(2.5-3*t+t*t);
    }

    public static (double Progress,double Lift) Sample(double elapsed,double duration){
        double t=Math.Clamp(elapsed,0,duration);
        double ramp=Math.Min(1.35,duration*.48);
        double area=duration-ramp;
        double progress=t<ramp?Ramp(t,ramp)/area:
            duration-t<ramp?1-Ramp(duration-t,ramp)/area:(t-.5*ramp)/area;
        double lift=Route.Flight(Math.Min(1,t/1.05))*Route.Flight(Math.Min(1,(duration-t)/1.15));
        return (progress,lift);
    }
}
