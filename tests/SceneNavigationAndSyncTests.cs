using Xunit;

namespace TienLinh.Tests;

public sealed class SceneNavigationAndSyncTests
{
    static SceneDefinition LoadThanhVan()
    {
        var mgr = new SceneManager();
        mgr.Reload();
        return mgr.Find("thanh-van-tien-dao")!.Definition;
    }

    [Fact]
    public void Navigation_DetectsWalkableAndBlockedAreas()
    {
        var scene = LoadThanhVan();
        var nav = new SceneNavigationEngine();

        Assert.True(nav.IsPointInWalkableArea(scene, 0.50, 0.86));   // bottom walkway
        Assert.True(nav.IsPointInWalkableArea(scene, 0.11, 0.414));  // left pavilion
        Assert.True(nav.IsPointInWalkableArea(scene, 0.90, 0.34));   // upper right meditation terrace
        Assert.False(nav.IsPointInWalkableArea(scene, 0.18, 0.414)); // blocked book table
        Assert.False(nav.IsPointInWalkableArea(scene, 0.10, 0.20));  // sky / icon safe zone
        Assert.False(nav.IsPointInWalkableArea(scene, 0.50, 0.60));  // clouds / mid-air
    }

    [Fact]
    public void Navigation_ClampsOutOfBoundsToNearestWalkable()
    {
        var scene = LoadThanhVan();
        var nav = new SceneNavigationEngine();

        var clamped = nav.ClampToNearestWalkable(scene, 0.05, 0.10);
        Assert.InRange(clamped.X, 0.025, 0.99);
        Assert.InRange(clamped.Y, 0.326, 0.885);
    }

    [Fact]
    public void Navigation_PlansSwordFlightBetweenIslands()
    {
        var scene = LoadThanhVan();
        var nav = new SceneNavigationEngine();

        var nearPlan = nav.PlanMove(scene, 0.35, 0.86, 0.65, 0.86, allowFlight: true);
        Assert.False(nearPlan.RequiresFlight);

        var swordSpot = nav.FindRandomSpot(scene, SceneSpotKind.SwordMount, new Random(1));
        Assert.NotNull(swordSpot);
        var islandPlan = nav.PlanMove(scene, 0.50, 0.86, swordSpot!.X, swordSpot.Y, allowFlight: true, spot: swordSpot);
        Assert.True(islandPlan.RequiresFlight);
    }

    [Fact]
    public void Navigation_DetectsDragOutOfSceneAndScalesAcrossResolutions()
    {
        var scene = LoadThanhVan();
        var nav = new SceneNavigationEngine();

        Assert.True(nav.IsDraggedOutOfScene(scene, 0.05, 0.10));
        Assert.False(nav.IsDraggedOutOfScene(scene, 0.50, 0.86));

        var (x1080, y1080) = SceneNavigationEngine.ToScreenCoordinates(0.50, 0.75, 0, 0, 1920, 1080, 180, 210);
        var (x4k, y4k) = SceneNavigationEngine.ToScreenCoordinates(0.50, 0.75, 0, 0, 3840, 2160, 180, 210);
        Assert.True(x4k > x1080 * 1.8);
        Assert.True(y4k > y1080 * 1.8);

        var (nx, ny) = SceneNavigationEngine.ToNormalizedCoordinates(x4k, y4k, 0, 0, 3840, 2160, 180, 210);
        Assert.InRange(nx, 0.49, 0.51);
        Assert.InRange(ny, 0.74, 0.76);
    }

    [Fact]
    public void SyncEngine_PublishesEventsAndProducesPackets()
    {
        var bus = new SceneEventBus();
        var actions = new List<CharacterActionEvent>();
        var spells = new List<SpellCastEvent>();
        using var sub1 = bus.Subscribe<CharacterActionEvent>(e => actions.Add(e));
        using var sub2 = bus.Subscribe<SpellCastEvent>(e => spells.Add(e));

        var sync = new SceneSyncEngine(bus);
        var s1 = sync.Update(1000, "Meditation", 800, 600, 0.5, 0.75, 0, 0, false, 1, 1920, 1080, 0, null, 0, 1.0, false);
        var s2 = sync.Update(1050, "SummonSword", 850, 580, 0.52, 0.72, 100, -40, false, 1, 1920, 1080, 0, "WanJian", 1050, 3.0, false);

        Assert.Equal(2, actions.Count);
        Assert.Single(spells);
        Assert.Equal("WanJian", spells[0].SpellId);
        Assert.Equal(1.0, s2.AuraIntensity);
        Assert.Equal("#9ce8ff", s2.AuraColor);

        var packet = SceneSyncEngine.ToPacket(s2);
        Assert.Equal(1050, packet.TimestampMs);
        Assert.Equal("WanJian", packet.ActiveSpell);
        Assert.True(s1.AuraIntensity < s2.AuraIntensity);
    }

    [Fact]
    public void Navigation_SamplesInsideFlyAndActivityZonePolygons()
    {
        var scene = new SceneDefinition
        {
            Id = "zone-test",
            Name = "Zone Test",
            FlightRoutes =
            [
                new ScenePath
                {
                    Id = "fly",
                    IsFlightRoute = true,
                    Points = [new(0.1, 0.1), new(0.9, 0.1), new(0.9, 0.5), new(0.1, 0.5)]
                }
            ],
            ActivityZones =
            [
                new SceneZonePolygon
                {
                    Id = "meditate-zone",
                    Kind = SceneSpotKind.Meditate,
                    Points = [new(0.4, 0.6), new(0.6, 0.6), new(0.6, 0.8), new(0.4, 0.8)]
                }
            ]
        };

        var nav = new SceneNavigationEngine();
        var rng = new Random(42);
        var fp = nav.FindRandomFlightPoint(scene, rng);
        Assert.NotNull(fp);
        Assert.True(SceneNavigationEngine.PointInPolygon(fp!.X, fp.Y, scene.FlightRoutes[0].Points));

        var mp = nav.FindRandomPointInActivityZone(scene, SceneSpotKind.Meditate, rng);
        Assert.NotNull(mp);
        Assert.True(SceneNavigationEngine.PointInPolygon(mp!.X, mp.Y, scene.ActivityZones[0].Points));
    }

    [Theory]
    [InlineData("lien-hoa-linh-tri", 0.50, 0.775, 0.182, 0.632, 0.790)]
    [InlineData("thanh-van-tien-dao", 0.50, 0.848, 0.180, 0.414, 0.865)]
    [InlineData("truc-lam-tinh-vien", 0.50, 0.806, 0.217, 0.593, 0.822)]
    [InlineData("nguyet-cung-tien-canh", 0.50, 0.756, 0.180, 0.550, 0.772)]
    [InlineData("thien-kiep-linh-son", 0.50, 0.766, 0.145, 0.660, 0.782)]
    public void Navigation_AllFiveScenes_EnforceWalkwayBlockedAndFlight(
        string sceneId,
        double walkX,
        double walkY,
        double blockedX,
        double blockedY,
        double walkwayMaxY)
    {
        var mgr = new SceneManager();
        mgr.Reload();
        var scene = mgr.Find(sceneId)!.Definition;
        var nav = new SceneNavigationEngine();

        Assert.True(nav.IsPointInWalkableArea(scene, walkX, walkY));
        Assert.False(nav.IsPointInWalkableArea(scene, blockedX, blockedY));
        Assert.False(nav.IsPointInWalkableArea(scene, 0.50, 0.93)); // below walkway / outer curb
        Assert.False(nav.IsPointInWalkableArea(scene, 0.10, 0.15)); // sky / icon safe zone

        var clamped = nav.ClampToNearestWalkable(scene, 0.50, 0.93);
        Assert.InRange(clamped.Y, 0.20, walkwayMaxY + 0.001);

        var walkPlan = nav.PlanMove(scene, 0.30, walkY, 0.70, walkY, allowFlight: true);
        Assert.False(walkPlan.RequiresFlight);

        var swordSpot = nav.FindRandomSpot(scene, SceneSpotKind.SwordMount, new Random(1));
        Assert.NotNull(swordSpot);
        var flightPlan = nav.PlanMove(scene, walkX, walkY, swordSpot!.X, swordSpot.Y, allowFlight: true, spot: swordSpot);
        Assert.True(flightPlan.RequiresFlight);
    }
}
