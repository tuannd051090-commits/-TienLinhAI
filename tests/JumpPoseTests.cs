using TienLinh;
using Xunit;

public class JumpPoseTests
{
    [Fact] public void LegsExtendAfterTakeoffAndLanding(){
        var pack=SpritePack.Load(Assets.Shared.Root,3);
        foreach(var pose in new[]{Pose.Jump,Pose.Landing}){
            var clip=pack.Resolve(pose,0,0);
            Assert.Equal(0,clip.Index(0));
            Assert.Equal(1,clip.Index(.08));
            Assert.Equal(2,clip.Index(.125));
            Assert.Equal(2,clip.Index(7));
            Assert.False(clip.Loop);
        }
    }
}
