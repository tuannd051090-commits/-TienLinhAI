global using System;
global using System.IO;
global using System.Linq;
global using System.Collections.Generic;
global using System.Threading;
global using System.Threading.Tasks;
namespace System.Runtime.CompilerServices { public class IsExternalInit{} }
namespace System.Text.Json {
    public static class JsonSerializer{
        public static string Serialize(object value)=>new System.Web.Script.Serialization.JavaScriptSerializer().Serialize(value);
        public static T Deserialize<T>(string value)=>new System.Web.Script.Serialization.JavaScriptSerializer().Deserialize<T>(value);
        public static T Deserialize<T>(Stream stream){using var reader=new StreamReader(stream);return Deserialize<T>(reader.ReadToEnd());}
    }
}
namespace TienLinh {
    static class Compat{
        public static long GetValueOrDefault(this Dictionary<string,long> d,string key)=>d.TryGetValue(key,out long t)?t:0;
        public static double Clamp(double d,double min,double max)=>Math.Max(min,Math.Min(max,d));
        [System.Runtime.InteropServices.DllImport("kernel32")] public static extern long GetTickCount64();
    }
}
