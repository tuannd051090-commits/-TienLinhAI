using TienLinh;
using Xunit;
using System.Windows;
public class RealmEffectTests
{
    [Fact] public void EachMilestoneHasItsOwnEffect(){
        var pack=VfxPack.Load(Assets.Shared.Root);
        var themes=new HashSet<RealmEffects.Theme>();
        for(int i=1;i<Stage.All.Length;i++){
            long threshold=Stage.All[i].Hours*3600000L;
            Assert.Equal(i-1,Stage.At(threshold-1).Index);
            Assert.Equal(i,Stage.At(threshold).Index);
            if(i==1){Assert.Null(RealmEffects.For(i));continue;}
            var theme=RealmEffects.For(i)!;
            Assert.NotNull(theme);
            Assert.True(themes.Add(theme));
            Assert.True(pack.Images.ContainsKey(theme.Crest)&&pack.Images.ContainsKey(theme.Satellite));
            var fx=new VfxEngine();
            foreach(int t in new[]{0,2000,4000,6000,8000}){
                fx.Update(pack,Pose.Breakthrough,t,new(new Point(0,200),200,1),new(),realm:i);
                Assert.Equal(t==0||t==8000,fx.Back.Bounds.IsEmpty);
            }
        }
    }
}
