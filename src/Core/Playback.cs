namespace TienLinh;

// Keep presentation order after a delayed UI callback. Never replay a backlog
// in a burst after resuming from sleep or a blocked dispatcher.
public sealed class Playback
{
    public int Index {get;private set;}
    double due;
    public void Reset(double now,double fps){
        Index=0;
        due=now+1/fps;
    }
    public int Advance(double now,double fps,int count,bool loop){
        if(count<=1||(!loop&&Index==count-1)||now<due)return Index;
        Index=(Index+1)%count;
        double period=1/fps;
        due=Math.Max(due+period,now+period*.55);
        return Index;
    }
    public double DelayMs(double now,int count,bool loop)=>
        count<=1||(!loop&&Index==count-1)?500:Math.Clamp((due-now)*1000,1,500);
}
