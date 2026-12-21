namespace TienLinh;
public sealed class VfxOptions
{
    public bool Enabled {get;set;}=true;
    public string Quality {get;set;}="balanced";
    public double Brightness {get;set;}=1;
    public double Density {get;set;}=1;
    public bool Trail {get;set;}=true;
    public bool Lightning {get;set;}=true;
    public bool ReduceMotion {get;set;}
    public bool AutoReduce {get;set;}=true;
}
