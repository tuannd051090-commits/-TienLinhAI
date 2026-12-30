#if NET10_0_OR_GREATER
namespace TienLinh;

// Each spell has its own monotonic-clock deadline.
internal sealed class SpellCooldowns
{
    readonly Dictionary<SpellId,long> readyAt=new();

    internal void Begin(SpellId spell,long now,int cooldownMs)
    {
        readyAt[spell]=now+Math.Max(0,cooldownMs);
    }

    internal long RemainingMs(SpellId spell,long now)=>
        readyAt.TryGetValue(spell,out long deadline)?Math.Max(0,deadline-now):0;

    internal bool IsReady(SpellId spell,long now)=>RemainingMs(spell,now)==0;

    internal long RemainingSeconds(SpellId spell,long now)=>(RemainingMs(spell,now)+999)/1000;
}
#endif
