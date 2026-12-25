using System.Globalization;
using System.Text;

namespace TienLinh;

public enum NoteFilterMode
{
    All,
    Pinned,
    WithImages,
    Today
}

public static class NotesHelper
{
    public static readonly TimeSpan DefaultAutoTimestampIdle = TimeSpan.FromMinutes(10);

    public static readonly string[] SupportedImageExtensions =
        [".png", ".jpg", ".jpeg", ".bmp", ".gif", ".webp"];

    public static string DefaultImagesDirectory =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "TienLinhAI", "note-images");

    public static bool IsSupportedImageExtension(string? pathOrExt)
    {
        if (string.IsNullOrWhiteSpace(pathOrExt)) return false;
        string ext = Path.GetExtension(pathOrExt).ToLowerInvariant();
        if (string.IsNullOrEmpty(ext) && pathOrExt.StartsWith('.'))
            ext = pathOrExt.ToLowerInvariant();
        return SupportedImageExtensions.Contains(ext);
    }

    public static string ResolveImagePath(string imagesDir, string fileName)
    {
        string safeName = Path.GetFileName(fileName);
        return Path.Combine(imagesDir, safeName);
    }

    public static void DeleteImageFile(string imagesDir, string fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName)) return;
        try
        {
            string full = ResolveImagePath(imagesDir, fileName);
            if (File.Exists(full)) File.Delete(full);
        }
        catch
        {
            // Ignore file-in-use or permission cleanup errors
        }
    }

    public static DateTime ParseIsoOrFallback(string? iso, DateTime fallback) =>
        DateTime.TryParse(iso, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var dt)
            ? dt
            : fallback;

    public static string FormatShortTimestamp(string? iso) =>
        DateTime.TryParse(iso, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var dt)
            ? dt.ToString("dd/MM HH:mm", CultureInfo.InvariantCulture)
            : "";

    public static string FormatFullTimestamp(string? iso) =>
        DateTime.TryParse(iso, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var dt)
            ? dt.ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture)
            : "";

    public static string FormatInlineTimestamp(DateTime now) =>
        $"[{now:HH:mm}] ";

    public static bool ShouldAutoInsertTimestamp(NoteItem note, DateTime now, TimeSpan? idleThreshold = null)
    {
        string content = note.Content ?? "";
        if (string.IsNullOrWhiteSpace(content))
            return true;

        string todayHeader = $"── {now:dd/MM/yyyy HH:mm} ──";
        string inlineTag = $"[{now:HH:mm}]";
        if (content.TrimEnd().EndsWith(todayHeader, StringComparison.Ordinal) ||
            content.TrimEnd().EndsWith(inlineTag, StringComparison.Ordinal))
            return false;

        var updated = ParseIsoOrFallback(note.UpdatedIso, now);
        var threshold = idleThreshold ?? DefaultAutoTimestampIdle;
        return updated.Date != now.Date || (now - updated) >= threshold;
    }

    public static string BuildAutoTimestampBlock(string existingContent, DateTime now)
    {
        if (string.IsNullOrWhiteSpace(existingContent))
            return FormatInlineTimestamp(now);

        string prefix = existingContent.EndsWith('\n') ? "" : "\n\n";
        return $"{prefix}── {now:dd/MM/yyyy HH:mm} ──\n";
    }

    public static (string NewContent, int NewCaretIndex) InsertTimestampAtCursor(string content, int caretIndex, DateTime now)
    {
        content ??= "";
        int pos = Math.Clamp(caretIndex, 0, content.Length);
        string stamp = FormatInlineTimestamp(now);
        bool needLeadingSpace = pos > 0 && !char.IsWhiteSpace(content[pos - 1]);
        string insert = (needLeadingSpace ? " " : "") + stamp;
        string updated = content.Insert(pos, insert);
        return (updated, pos + insert.Length);
    }

    public static string NormalizeForSearch(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return "";
        string decomposed = text.Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(decomposed.Length);
        foreach (char c in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark)
                continue;
            sb.Append(c == 'đ' ? 'd' : c);
        }
        return sb.ToString().Normalize(NormalizationForm.FormC);
    }

    public static IReadOnlyList<NoteItem> SearchNotes(
        IEnumerable<NoteItem> notes,
        string? query,
        NoteFilterMode filter,
        DateTime today)
    {
        IEnumerable<NoteItem> filtered = filter switch
        {
            NoteFilterMode.Pinned => notes.Where(n => n.Pinned),
            NoteFilterMode.WithImages => notes.Where(n => n.Images is { Count: > 0 }),
            NoteFilterMode.Today => notes.Where(n =>
                ParseIsoOrFallback(n.UpdatedIso, DateTime.MinValue).Date == today.Date ||
                ParseIsoOrFallback(n.CreatedIso, DateTime.MinValue).Date == today.Date),
            _ => notes
        };

        string normQuery = NormalizeForSearch(query);
        if (string.IsNullOrEmpty(normQuery))
        {
            return filtered
                .OrderByDescending(n => n.Pinned)
                .ThenByDescending(n => ParseIsoOrFallback(n.UpdatedIso, DateTime.MinValue))
                .ToList();
        }

        string[] terms = normQuery.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var scored = new List<(NoteItem Note, int Score, DateTime Updated)>();

        foreach (var note in filtered)
        {
            string normTitle = NormalizeForSearch(note.Title);
            string normContent = NormalizeForSearch(note.Content);
            string normCaptions = NormalizeForSearch(string.Join(" ", (note.Images ?? []).Select(i => i.Caption)));
            string dateText = NormalizeForSearch(
                $"{FormatFullTimestamp(note.CreatedIso)} {FormatFullTimestamp(note.UpdatedIso)} " +
                $"{ParseIsoOrFallback(note.UpdatedIso, DateTime.MinValue):yyyy-MM-dd}");

            bool allMatch = true;
            int score = 0;
            foreach (string term in terms)
            {
                bool inTitle = normTitle.Contains(term, StringComparison.Ordinal);
                bool inContent = normContent.Contains(term, StringComparison.Ordinal);
                bool inCaptions = normCaptions.Contains(term, StringComparison.Ordinal);
                bool inDate = dateText.Contains(term, StringComparison.Ordinal);

                if (!inTitle && !inContent && !inCaptions && !inDate)
                {
                    allMatch = false;
                    break;
                }

                if (inTitle) score += 10;
                if (inContent) score += 4;
                if (inCaptions) score += 3;
                if (inDate) score += 2;
            }

            if (allMatch)
            {
                scored.Add((note, score, ParseIsoOrFallback(note.UpdatedIso, DateTime.MinValue)));
            }
        }

        return scored
            .OrderByDescending(x => x.Score)
            .ThenByDescending(x => x.Note.Pinned)
            .ThenByDescending(x => x.Updated)
            .Select(x => x.Note)
            .ToList();
    }

    public static string BuildSnippet(NoteItem note, string? query, int maxLength = 88)
    {
        string raw = (note.Content ?? "").Replace("\r\n", " ").Replace('\n', ' ').Replace('\r', ' ').Trim();
        while (raw.Contains("  ", StringComparison.Ordinal))
            raw = raw.Replace("  ", " ", StringComparison.Ordinal);

        if (string.IsNullOrEmpty(raw))
        {
            int imgCount = note.Images?.Count ?? 0;
            return imgCount > 0 ? $"🖼 {imgCount} ảnh đính kèm" : "(Ghi chú trống)";
        }

        if (raw.Length <= maxLength)
            return raw;

        int matchIndex = -1;
        if (!string.IsNullOrWhiteSpace(query))
        {
            string firstTerm = query.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries)[0];
            matchIndex = raw.IndexOf(firstTerm, StringComparison.OrdinalIgnoreCase);
        }

        if (matchIndex <= maxLength / 2)
            return raw[..maxLength].TrimEnd() + "…";

        int start = Math.Max(0, matchIndex - maxLength / 3);
        int len = Math.Min(maxLength, raw.Length - start);
        string slice = raw.Substring(start, len).Trim();
        return (start > 0 ? "…" : "") + slice + (start + len < raw.Length ? "…" : "");
    }
}
