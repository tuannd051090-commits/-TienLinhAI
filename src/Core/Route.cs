using System.Drawing;
namespace TienLinh;
public static class Route
{
    public static bool CanLand(Rectangle window,Rectangle work,double width,double height)=>
        window.Height>0 && window.Top>=work.Top+height && window.Top<work.Bottom-height*.13 &&
        Math.Min(window.Right,work.Right)-Math.Max(window.Left,work.Left)>=width;
    public static double Left(Rectangle window,Rectangle work,double width,double fraction){
        var start=Math.Max(window.Left,work.Left);
        var end=Math.Min(window.Right,work.Right)-width;
        return start+Math.Max(0,end-start)*Math.Clamp(fraction,0,1);
    }
    // Zero speed and acceleration at takeoff and landing.
    public static double Flight(double t)=>t*t*t*(10+t*(6*t-15));
    public static bool NeedsSword(double distance,double height)=>distance>1.2*height;
    // Integrate a short ramp at either end, keeping a steady stride in between.
    public static double Ground(double t){
        const double ramp=.16;
        double edge=Math.Min(t,1-t);
        double u=edge/ramp;
        double step=(edge<ramp?ramp*u*u*u*(1-.5*u):edge-ramp*.5)/(1-ramp);
        return t<=.5?step:1-step;
    }
    public static double Ease(double t)=>t*t*(3-2*t);
    public static double Arc(double t,double headroom)=>4*t*(1-t)*Math.Clamp(headroom,0,92);
}
