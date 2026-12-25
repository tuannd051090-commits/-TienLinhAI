using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using TienLinh;
using Xunit;

namespace TienLinh.Tests;

public class NotesTests
{
    [Fact]
    public void InsertTimestampAtCursor_AddsLeadingSpaceWhenNeeded_AndMovesCaret()
    {
        var now = new DateTime(2026, 12, 25, 10, 53, 0);
        var (text1, caret1) = NotesHelper.InsertTimestampAtCursor("Ghi chú", 7, now);
        Assert.Equal("Ghi chú [10:53] ", text1);
        Assert.Equal(text1.Length, caret1);

        var (text2, caret2) = NotesHelper.InsertTimestampAtCursor("", 0, now);
        Assert.Equal("[10:53] ", text2);
        Assert.Equal(8, caret2);
    }

    [Fact]
    public void ShouldAutoInsertTimestamp_DetectsIdleAndNewDay_AndAvoidsDoubleStamp()
    {
        var now = new DateTime(2026, 12, 25, 11, 0, 0);

        var emptyNote = new NoteItem { Content = "", UpdatedIso = now.ToString("o") };
        Assert.True(NotesHelper.ShouldAutoInsertTimestamp(emptyNote, now));
        Assert.Equal("[11:00] ", NotesHelper.BuildAutoTimestampBlock(emptyNote.Content, now));

        var recentNote = new NoteItem { Content = "Đang viết", UpdatedIso = now.AddMinutes(-3).ToString("o") };
        Assert.False(NotesHelper.ShouldAutoInsertTimestamp(recentNote, now));

        var idleNote = new NoteItem { Content = "Đang viết", UpdatedIso = now.AddMinutes(-15).ToString("o") };
        Assert.True(NotesHelper.ShouldAutoInsertTimestamp(idleNote, now));
        Assert.Equal("\n\n── 25/12/2026 11:00 ──\n", NotesHelper.BuildAutoTimestampBlock(idleNote.Content, now));

        var alreadyStamped = new NoteItem { Content = "Cũ\n\n── 25/12/2026 11:00 ──\n", UpdatedIso = now.AddHours(-2).ToString("o") };
        Assert.False(NotesHelper.ShouldAutoInsertTimestamp(alreadyStamped, now));
    }

    [Fact]
    public void SearchNotes_SupportsVietnameseDiacriticInsensitive_Dates_Captions_AndFilters()
    {
        var today = new DateTime(2026, 12, 25, 10, 0, 0);
        var yesterday = today.AddDays(-1);

        var n1 = new NoteItem
        {
            Title = "Ý tưởng đồ án",
            Content = "Hoàn thành giao diện ghi chú",
            Pinned = true,
            CreatedIso = yesterday.ToString("o"),
            UpdatedIso = today.ToString("o"),
            Images = [new NoteImageItem { FileName = "a.png", Caption = "Sơ đồ kiến trúc", AddedIso = today.ToString("o") }]
        };
        var n2 = new NoteItem
        {
            Title = "Mua sắm",
            Content = "Mua trái cây và trà sen",
            Pinned = false,
            CreatedIso = yesterday.ToString("o"),
            UpdatedIso = yesterday.ToString("o")
        };

        var notes = new[] { n1, n2 };

        // Diacritic-insensitive search
        var r1 = NotesHelper.SearchNotes(notes, "y tuong do an", NoteFilterMode.All, today);
        Assert.Single(r1);
        Assert.Equal(n1.Id, r1[0].Id);

        // Search by image caption
        var r2 = NotesHelper.SearchNotes(notes, "kien truc", NoteFilterMode.All, today);
        Assert.Single(r2);
        Assert.Equal(n1.Id, r2[0].Id);

        // Search by date (n1 was created 24/12 and updated 25/12 so it matches Today filter too)
        var r3 = NotesHelper.SearchNotes(notes, "24/12/2026", NoteFilterMode.Today, today);
        Assert.Single(r3);
        var r4 = NotesHelper.SearchNotes(notes, "24/12/2026", NoteFilterMode.All, today);
        Assert.Equal(2, r4.Count);
        Assert.DoesNotContain(n2, NotesHelper.SearchNotes(notes, "25/12/2026", NoteFilterMode.All, today));

        // Filter modes
        Assert.Single(NotesHelper.SearchNotes(notes, "", NoteFilterMode.Pinned, today));
        Assert.Single(NotesHelper.SearchNotes(notes, "", NoteFilterMode.WithImages, today));
        Assert.Single(NotesHelper.SearchNotes(notes, "", NoteFilterMode.Today, today));
    }

    [Fact]
    public void Store_SaveAndLoadProductivity_PreservesNoteImagesAndAutoTimestampSetting()
    {
        string dir = Path.Combine(Path.GetTempPath(), "tienlinh-notes-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            using var store = new Store(Path.Combine(dir, "pet.db"));
            var data = store.LoadProductivity(new DateTime(2026, 12, 25));
            data.AutoTimestampNotes = false;
            data.Notes[0].Images.Add(new NoteImageItem
            {
                FileName = "sample.png",
                Caption = "Ảnh chụp màn hình",
                AddedIso = "2026-12-25T10:30:00.0000000+07:00"
            });

            store.SaveProductivity(data);
            var loaded = store.LoadProductivity(new DateTime(2026, 12, 25));

            Assert.False(loaded.AutoTimestampNotes);
            Assert.Single(loaded.Notes[0].Images);
            Assert.Equal("sample.png", loaded.Notes[0].Images[0].FileName);
            Assert.Equal("Ảnh chụp màn hình", loaded.Notes[0].Images[0].Caption);
        }
        finally
        {
            Directory.Delete(dir, true);
        }
    }

    [Fact]
    public void NotesWindow_AttachesImage_AndAppliesAutoTimestamp_OnStaThread()
    {
        Exception? threadEx = null;
        string tempDir = Path.Combine(Path.GetTempPath(), "tienlinh-noteimg-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempDir);

        try
        {
            var t = new Thread(() =>
            {
                try
                {
                    var oldUpdated = DateTime.Now.AddHours(-2);
                    var data = ProductivityData.CreateDefault(DateTime.Today);
                    data.Notes[0].Content = "Nội dung trước đó";
                    data.Notes[0].UpdatedIso = oldUpdated.ToString("o");

                    string srcPng = Path.Combine(tempDir, "test-source.png");
                    var bmp = BitmapSource.Create(8, 8, 96, 96, PixelFormats.Pbgra32, null, new byte[8 * 8 * 4], 8 * 4);
                    var enc = new PngBitmapEncoder();
                    enc.Frames.Add(BitmapFrame.Create(bmp));
                    using (var fs = File.Create(srcPng)) enc.Save(fs);

                    string imgStore = Path.Combine(tempDir, "store");
                    var win = new NotesWindow(data, () => { }, imgStore);
                    win.Show();
                    win.UpdateLayout();

                    Assert.True(win.TryApplyAutoTimestamp(DateTime.Now));
                    Assert.Contains("── ", data.Notes[0].Content);

                    Assert.True(win.AttachImageFile(srcPng));
                    Assert.Single(data.Notes[0].Images);
                    string savedImg = NotesHelper.ResolveImagePath(imgStore, data.Notes[0].Images[0].FileName);
                    Assert.True(File.Exists(savedImg));

                    win.Hide();
                }
                catch (Exception ex)
                {
                    threadEx = ex;
                }
            });
            t.SetApartmentState(ApartmentState.STA);
            t.Start();
            t.Join();
            Assert.Null(threadEx);
        }
        finally
        {
            Directory.Delete(tempDir, true);
        }
    }
}
