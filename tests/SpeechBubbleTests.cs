using System.Windows;
using TienLinh;
using Xunit;

namespace Tests;

public sealed class SpeechBubbleTests
{
    static void RunSta(Action action)
    {
        Exception? error = null;
        var thread = new Thread(() =>
        {
            try { action(); }
            catch (Exception ex) { error = ex; }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        if (error != null) throw error;
    }

    [Fact]
    public void BubblePlacesDiagonallyInFrontWhenFacingRight() => RunSta(() =>
    {
        var bubble = new SpeechBubble();
        try
        {
            var pet = new Rect(400, 300, 200, 233);
            var work = new Rect(0, 0, 1920, 1040);
            bubble.ShowMessage("Đạo hữu đang làm việc à? Cố lên nhé! ♡", pet, facingRight: true, headTopRatio: 0.22, work, topmost: false);

            double petCenterX = pet.Left + pet.Width / 2;
            Assert.True(bubble.Left >= petCenterX - 10, $"Expected bubble.Left ({bubble.Left}) >= petCenterX - 10 ({petCenterX - 10})");
            Assert.True(bubble.Top < pet.Top + pet.Height * 0.35, $"Expected bubble.Top ({bubble.Top}) above mid-head");
            Assert.True(bubble.ActualWidth > 65 && bubble.ActualHeight > 38);
        }
        finally
        {
            bubble.Close();
        }
    });

    [Fact]
    public void BubblePlacesDiagonallyInFrontWhenFacingLeft() => RunSta(() =>
    {
        var bubble = new SpeechBubble();
        try
        {
            var pet = new Rect(800, 300, 200, 233);
            var work = new Rect(0, 0, 1920, 1040);
            bubble.ShowMessage("Đạo hữu đang làm việc à?", pet, facingRight: false, headTopRatio: 0.22, work, topmost: false);

            double petCenterX = pet.Left + pet.Width / 2;
            Assert.True(bubble.Left + bubble.ActualWidth <= petCenterX + 16,
                $"Expected bubble right ({bubble.Left + bubble.ActualWidth}) left of petCenterX ({petCenterX})");
        }
        finally
        {
            bubble.Close();
        }
    });

    [Fact]
    public void BubbleFlipsSideNearWorkAreaEdgeInsteadOfCoveringFace() => RunSta(() =>
    {
        var bubble = new SpeechBubble();
        try
        {
            var work = new Rect(0, 0, 1000, 800);
            var pet = new Rect(780, 300, 200, 233);
            bubble.ShowMessage("Đạo hữu đang làm việc à? Cố lên nhé! ♡", pet, facingRight: true, headTopRatio: 0.22, work, topmost: false);

            double petCenterX = pet.Left + pet.Width / 2;
            Assert.True(bubble.Left + bubble.ActualWidth <= petCenterX + 16,
                $"Expected bubble to flip left near right edge, got Left={bubble.Left}, Width={bubble.ActualWidth}");
        }
        finally
        {
            bubble.Close();
        }
    });
}
