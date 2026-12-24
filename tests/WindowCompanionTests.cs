using System.Drawing;
using System.IO;
using Xunit;
using TienLinh;

public class WindowCompanionTests
{
    [Theory]
    [InlineData("WINWORD", AppKind.Document)]
    [InlineData("Acrobat", AppKind.Document)]
    [InlineData("EXCEL", AppKind.Spreadsheet)]
    [InlineData("POWERPNT", AppKind.Presentation)]
    [InlineData("chrome", AppKind.Browser)]
    [InlineData("msedge", AppKind.Browser)]
    [InlineData("firefox", AppKind.Browser)]
    [InlineData("explorer", AppKind.Explorer)]
    [InlineData("notepad", AppKind.Other)]
    public void ClassifiesProcessesAccurately(string process, AppKind expected)
    {
        Assert.Equal(expected, WindowCompanion.ClassifyProcess(process));
    }

    [Fact]
    public void DocumentTopPerchAvoidsCaptionButtons()
    {
        var work = new Rectangle(0, 0, 1920, 1040);
        var win = new Rectangle(200, 260, 1000, 700);
        var spot = WindowCompanion.ComputeSafeSpot(win, work, 180, 210, AppKind.Document, isMaximized: false, preferSideFraction: 1.0);
        Assert.NotNull(spot);
        Assert.True(spot!.Value.IsEdgePerch);
        // Must stay left of top-right caption buttons [win.Right - 210, win.Right]
        Assert.True(spot.Value.X + 180 <= win.Right - 210 + 0.1);
    }

    [Fact]
    public void BrowserNeverCoversTopTabsOrAddressBar()
    {
        var work = new Rectangle(0, 0, 1920, 1040);
        var win = new Rectangle(120, 250, 1100, 720);
        var spot = WindowCompanion.ComputeSafeSpot(win, work, 180, 210, AppKind.Browser, isMaximized: false, preferSideFraction: 0.5);
        Assert.NotNull(spot);
        // Either beside the window horizontally or at bottom corner, never sitting on top of the tab bar
        bool onTopBar = spot!.Value.Y < win.Top && spot.Value.X + 180 > win.Left && spot.Value.X < win.Right;
        Assert.False(onTopBar);
    }

    [Fact]
    public void MaximizedAndMultiMonitorDpiStayWithinWorkArea()
    {
        var secondaryWork = new Rectangle(-1920, 0, 1920, 1040);
        var maxWin = new Rectangle(-1920, 0, 1920, 1040);
        foreach (double dpi in new[] { 1.0, 1.25, 1.5 })
        {
            double w = 180 * dpi, h = 210 * dpi;
            var spot = WindowCompanion.ComputeSafeSpot(maxWin, secondaryWork, w, h, AppKind.Spreadsheet, isMaximized: true, preferSideFraction: 0.8);
            Assert.NotNull(spot);
            Assert.False(spot!.Value.IsEdgePerch);
            Assert.InRange(spot.Value.X, secondaryWork.Left, secondaryWork.Right - w);
            Assert.InRange(spot.Value.Y, secondaryWork.Top, secondaryWork.Bottom - h);
        }

        Assert.Null(WindowCompanion.ComputeSafeSpot(maxWin, new Rectangle(0, 0, 100, 100), 180, 210, AppKind.Other, false));
    }

    [Fact]
    public void FocusModePrioritizesMeditationAndDialogueMatchesSpec()
    {
        Assert.Equal(Pose.Meditation, Pet.CompanionPoseFor(AppKind.Spreadsheet, focusActive: true));
        Assert.Equal(Pose.ReadBook, Pet.CompanionPoseFor(AppKind.Document, focusActive: false));
        Assert.Equal(Pose.WriteNotes, Pet.CompanionPoseFor(AppKind.Spreadsheet, focusActive: false));
        Assert.Equal(Pose.Thinking, Pet.CompanionPoseFor(AppKind.Presentation, focusActive: false));
        Assert.Equal(Pose.PeekWindow, Pet.CompanionPoseFor(AppKind.Explorer, focusActive: false, isTopEdge: true));
        Assert.NotEqual(Pose.PeekWindow, Pet.CompanionPoseFor(AppKind.Explorer, focusActive: false, isTopEdge: false));

        Assert.Equal("Đạo hữu đang làm việc à? Cố lên nhé! ♡", WindowCompanion.PickDialogue(AppKind.Document, 0));
        Assert.Equal("Đạo hữu đang làm việc à? Cố lên nhé! ♡", WindowCompanion.PickDialogue(AppKind.Spreadsheet, 0));
        Assert.Equal("Đạo hữu đang làm việc à? Cố lên nhé! ♡", WindowCompanion.PickDialogue(AppKind.Browser, 2));
    }

    [Fact]
    public void WindowInteractionOptionsPersistWithoutAffectingProgress()
    {
        string dbPath = Path.Combine(Path.GetTempPath(), $"tl-wi-{Guid.NewGuid():N}.db");
        try
        {
            using (var store = new Store(dbPath))
            {
                var p = new Progress { Total = 5000, Days = new() { ["2026-12-24"] = 5000 } };
                p.WindowInteraction.Level = InteractionLevel.Lively;
                p.WindowInteraction.AutoDialogue = false;
                store.Save(p);
            }
            using (var store = new Store(dbPath))
            {
                var loaded = store.Load();
                Assert.Equal(5000, loaded.Total);
                Assert.Equal(InteractionLevel.Lively, loaded.WindowInteraction.Level);
                Assert.False(loaded.WindowInteraction.AutoDialogue);
            }
        }
        finally
        {
            if (File.Exists(dbPath)) File.Delete(dbPath);
        }
    }

    [Fact]
    public void SpritePackLoadsAndResolvesThreeWindowInteractionPosesWithoutFallback()
    {
        var pack = SpritePack.Load(Assets.Shared.Root);
        Assert.Equal(31, pack.Count);

        foreach (var pose in new[] { Pose.ReadBook, Pose.WaveHello, Pose.PeekWindow })
        {
            var clip = pack.Resolve(pose, 0, 0);
            Assert.Equal(pose.ToString(), pack.KeyOf(clip));
            Assert.Equal(8, clip.Frames.Length);
            Assert.False(clip.FacesLeft);
            foreach (var f in clip.Frames)
            {
                Assert.Equal(720, f.Width);
                Assert.Equal(840, f.Height);
                Assert.Equal(360, f.AnchorX);
                Assert.Equal(736, f.AnchorY);
            }
        }
    }

    [Fact]
    public void ExplorerUsesTopEdgeOnlyWhenRoomExists()
    {
        var work = new Rectangle(0, 0, 1920, 1040);
        var explorerWithRoom = new Rectangle(200, 260, 900, 620);
        var spot = WindowCompanion.ComputeSafeSpot(explorerWithRoom, work, 180, 210, AppKind.Explorer, isMaximized: false, preferSideFraction: 0.3);
        Assert.NotNull(spot);
        Assert.True(spot!.Value.IsTopEdge);
        Assert.Equal(explorerWithRoom.Top - 210 * (736.0 / 840.0), spot.Value.Y, 1);

        var explorerNearTop = new Rectangle(200, 40, 900, 620);
        var sideSpot = WindowCompanion.ComputeSafeSpot(explorerNearTop, work, 180, 210, AppKind.Explorer, isMaximized: false, preferSideFraction: 0.3);
        Assert.NotNull(sideSpot);
        Assert.False(sideSpot!.Value.IsTopEdge);
    }
}
