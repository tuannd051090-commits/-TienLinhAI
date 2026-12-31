using System.IO;
using System.Security.Cryptography;
using System.Windows;
using System.Windows.Media.Imaging;
using TienLinh;
using Xunit;

public class SpellTests
{
    [Fact]
    public void SpellPackLoadsAndAvatarMatchesMeditationCast(){
        var pack=SpellPack.Load(Assets.Shared.Root);
        Assert.Equal(8,pack.Spells.Count);
        Assert.True(pack.PoseImages.ContainsKey("meditation-cast"));
        Assert.True(pack.PoseImages.ContainsKey("standing-cast"));
        Assert.True(pack.Images.ContainsKey("divine-avatar"));

        var spellsDir=Path.Combine(Assets.Shared.Root,"spells");
        byte[] castHash=SHA256.HashData(File.ReadAllBytes(Path.Combine(spellsDir,"poses","meditation-cast.png")));
        byte[] avatarHash=SHA256.HashData(File.ReadAllBytes(Path.Combine(spellsDir,"textures","divine-avatar.png")));
        Assert.Equal(castHash,avatarHash);

        var fx=pack.Spells["FaXiang"];
        Assert.Equal(7400,fx.DurationMs);
        Assert.Equal("meditation-cast",fx.Pose);
        Assert.Equal(3.2,fx.AvatarHeightH);
        Assert.Equal(2.3,fx.ReducedAvatarHeightH);
        Assert.Equal(0.65,fx.AvatarMaxOpacity);
        Assert.Equal(64,fx.DissolveParticles);
        Assert.Equal(new[]{360,736},fx.AvatarAnchor);
    }

    [Theory]
    [InlineData(SpellId.BingJing,2300,true)]
    [InlineData(SpellId.BingJing,2300,false)]
    [InlineData(SpellId.LiuHuo,2400,true)]
    [InlineData(SpellId.LiuHuo,2400,false)]
    [InlineData(SpellId.JinZhong,2600,true)]
    [InlineData(SpellId.JinZhong,2600,false)]
    [InlineData(SpellId.BeiDou,2450,true)]
    [InlineData(SpellId.BeiDou,2450,false)]
    [InlineData(SpellId.LianHua,2750,true)]
    [InlineData(SpellId.LianHua,2750,false)]
    [InlineData(SpellId.WanJian,2900,false)]
    [InlineData(SpellId.WanJian,2900,true)]
    [InlineData(SpellId.ZiXiao,2100,false)]
    [InlineData(SpellId.ZiXiao,2100,true)]
    [InlineData(SpellId.FaXiang,3000,false)]
    [InlineData(SpellId.FaXiang,6000,false)]
    [InlineData(SpellId.FaXiang,3000,true)]
    public void SpellEngineRendersAndClearsAtEnd(SpellId id,double ms,bool reduced){
        var pack=SpellPack.Load(Assets.Shared.Root);
        var engine=new SpellEngine();
        Assert.True(engine.Render(pack,id,ms,new Point(500,500),200,1,1,reduced,false));
        Assert.False(engine.Back.Bounds.IsEmpty);
        Assert.False(engine.Front.Bounds.IsEmpty);

        Assert.False(engine.Render(pack,id,ms,new Point(500,500),200,1,1,reduced,true));
        Assert.True(engine.Back.Bounds.IsEmpty);

        int dur=pack.Spells[id.ToString()].DurationMs;
        Assert.False(engine.Render(pack,id,dur,new Point(500,500),200,1,1,reduced,false));
        Assert.True(engine.Back.Bounds.IsEmpty);
    }

    [Fact]
    public void FireballsFollowStraightParallelPathsAcrossSevenLanes(){
        for(int lane=0;lane<7;lane++){
            double target=.48+.54*lane;
            var start=SpellEngine.FireballPosition(target,0);
            for(int step=1;step<=20;step++){
                var p=SpellEngine.FireballPosition(target,step/20d);
                Assert.Equal(target,p.X-p.Y,9);
                double t=step/20d;
                double expected=2.08*(.3*t+.7*t*t*t);
                Assert.Equal(expected,p.X-start.X,9);
                Assert.Equal(expected,p.Y-start.Y,9);
                if(step>1){
                    var prev=SpellEngine.FireballPosition(target,t-.05);
                    var before=SpellEngine.FireballPosition(target,t-.10);
                    Assert.True(p.X-prev.X>prev.X-before.X);
                }
            }
            Assert.Equal(new Point(target,0),SpellEngine.FireballPosition(target,1));
        }
    }

    [Fact]
    public void LiuHuoHasAllApprovedFrames(){
        var pack=SpellPack.Load(Assets.Shared.Root);
        for(int i=0;i<90;i++)Assert.True(pack.Images[$"liu-flight-{i}"].IsFrozen);
        for(int i=0;i<30;i++)Assert.True(pack.Images[$"liu-hit-{i}"].IsFrozen);
    }

    [Fact]
    public void BingJingV23LoadsAndFiresThreeStraightAcceleratingVolleys(){
        var pack=SpellPack.Load(Assets.Shared.Root);
        Assert.NotNull(pack.Ice23);
        Assert.Equal(new[]{1.84,2.86,3.88},BingJing23.WaveTimes);
        Assert.Equal(1840,SpellKeyframeTiming.Sample("BingJing",1840,4600).Release);
        for(int wave=0;wave<3;wave++){
            for(int lane=0;lane<5;lane++){
                double start=BingJing23.LaunchTime(wave,lane),flight=BingJing23.FlightTime(wave,lane);
                Assert.True(start+flight<5.4);
                if(wave<2)Assert.True(start+flight<BingJing23.LaunchTime(wave+1,0));
                var previous=BingJing23.Position(wave,lane,start);
                double before=0;
                for(int step=1;step<=36;step++){
                    var current=BingJing23.Position(wave,lane,start+flight*step/36);
                    Assert.Equal(previous.Y,current.Y,9);
                    Assert.True(current.X-previous.X>before);
                    before=current.X-previous.X;
                    previous=current;
                }
            }
        }
        Assert.Equal(BingJing23.DurationMs,pack.Spells["BingJing"].DurationMs);
        Assert.True(BingJing23.ChooseLeft(false,1500,220,216));
        Assert.False(BingJing23.ChooseLeft(true,220,1500,216));
        Assert.False(BingJing23.ChooseLeft(false,1500,1100,216));
        var engine=new SpellEngine();
        foreach(int direction in new[]{-1,1}){
            foreach(double ms in new[]{1780,2040,3060,4080,5100}){
                Assert.True(engine.Render(pack,SpellId.BingJing,ms,new Point(500,500),215,direction,1,false,false));
                Assert.False(engine.Back.Bounds.IsEmpty);
                Assert.False(engine.Front.Bounds.IsEmpty);
            }
        }
    }

    [Theory]
    [InlineData(1,false)]
    [InlineData(-1,false)]
    [InlineData(1,true)]
    public void ThreeAttackWavesRenderInBothLayers(int direction,bool reduced){
        var pack=SpellPack.Load(Assets.Shared.Root);
        var engine=new SpellEngine();
        var foot=new Point(750,600);
        Assert.Equal(SpellKeyframeTiming.SwordDurationMs,pack.Spells["WanJian"].DurationMs);
        Assert.Equal(SpellKeyframeTiming.ThunderDurationMs,pack.Spells["ZiXiao"].DurationMs);
        Assert.Equal(SpellKeyframeTiming.FireDurationMs,pack.Spells["LiuHuo"].DurationMs);
        for(int wave=0;wave<SpellKeyframeTiming.AttackWaveCount;wave++){
            foreach(var sample in new[]{
                (SpellId.WanJian,SpellKeyframeTiming.SwordWaveMs(wave)+360),
                (SpellId.ZiXiao,SpellKeyframeTiming.ThunderStrikeMs(wave)+150),
                (SpellId.LiuHuo,(int)SpellKeyframeTiming.FireLaunchMs(wave,0)+720)}){
                Assert.True(engine.Render(pack,sample.Item1,sample.Item2,foot,180,direction,1,reduced,false));
                Assert.False(engine.Back.Bounds.IsEmpty);
                Assert.False(engine.Front.Bounds.IsEmpty);
            }
        }
    }

    [Fact]
    public void SpellCooldownsCountDownIndependentlyForAllEightSpells(){
        var cooldowns=new SpellCooldowns();
        const long start=100000;
        const int duration=20000;
        foreach(var id in Enum.GetValues<SpellId>())Assert.True(cooldowns.IsReady(id,start));

        cooldowns.Begin(SpellId.BingJing,start,duration);
        Assert.Equal(20,cooldowns.RemainingSeconds(SpellId.BingJing,start));
        Assert.False(cooldowns.IsReady(SpellId.BingJing,start+5400));
        foreach(var id in Enum.GetValues<SpellId>().Where(id=>id!=SpellId.BingJing))
            Assert.True(cooldowns.IsReady(id,start+5400));

        cooldowns.Begin(SpellId.LiuHuo,start+5400,duration);
        Assert.Equal(14600,cooldowns.RemainingMs(SpellId.BingJing,start+5400));
        Assert.Equal(20000,cooldowns.RemainingMs(SpellId.LiuHuo,start+5400));
        Assert.Equal(1,cooldowns.RemainingSeconds(SpellId.BingJing,start+19999));
        Assert.True(cooldowns.IsReady(SpellId.BingJing,start+duration));
        Assert.False(cooldowns.IsReady(SpellId.LiuHuo,start+duration));
        Assert.True(cooldowns.IsReady(SpellId.LiuHuo,start+5400+duration));
    }

    [Fact]
    public void SpellPlaybackRetainsAllWavesAcrossAStalledRenderFrame(){
        var clock=new SpellPlaybackClock();
        const int duration=5400;
        long now=10000;
        clock.Start(now);
        Assert.Equal(16,clock.Advance(now+=16,duration));
        Assert.Equal(91,clock.Advance(now+=375,duration));
        Assert.Equal(91,clock.Advance(now-5,duration));
        var seen=new bool[3];
        while(clock.ElapsedMs<duration){
            long previous=clock.ElapsedMs;
            long elapsed=clock.Advance(now+=42,duration);
            Assert.InRange(elapsed-previous,0,SpellPlaybackClock.MaxFrameStepMs);
            for(int wave=0;wave<3;wave++){
                double launch=BingJing23.WaveTimes[wave]*1000;
                if(elapsed>=launch&&elapsed<launch+400)seen[wave]=true;
            }
        }
        Assert.All(seen,value=>Assert.True(value));
        Assert.Equal(duration,clock.ElapsedMs);
        Assert.True(now-10000>duration);
    }

    [Fact]
    public void FixedSpellViewportsContainAllEffectLayersInBothDirections(){
        var pack=SpellPack.Load(Assets.Shared.Root);
        var engine=new SpellEngine();
        var foot=new Point(700,500);
        foreach(var spell in Enum.GetValues<SpellId>()){
            foreach(int direction in new[]{-1,1}){
                foreach(bool reduced in new[]{false,true}){
                    const double height=120;
                    Assert.True(SpellViewport.TryGet(pack,spell,foot,height,direction,out var back,out var front));
                    int duration=pack.Spells[spell.ToString()].DurationMs;
                    for(int ms=0;ms<duration;ms+=60){
                        Assert.True(engine.Render(pack,spell,ms,foot,height,direction,1,reduced,false));
                        var b=engine.Back.Bounds;
                        var f=engine.Front.Bounds;
                        Assert.True(b.IsEmpty||back.Contains(b),$"{spell} back at {ms}: {b} outside {back}");
                        Assert.True(f.IsEmpty||front.Contains(f),$"{spell} front at {ms}: {f} outside {front}");
                    }
                }
            }
        }
    }

    [Theory]
    [InlineData(1)]
    [InlineData(-1)]
    public void SwordStreamsKeepAllNineTargetsOnScreenWhenForwardSpaceIsLimited(int direction){
        var pack=SpellPack.Load(Assets.Shared.Root);
        var sword=pack.Spells["WanJian"];
        const double height=216,forwardSpace=960;
        Point foot=new(960,500);
        double scale=SpellViewport.SwordRangeScale(forwardSpace,height);
        Assert.InRange(scale,.1,.99);
        Assert.Equal(1,SpellViewport.SwordRangeScale(1400,height));
        var targets=new HashSet<Point>();
        for(int stream=-1;stream<=1;stream++)
        for(int i=0;i<sword.SwordCount;i++){
            Point target=SpellEngine.SwordImpactTarget(i,stream,scale);
            Assert.True(target.X*height<forwardSpace);
            targets.Add(target);
            double release=SpellKeyframeTiming.SwordWaveMs(0)+(sword.SwordCount-1-i)*sword.ReleaseIntervalMs;
            var sample=SpellEngine.SampleSwordConvergence(i,sword.SwordCount,release+sword.ProjectileFlightMs-2,sword,0,stream,scale);
            Assert.NotNull(sample);
            var q=sample.Value;
            var tip=new Point(q.X+Math.Sin(q.Rot)*q.Size*.5,q.Y-Math.Cos(q.Rot)*q.Size*.5);
            Assert.True((tip-target).Length<.002);
        }
        Assert.Equal(9,targets.Count);
        Assert.True(SpellViewport.TryGet(pack,SpellId.WanJian,foot,height,direction,out var back,out var front,scale));
        var engine=new SpellEngine();
        for(int ms=0;ms<sword.DurationMs;ms+=60){
            Assert.True(engine.Render(pack,SpellId.WanJian,ms,foot,height,direction,1,false,false,scale));
            Assert.True(engine.Back.Bounds.IsEmpty||back.Contains(engine.Back.Bounds));
            Assert.True(engine.Front.Bounds.IsEmpty||front.Contains(engine.Front.Bounds));
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void PrimarySwordAndFireballCountsArePreservedInEveryWave(bool reduced){
        var pack=SpellPack.Load(Assets.Shared.Root);
        var engine=new SpellEngine();
        var fire=Assert.IsType<LiuHuo15Frames>(pack.Fire15);
        var flames=new HashSet<BitmapSource>(ReferenceEqualityComparer.Instance);
        for(int variant=0;variant<2;variant++)
            for(int frame=0;frame<LiuHuo15Frames.FlightCount;frame++)
                flames.Add(fire.FlightFrame(variant,frame));
        int Count(System.Windows.Media.Drawing drawing,Func<BitmapSource,bool> matches){
            if(drawing is System.Windows.Media.ImageDrawing image&&image.ImageSource is BitmapSource bitmap)
                return matches(bitmap)?1:0;
            if(drawing is System.Windows.Media.DrawingGroup group)
                return group.Children.Sum(child=>Count(child,matches));
            return 0;
        }
        for(int wave=0;wave<SpellKeyframeTiming.AttackWaveCount;wave++){
            Assert.True(engine.Render(pack,SpellId.WanJian,SpellKeyframeTiming.SwordWaveMs(wave)+620,new Point(700,500),216,1,1,reduced,false));
            var sword=pack.Spells["WanJian"];
            double timestamp=SpellKeyframeTiming.SwordWaveMs(wave)+620;
            int visible=0;
            var endpoints=new HashSet<Point>();
            for(int i=0;i<sword.SwordCount;i++)
            for(int stream=-1;stream<=1;stream++){
                if(SpellEngine.SampleSwordConvergence(i,sword.SwordCount,timestamp,sword,wave,stream) is { } sample&&sample.Alpha>(stream==0?.001:.003))visible++;
                double arrival=SpellKeyframeTiming.SwordWaveMs(wave)+(sword.SwordCount-1-i)*sword.ReleaseIntervalMs+sword.ProjectileFlightMs;
                var end=SpellEngine.SampleSwordConvergence(i,sword.SwordCount,arrival-2,sword,wave,stream);
                Assert.NotNull(end);
                var blade=end.Value;
                var tip=new Point(blade.X+Math.Sin(blade.Rot)*blade.Size*.5,blade.Y-Math.Cos(blade.Rot)*blade.Size*.5);
                var target=SpellEngine.SwordImpactTarget(i,stream);
                Assert.True((target-tip).Length<.002);
                endpoints.Add(target);
            }
            Assert.Equal(9,endpoints.Count);
            Assert.True(visible>sword.SwordCount);
            Assert.InRange(Count(engine.Back,b=>ReferenceEquals(b,pack.Images["immortal-sword"])),visible-1,visible+1);
            Assert.True(engine.Render(pack,SpellId.LiuHuo,SpellKeyframeTiming.FireLaunchMs(wave,0)+600,new Point(700,500),216,1,1,reduced,false));
            Assert.Equal(7,Count(engine.Back,flames.Contains));
        }
    }

    [Fact]
    public void SpellRealmMappingMatchesConfig(){
        var pack=SpellPack.Load(Assets.Shared.Root);
        Assert.True(pack.Defaults.AllowAutoCast);
        Assert.Equal("Luyện Khí",Stage.All[Pet.SpellRealm(SpellId.WanJian)].Name);
        Assert.Equal("Trúc Cơ",Stage.All[Pet.SpellRealm(SpellId.ZiXiao)].Name);
        Assert.Equal("Nguyên Anh",Stage.All[Pet.SpellRealm(SpellId.FaXiang)].Name);
    }
}
