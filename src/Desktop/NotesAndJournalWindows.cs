#if NET10_0_OR_GREATER
using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;

namespace TienLinh;

internal sealed class NotesWindow : Window
{
    readonly TextBox searchBox = new() { FontSize = 13, Padding = new Thickness(10, 6, 28, 6) };
    readonly TextBlock searchPlaceholder = new()
    {
        Text = "🔍 Tìm ghi chú, nội dung, ngày...",
        Foreground = ImmortalUi.MutedText,
        Opacity = 0.65,
        FontSize = 12.5,
        Margin = new Thickness(12, 0, 28, 0),
        VerticalAlignment = VerticalAlignment.Center,
        IsHitTestVisible = false
    };
    readonly Button clearSearchBtn = new()
    {
        Content = "✕",
        Width = 22,
        Height = 22,
        FontSize = 11,
        Foreground = ImmortalUi.MutedText,
        Background = Brushes.Transparent,
        BorderThickness = new Thickness(0),
        Cursor = Cursors.Hand,
        HorizontalAlignment = HorizontalAlignment.Right,
        VerticalAlignment = VerticalAlignment.Center,
        Margin = new Thickness(0, 0, 5, 0),
        Visibility = Visibility.Collapsed,
        ToolTip = "Xóa tìm kiếm"
    };
    readonly Button lookupToggleBtn;
    readonly ComboBox notePicker = new();
    readonly TextBox titleBox = new() { FontSize = 14, FontWeight = FontWeights.SemiBold };
    readonly Button pinBtn = new()
    {
        Content = "📌",
        Width = 34,
        Height = 34,
        Background = Brushes.Transparent,
        BorderThickness = new Thickness(1),
        BorderBrush = ImmortalUi.SubtleBorder,
        Foreground = ImmortalUi.GoldText,
        Cursor = Cursors.Hand,
        ToolTip = "Ghim / bỏ ghim ghi chú"
    };
    readonly TextBlock metaText = new()
    {
        FontSize = 11,
        Foreground = ImmortalUi.MutedText,
        Opacity = 0.85,
        Margin = new Thickness(2, 3, 0, 6)
    };
    readonly Button autoTimeBtn;
    readonly TextBox editor = new()
    {
        AcceptsReturn = true,
        TextWrapping = TextWrapping.Wrap,
        VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
        FontSize = 13.5,
        VerticalContentAlignment = VerticalAlignment.Top,
        AllowDrop = true
    };
    readonly Border imageStripBorder = new()
    {
        Background = ImmortalUi.OutlineBg,
        BorderBrush = ImmortalUi.SubtleBorder,
        BorderThickness = new Thickness(1),
        CornerRadius = new CornerRadius(10),
        Padding = new Thickness(6),
        Margin = new Thickness(0, 8, 0, 0),
        Visibility = Visibility.Collapsed
    };
    readonly StackPanel imageStripPanel = new() { Orientation = Orientation.Horizontal };
    readonly DockPanel editorView = new();
    readonly DockPanel lookupView = new() { Visibility = Visibility.Collapsed };
    readonly StackPanel lookupResultsPanel = new();
    readonly TextBlock lookupCountText = new()
    {
        FontSize = 11.5,
        Foreground = ImmortalUi.MutedText,
        VerticalAlignment = VerticalAlignment.Center
    };
    readonly Dictionary<NoteFilterMode, Button> filterButtons = [];
    readonly TextBlock statusText = new()
    {
        Text = "Đã lưu cục bộ",
        FontSize = 11.5,
        Foreground = ImmortalUi.MutedText,
        Margin = new Thickness(0, 6, 0, 0)
    };

    readonly ProductivityData data;
    readonly Action save;
    readonly string imagesDir;
    readonly HashSet<string> autoStampedNoteIds = [];
    NoteFilterMode activeFilter = NoteFilterMode.All;
    bool isLookupOpen;
    bool suppressEvents;

    public event Action? NoteTyping;
    public event Action? NoteSaved;
    public event Action<string>? NoteSaveFailed;

    public NotesWindow(ProductivityData data, Action save, string? imagesDir = null)
    {
        this.data = data;
        this.save = save;
        this.imagesDir = string.IsNullOrWhiteSpace(imagesDir) ? NotesHelper.DefaultImagesDirectory : imagesDir;
        data.EnsureNotesMigrated();

        Width = 430;
        Height = 600;
        MinWidth = 340;
        AllowDrop = true;
        ImmortalUi.CreateCard(this, "Ghi chú", out var body, panelKey: "notes");

        var dock = new DockPanel { Height = 477 };

        // Top search & quick create bar
        var topBar = new Grid { Margin = new Thickness(0, 0, 0, 8) };
        topBar.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        topBar.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(6) });
        topBar.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        topBar.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(6) });
        topBar.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var searchWrap = new Grid();
        AutomationProperties.SetName(searchBox, "Tìm kiếm ghi chú");
        searchBox.TextChanged += (_, _) =>
        {
            bool hasText = !string.IsNullOrEmpty(searchBox.Text);
            searchPlaceholder.Visibility = hasText ? Visibility.Collapsed : Visibility.Visible;
            clearSearchBtn.Visibility = hasText ? Visibility.Visible : Visibility.Collapsed;
            if (hasText && !isLookupOpen) SetLookupMode(true);
            else if (isLookupOpen) RenderLookupResults();
        };
        clearSearchBtn.Click += (_, _) =>
        {
            searchBox.Text = "";
            SetLookupMode(false);
        };
        searchWrap.Children.Add(searchBox);
        searchWrap.Children.Add(searchPlaceholder);
        searchWrap.Children.Add(clearSearchBtn);

        lookupToggleBtn = ImmortalUi.PillButton("📋 Tra cứu", false, (_, _) => SetLookupMode(!isLookupOpen), 11);
        lookupToggleBtn.MinHeight = 34;
        lookupToggleBtn.Padding = new Thickness(10, 4, 10, 4);
        lookupToggleBtn.ToolTip = "Mở danh sách tra cứu ghi chú (Ctrl+F)";

        var newBtn = ImmortalUi.PillButton("+ Mới", false, (_, _) => CreateNewNote(), 11);
        newBtn.MinHeight = 34;
        newBtn.Padding = new Thickness(10, 4, 10, 4);
        newBtn.ToolTip = "Tạo ghi chú mới kèm mốc thời gian (Ctrl+N)";

        Grid.SetColumn(lookupToggleBtn, 2);
        Grid.SetColumn(newBtn, 4);
        topBar.Children.Add(searchWrap);
        topBar.Children.Add(lookupToggleBtn);
        topBar.Children.Add(newBtn);
        DockPanel.SetDock(topBar, Dock.Top);
        dock.Children.Add(topBar);

        // Footer (shared across editor & lookup)
        var footer = new StackPanel { Margin = new Thickness(0, 4, 0, 2) };
        footer.Children.Add(statusText);
        footer.Children.Add(ImmortalUi.LotusDivider());
        var saveBtn = ImmortalUi.PillButton("💾  Lưu ghi chú", true, (_, _) =>
        {
            try
            {
                CommitCurrentToModel(updateTimestamp: true);
                save();
                RefreshPicker();
                UpdateMetaText();
                statusText.Text = $"Đã lưu lúc {DateTime.Now:HH:mm:ss}";
                NoteSaved?.Invoke();
            }
            catch (Exception ex)
            {
                statusText.Text = "Lỗi lưu ghi chú";
                NoteSaveFailed?.Invoke(ex.Message);
            }
        }, 22);
        saveBtn.Width = 220;
        saveBtn.Height = 42;
        saveBtn.FontSize = 14.5;
        saveBtn.HorizontalAlignment = HorizontalAlignment.Center;
        saveBtn.Margin = new Thickness(0, 4, 0, 0);
        footer.Children.Add(saveBtn);
        DockPanel.SetDock(footer, Dock.Bottom);
        dock.Children.Add(footer);

        // Build Editor View
        var nav = new Grid { Margin = new Thickness(0, 0, 0, 8) };
        nav.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        nav.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(6) });
        nav.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        nav.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(6) });
        nav.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        notePicker.SelectionChanged += (_, _) =>
        {
            if (suppressEvents || notePicker.SelectedValue is not string id) return;
            CommitCurrentToModel(updateTimestamp: false);
            data.SelectedNoteId = id;
            save();
            LoadSelectedNote();
        };

        pinBtn.Resources.Add(typeof(Border), new Style(typeof(Border))
        {
            Setters = { new Setter(Border.CornerRadiusProperty, new CornerRadius(10)) }
        });
        pinBtn.Click += (_, _) =>
        {
            var cur = CurrentNote();
            if (cur == null) return;
            cur.Pinned = !cur.Pinned;
            CommitCurrentToModel(updateTimestamp: true);
            save();
            RefreshPicker();
            UpdatePinVisual(cur.Pinned);
        };

        var delBtn = ImmortalUi.PillButton("✕", false, (_, _) => DeleteCurrentNote(), 11);
        delBtn.MinHeight = 34;
        delBtn.Padding = new Thickness(10, 4, 10, 4);
        delBtn.ToolTip = "Xóa ghi chú hiện tại";

        Grid.SetColumn(pinBtn, 2);
        Grid.SetColumn(delBtn, 4);
        nav.Children.Add(notePicker);
        nav.Children.Add(pinBtn);
        nav.Children.Add(delBtn);
        DockPanel.SetDock(nav, Dock.Top);
        editorView.Children.Add(nav);

        // Title + Metadata timestamp row
        var titlePanel = new StackPanel { Margin = new Thickness(0, 0, 0, 4) };
        AutomationProperties.SetName(titleBox, "Tiêu đề ghi chú");
        titlePanel.Children.Add(titleBox);
        titlePanel.Children.Add(metaText);
        DockPanel.SetDock(titlePanel, Dock.Top);
        editorView.Children.Add(titlePanel);

        // Compact action toolbar: +Giờ | Tự động | +Ảnh
        var toolbar = new WrapPanel { Margin = new Thickness(0, 0, 0, 8) };
        var insertTimeBtn = ImmortalUi.PillButton("🕒 +Giờ", false, (_, _) => InsertTimestampNow(), 10);
        insertTimeBtn.MinHeight = 28;
        insertTimeBtn.FontSize = 12;
        insertTimeBtn.Padding = new Thickness(10, 3, 10, 3);
        insertTimeBtn.Margin = new Thickness(0, 0, 6, 0);
        insertTimeBtn.ToolTip = "Chèn mốc thời gian [HH:mm] tại vị trí con trỏ (Ctrl+T)";

        autoTimeBtn = ImmortalUi.PillButton("", false, (_, _) =>
        {
            data.AutoTimestampNotes = !data.AutoTimestampNotes;
            UpdateAutoTimeButtonVisual();
            save();
            statusText.Text = data.AutoTimestampNotes
                ? "Đã bật tự động thêm mốc thời gian"
                : "Đã tắt tự động thêm mốc thời gian";
        }, 10);
        autoTimeBtn.MinHeight = 28;
        autoTimeBtn.FontSize = 12;
        autoTimeBtn.Padding = new Thickness(10, 3, 10, 3);
        autoTimeBtn.Margin = new Thickness(0, 0, 6, 0);
        autoTimeBtn.ToolTip = "Tự động thêm mốc thời gian khi tạo mới hoặc ghi tiếp sau 10 phút";
        UpdateAutoTimeButtonVisual();

        var addImgBtn = ImmortalUi.PillButton("🖼 +Ảnh", false, (_, _) => PickAndAttachImages(), 10);
        addImgBtn.MinHeight = 28;
        addImgBtn.FontSize = 12;
        addImgBtn.Padding = new Thickness(10, 3, 10, 3);
        addImgBtn.ToolTip = "Chèn ảnh từ máy (hoặc dán Ctrl+V / kéo thả ảnh vào ghi chú)";

        toolbar.Children.Add(insertTimeBtn);
        toolbar.Children.Add(autoTimeBtn);
        toolbar.Children.Add(addImgBtn);
        DockPanel.SetDock(toolbar, Dock.Top);
        editorView.Children.Add(toolbar);

        // Image strip (bottom of editor view)
        var imageScroller = new ScrollViewer
        {
            HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
            VerticalScrollBarVisibility = ScrollBarVisibility.Disabled,
            Content = imageStripPanel
        };
        imageStripBorder.Child = imageScroller;
        DockPanel.SetDock(imageStripBorder, Dock.Bottom);
        editorView.Children.Add(imageStripBorder);

        // Editor
        AutomationProperties.SetName(editor, "Nội dung ghi chú");
        editor.GotKeyboardFocus += (_, _) => TryApplyAutoTimestamp(DateTime.Now);
        editorView.Children.Add(editor);

        // Build Lookup View
        var filterRow = new DockPanel { Margin = new Thickness(0, 0, 0, 8) };
        DockPanel.SetDock(lookupCountText, Dock.Right);
        filterRow.Children.Add(lookupCountText);

        var pills = new WrapPanel();
        void AddFilterPill(NoteFilterMode mode, string label)
        {
            var btn = ImmortalUi.PillButton(label, false, (_, _) =>
            {
                activeFilter = mode;
                UpdateFilterButtonVisuals();
                RenderLookupResults();
            }, 10);
            btn.MinHeight = 27;
            btn.FontSize = 11.5;
            btn.Padding = new Thickness(9, 2, 9, 2);
            btn.Margin = new Thickness(0, 0, 5, 0);
            filterButtons[mode] = btn;
            pills.Children.Add(btn);
        }
        AddFilterPill(NoteFilterMode.All, "Tất cả");
        AddFilterPill(NoteFilterMode.Pinned, "📌 Ghim");
        AddFilterPill(NoteFilterMode.WithImages, "🖼 Có ảnh");
        AddFilterPill(NoteFilterMode.Today, "📅 Hôm nay");
        filterRow.Children.Add(pills);
        DockPanel.SetDock(filterRow, Dock.Top);
        lookupView.Children.Add(filterRow);

        var lookupScroller = new ScrollViewer
        {
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            Content = lookupResultsPanel
        };
        lookupView.Children.Add(lookupScroller);

        // Host both views in center container
        var centerHost = new Grid();
        centerHost.Children.Add(editorView);
        centerHost.Children.Add(lookupView);
        dock.Children.Add(centerHost);
        body.Children.Add(dock);

        // Wire events, shortcuts, paste & drag-drop
        titleBox.TextChanged += (_, _) => OnEdited();
        editor.TextChanged += (_, _) => OnEdited();
        PreviewKeyDown += OnWindowPreviewKeyDown;
        PreviewDragOver += OnDragOverFiles;
        Drop += OnDropFiles;
        Closing += (_, e) => { e.Cancel = true; CommitCurrentToModel(updateTimestamp: false); save(); Hide(); };

        UpdateFilterButtonVisuals();
        RefreshPicker();
        LoadSelectedNote();
    }

    NoteItem? CurrentNote() => data.Notes.FirstOrDefault(n => n.Id == data.SelectedNoteId) ?? data.Notes.FirstOrDefault();

    void CreateNewNote()
    {
        CommitCurrentToModel(updateTimestamp: false);
        var now = DateTime.Now;
        var item = new NoteItem
        {
            Title = $"Ghi chú {now:dd/MM HH:mm}",
            Content = data.AutoTimestampNotes ? NotesHelper.FormatInlineTimestamp(now) : "",
            CreatedIso = now.ToString("o"),
            UpdatedIso = now.ToString("o")
        };
        data.Notes.Add(item);
        data.SelectedNoteId = item.Id;
        autoStampedNoteIds.Add(item.Id);
        save();
        SetLookupMode(false);
        RefreshPicker();
        LoadSelectedNote();
        editor.Focus();
        editor.CaretIndex = editor.Text.Length;
    }

    void DeleteCurrentNote()
    {
        var cur = CurrentNote();
        if (cur == null) return;
        if (!ImmortalUi.Confirm(this, "Xóa ghi chú", $"Bạn có chắc muốn xóa \"{cur.Title}\"?")) return;
        foreach (var img in cur.Images ?? [])
            NotesHelper.DeleteImageFile(imagesDir, img.FileName);
        data.Notes.Remove(cur);
        autoStampedNoteIds.Remove(cur.Id);
        data.EnsureNotesMigrated();
        save();
        RefreshPicker();
        LoadSelectedNote();
    }

    internal bool TryApplyAutoTimestamp(DateTime now)
    {
        if (!data.AutoTimestampNotes) return false;
        var cur = CurrentNote();
        if (cur == null || autoStampedNoteIds.Contains(cur.Id)) return false;

        autoStampedNoteIds.Add(cur.Id);
        if (!NotesHelper.ShouldAutoInsertTimestamp(cur, now)) return false;

        string block = NotesHelper.BuildAutoTimestampBlock(editor.Text, now);
        suppressEvents = true;
        editor.Text = (editor.Text ?? "") + block;
        editor.CaretIndex = editor.Text.Length;
        suppressEvents = false;
        CommitCurrentToModel(updateTimestamp: true);
        save();
        UpdateMetaText();
        statusText.Text = $"Đã tự thêm mốc {now:HH:mm}";
        return true;
    }

    void InsertTimestampNow()
    {
        var now = DateTime.Now;
        var (updated, caret) = NotesHelper.InsertTimestampAtCursor(editor.Text, editor.CaretIndex, now);
        suppressEvents = true;
        editor.Text = updated;
        suppressEvents = false;
        editor.Focus();
        editor.CaretIndex = caret;
        CommitCurrentToModel(updateTimestamp: true);
        save();
        UpdateMetaText();
        statusText.Text = $"Đã chèn mốc [{now:HH:mm}]";
    }

    void OnWindowPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape && (isLookupOpen || !string.IsNullOrEmpty(searchBox.Text)))
        {
            searchBox.Text = "";
            SetLookupMode(false);
            e.Handled = true;
            return;
        }

        if ((Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control)
        {
            switch (e.Key)
            {
                case Key.F:
                    SetLookupMode(true);
                    searchBox.Focus();
                    searchBox.SelectAll();
                    e.Handled = true;
                    break;
                case Key.T:
                    if (!isLookupOpen)
                    {
                        InsertTimestampNow();
                        e.Handled = true;
                    }
                    break;
                case Key.N:
                    CreateNewNote();
                    e.Handled = true;
                    break;
                case Key.V:
                    if (!isLookupOpen && Clipboard.ContainsImage())
                    {
                        var bmp = Clipboard.GetImage();
                        if (bmp != null && AttachBitmapSource(bmp, "Ảnh dán"))
                        {
                            e.Handled = true;
                        }
                    }
                    break;
            }
        }
    }

    void OnDragOverFiles(object sender, DragEventArgs e)
    {
        if (e.Data.GetDataPresent(DataFormats.FileDrop) &&
            e.Data.GetData(DataFormats.FileDrop) is string[] files &&
            files.Any(NotesHelper.IsSupportedImageExtension))
        {
            e.Effects = DragDropEffects.Copy;
            e.Handled = true;
        }
        else
        {
            e.Effects = DragDropEffects.None;
        }
    }

    void OnDropFiles(object sender, DragEventArgs e)
    {
        if (e.Data.GetData(DataFormats.FileDrop) is not string[] files) return;
        int added = 0;
        foreach (string file in files)
        {
            if (NotesHelper.IsSupportedImageExtension(file) && AttachImageFile(file))
                added++;
        }
        if (added > 0)
        {
            SetLookupMode(false);
            statusText.Text = $"Đã chèn {added} ảnh vào ghi chú";
            e.Handled = true;
        }
    }

    void PickAndAttachImages()
    {
        var dlg = new OpenFileDialog
        {
            Title = "Chọn ảnh chèn vào ghi chú",
            Filter = "Tệp ảnh|*.png;*.jpg;*.jpeg;*.bmp;*.gif;*.webp",
            Multiselect = true
        };
        if (dlg.ShowDialog(this) != true) return;

        int added = 0;
        foreach (string file in dlg.FileNames)
        {
            if (AttachImageFile(file)) added++;
        }
        if (added > 0)
            statusText.Text = $"Đã chèn {added} ảnh vào ghi chú";
    }

    internal bool AttachImageFile(string sourcePath)
    {
        var cur = CurrentNote();
        if (cur == null || !File.Exists(sourcePath) || !NotesHelper.IsSupportedImageExtension(sourcePath))
            return false;

        try
        {
            Directory.CreateDirectory(imagesDir);
            string ext = Path.GetExtension(sourcePath).ToLowerInvariant();
            string id = Guid.NewGuid().ToString("N");
            string fileName = $"{id}{ext}";
            string dest = NotesHelper.ResolveImagePath(imagesDir, fileName);
            File.Copy(sourcePath, dest, overwrite: true);

            cur.Images ??= [];
            cur.Images.Add(new NoteImageItem
            {
                Id = id,
                FileName = fileName,
                Caption = Path.GetFileNameWithoutExtension(sourcePath),
                AddedIso = DateTime.Now.ToString("o")
            });
            CommitCurrentToModel(updateTimestamp: true);
            save();
            RenderImageStrip();
            UpdateMetaText();
            return true;
        }
        catch
        {
            statusText.Text = "Không thể chèn ảnh";
            return false;
        }
    }

    bool AttachBitmapSource(BitmapSource source, string captionPrefix)
    {
        var cur = CurrentNote();
        if (cur == null) return false;

        try
        {
            Directory.CreateDirectory(imagesDir);
            string id = Guid.NewGuid().ToString("N");
            string fileName = $"{id}.png";
            string dest = NotesHelper.ResolveImagePath(imagesDir, fileName);

            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(source));
            using (var fs = File.Create(dest))
                encoder.Save(fs);

            var now = DateTime.Now;
            cur.Images ??= [];
            cur.Images.Add(new NoteImageItem
            {
                Id = id,
                FileName = fileName,
                Caption = $"{captionPrefix} {now:HH:mm}",
                AddedIso = now.ToString("o")
            });
            CommitCurrentToModel(updateTimestamp: true);
            save();
            RenderImageStrip();
            UpdateMetaText();
            statusText.Text = $"Đã dán ảnh lúc {now:HH:mm}";
            return true;
        }
        catch
        {
            statusText.Text = "Không thể dán ảnh";
            return false;
        }
    }

    void RenderImageStrip()
    {
        imageStripPanel.Children.Clear();
        var cur = CurrentNote();
        var images = cur?.Images ?? [];
        if (images.Count == 0)
        {
            imageStripBorder.Visibility = Visibility.Collapsed;
            return;
        }

        imageStripBorder.Visibility = Visibility.Visible;
        foreach (var imgItem in images.ToList())
        {
            string fullPath = NotesHelper.ResolveImagePath(imagesDir, imgItem.FileName);
            var card = new Grid
            {
                Width = 64,
                Height = 64,
                Margin = new Thickness(0, 0, 6, 0),
                Cursor = Cursors.Hand,
                ToolTip = string.IsNullOrWhiteSpace(imgItem.Caption)
                    ? $"Nhấn để xem ({NotesHelper.FormatShortTimestamp(imgItem.AddedIso)})"
                    : $"{imgItem.Caption} • {NotesHelper.FormatShortTimestamp(imgItem.AddedIso)}"
            };

            var border = new Border
            {
                CornerRadius = new CornerRadius(8),
                BorderBrush = ImmortalUi.SubtleBorder,
                BorderThickness = new Thickness(1),
                Background = ImmortalUi.ItemBg,
                ClipToBounds = true
            };

            var bmp = LoadBitmapThumbnail(fullPath, 128);
            if (bmp != null)
            {
                border.Child = new Image
                {
                    Source = bmp,
                    Stretch = Stretch.UniformToFill
                };
            }
            else
            {
                border.Child = new TextBlock
                {
                    Text = "🖼",
                    FontSize = 20,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                    Foreground = ImmortalUi.MutedText
                };
            }
            border.MouseLeftButtonUp += (_, _) => OpenImagePreview(imgItem);

            var rmBtn = new Button
            {
                Content = "✕",
                Width = 18,
                Height = 18,
                FontSize = 9.5,
                Foreground = ImmortalUi.TextPrimary,
                Background = new SolidColorBrush(Color.FromArgb(210, 48, 32, 72)),
                BorderBrush = ImmortalUi.GoldBrush,
                BorderThickness = new Thickness(0.8),
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(0, 2, 2, 0),
                Cursor = Cursors.Hand,
                ToolTip = "Gỡ ảnh này"
            };
            rmBtn.Click += (_, e) =>
            {
                e.Handled = true;
                RemoveImage(imgItem);
            };

            card.Children.Add(border);
            card.Children.Add(rmBtn);
            imageStripPanel.Children.Add(card);
        }
    }

    void RemoveImage(NoteImageItem imgItem)
    {
        var cur = CurrentNote();
        if (cur == null) return;
        cur.Images.Remove(imgItem);
        NotesHelper.DeleteImageFile(imagesDir, imgItem.FileName);
        CommitCurrentToModel(updateTimestamp: true);
        save();
        RenderImageStrip();
        UpdateMetaText();
        statusText.Text = "Đã gỡ ảnh";
    }

    void OpenImagePreview(NoteImageItem imgItem)
    {
        string fullPath = NotesHelper.ResolveImagePath(imagesDir, imgItem.FileName);
        var dlg = new Window
        {
            Owner = this,
            Width = 460,
            SizeToContent = SizeToContent.Height,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Topmost = Topmost
        };
        ImmortalUi.CreateCard(dlg, "Xem ảnh ghi chú", out var body);

        var imgBox = new Border
        {
            Background = ImmortalUi.ItemBg,
            BorderBrush = ImmortalUi.SubtleBorder,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(12),
            Padding = new Thickness(6),
            Margin = new Thickness(0, 0, 0, 10)
        };
        var bmp = LoadBitmapThumbnail(fullPath, 960);
        imgBox.Child = bmp != null
            ? new Image { Source = bmp, MaxHeight = 300, Stretch = Stretch.Uniform }
            : new TextBlock { Text = "Không tìm thấy tệp ảnh trên máy.", Foreground = ImmortalUi.MutedText, Padding = new Thickness(12), HorizontalAlignment = HorizontalAlignment.Center };
        body.Children.Add(imgBox);

        body.Children.Add(new TextBlock
        {
            Text = $"🕒 Thêm lúc: {NotesHelper.FormatFullTimestamp(imgItem.AddedIso)}",
            Foreground = ImmortalUi.MutedText,
            FontSize = 11.5,
            Margin = new Thickness(0, 0, 0, 6)
        });

        var captionBox = new TextBox { Text = imgItem.Caption, Margin = new Thickness(0, 0, 0, 12) };
        AutomationProperties.SetName(captionBox, "Chú thích ảnh");
        body.Children.Add(captionBox);

        var btnRow = new Grid();
        btnRow.ColumnDefinitions.Add(new ColumnDefinition());
        btnRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
        btnRow.ColumnDefinitions.Add(new ColumnDefinition());

        var delImgBtn = ImmortalUi.PillButton("🗑 Xóa ảnh", false, (_, _) =>
        {
            RemoveImage(imgItem);
            dlg.Close();
        });
        var okBtn = ImmortalUi.PillButton("Lưu & Đóng", true, (_, _) =>
        {
            imgItem.Caption = captionBox.Text.Trim();
            CommitCurrentToModel(updateTimestamp: true);
            save();
            RenderImageStrip();
            dlg.Close();
        });
        Grid.SetColumn(okBtn, 2);
        btnRow.Children.Add(delImgBtn);
        btnRow.Children.Add(okBtn);
        body.Children.Add(btnRow);
        dlg.ShowDialog();
    }

    static BitmapImage? LoadBitmapThumbnail(string path, int decodeWidth)
    {
        if (!File.Exists(path)) return null;
        try
        {
            var bmp = new BitmapImage();
            bmp.BeginInit();
            bmp.CacheOption = BitmapCacheOption.OnLoad;
            bmp.DecodePixelWidth = decodeWidth;
            bmp.UriSource = new Uri(path, UriKind.Absolute);
            bmp.EndInit();
            bmp.Freeze();
            return bmp;
        }
        catch
        {
            return null;
        }
    }

    void SetLookupMode(bool open)
    {
        isLookupOpen = open;
        editorView.Visibility = open ? Visibility.Collapsed : Visibility.Visible;
        lookupView.Visibility = open ? Visibility.Visible : Visibility.Collapsed;
        lookupToggleBtn.Background = open ? ImmortalUi.PillBg : ImmortalUi.OutlineBg;
        lookupToggleBtn.BorderBrush = open ? ImmortalUi.GoldBrush : ImmortalUi.SubtleBorder;
        if (open) RenderLookupResults();
    }

    void RenderLookupResults()
    {
        lookupResultsPanel.Children.Clear();
        string query = searchBox.Text ?? "";
        var results = NotesHelper.SearchNotes(data.Notes, query, activeFilter, DateTime.Today);
        lookupCountText.Text = $"{results.Count} ghi chú";

        if (results.Count == 0)
        {
            lookupResultsPanel.Children.Add(new TextBlock
            {
                Text = "Không tìm thấy ghi chú phù hợp.",
                Foreground = ImmortalUi.MutedText,
                FontSize = 13,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 28, 0, 0)
            });
            return;
        }

        foreach (var note in results)
        {
            bool isSelected = note.Id == data.SelectedNoteId;
            var card = new Border
            {
                Background = isSelected ? ImmortalUi.PillBg : ImmortalUi.ItemBg,
                BorderBrush = isSelected ? ImmortalUi.GoldBrush : ImmortalUi.SubtleBorder,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(11, 9, 11, 9),
                Margin = new Thickness(0, 0, 0, 7),
                Cursor = Cursors.Hand
            };

            var stack = new StackPanel();
            var header = new DockPanel { Margin = new Thickness(0, 0, 0, 3) };
            string rightMeta = NotesHelper.FormatShortTimestamp(note.UpdatedIso);
            if (note.Images is { Count: > 0 })
                rightMeta = $"🖼 {note.Images.Count} • {rightMeta}";
            var timeTb = new TextBlock
            {
                Text = rightMeta,
                Foreground = ImmortalUi.GoldText,
                FontSize = 11,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(8, 0, 0, 0)
            };
            DockPanel.SetDock(timeTb, Dock.Right);
            header.Children.Add(timeTb);

            header.Children.Add(new TextBlock
            {
                Text = (note.Pinned ? "📌 " : "") + note.Title,
                Foreground = ImmortalUi.TextPrimary,
                FontSize = 13.5,
                FontWeight = FontWeights.SemiBold,
                TextTrimming = TextTrimming.CharacterEllipsis
            });
            stack.Children.Add(header);

            stack.Children.Add(new TextBlock
            {
                Text = NotesHelper.BuildSnippet(note, query),
                Foreground = ImmortalUi.MutedText,
                FontSize = 12,
                TextWrapping = TextWrapping.Wrap,
                MaxHeight = 36
            });

            card.Child = stack;
            card.MouseEnter += (_, _) => card.BorderBrush = ImmortalUi.GoldBrush;
            card.MouseLeave += (_, _) => card.BorderBrush = note.Id == data.SelectedNoteId ? ImmortalUi.GoldBrush : ImmortalUi.SubtleBorder;
            card.MouseLeftButtonUp += (_, _) =>
            {
                CommitCurrentToModel(updateTimestamp: false);
                data.SelectedNoteId = note.Id;
                save();
                RefreshPicker();
                LoadSelectedNote();
                SetLookupMode(false);
            };
            lookupResultsPanel.Children.Add(card);
        }
    }

    void OnEdited()
    {
        if (suppressEvents) return;
        CommitCurrentToModel(updateTimestamp: true);
        save();
        UpdateMetaText();
        statusText.Text = "Đã lưu tự động (cục bộ)";
        NoteTyping?.Invoke();
    }

    void CommitCurrentToModel(bool updateTimestamp)
    {
        var cur = CurrentNote();
        if (cur == null) return;
        cur.Title = string.IsNullOrWhiteSpace(titleBox.Text) ? "Ghi chú không tiêu đề" : titleBox.Text.Trim();
        cur.Content = editor.Text ?? "";
        if (updateTimestamp)
            cur.UpdatedIso = DateTime.Now.ToString("o");
        data.NoteText = cur.Content;
    }

    sealed record NoteChoice(string Id, string Label)
    {
        public override string ToString() => Label;
    }

    void RefreshPicker()
    {
        suppressEvents = true;
        var ordered = data.Notes.OrderByDescending(n => n.Pinned).ThenByDescending(n => n.UpdatedIso).ToList();
        notePicker.ItemsSource = ordered.Select(n =>
        {
            string imgBadge = n.Images is { Count: > 0 } ? $" [🖼{n.Images.Count}]" : "";
            return new NoteChoice(n.Id, (n.Pinned ? "📌 " : "") + n.Title + imgBadge);
        }).ToList();
        notePicker.DisplayMemberPath = nameof(NoteChoice.Label);
        notePicker.SelectedValuePath = nameof(NoteChoice.Id);
        notePicker.SelectedValue = data.SelectedNoteId;
        suppressEvents = false;
    }

    void LoadSelectedNote()
    {
        var cur = CurrentNote();
        if (cur == null) return;
        suppressEvents = true;
        titleBox.Text = cur.Title;
        editor.Text = cur.Content;
        UpdatePinVisual(cur.Pinned);
        UpdateMetaText();
        RenderImageStrip();
        suppressEvents = false;
    }

    void UpdateMetaText()
    {
        var cur = CurrentNote();
        if (cur == null)
        {
            metaText.Text = "";
            return;
        }
        string created = NotesHelper.FormatShortTimestamp(cur.CreatedIso);
        string updated = NotesHelper.FormatShortTimestamp(cur.UpdatedIso);
        int imgCount = cur.Images?.Count ?? 0;
        string imgPart = imgCount > 0 ? $" • 🖼 {imgCount} ảnh" : "";
        metaText.Text = $"🕒 Tạo: {created} • Cập nhật: {updated}{imgPart}";
    }

    void UpdatePinVisual(bool pinned)
    {
        pinBtn.Background = pinned ? ImmortalUi.PillBg : ImmortalUi.OutlineBg;
        pinBtn.BorderBrush = pinned ? ImmortalUi.GoldBrush : ImmortalUi.SubtleBorder;
    }

    void UpdateAutoTimeButtonVisual()
    {
        bool on = data.AutoTimestampNotes;
        autoTimeBtn.Content = on ? "⏱ Tự động: Bật" : "⏱ Tự động: Tắt";
        autoTimeBtn.Background = on ? ImmortalUi.PillBg : ImmortalUi.OutlineBg;
        autoTimeBtn.BorderBrush = on ? ImmortalUi.GoldBrush : ImmortalUi.SubtleBorder;
    }

    void UpdateFilterButtonVisuals()
    {
        foreach (var (mode, btn) in filterButtons)
        {
            bool active = mode == activeFilter;
            btn.Background = active ? ImmortalUi.PillBg : ImmortalUi.OutlineBg;
            btn.BorderBrush = active ? ImmortalUi.GoldBrush : ImmortalUi.SubtleBorder;
        }
    }
}

internal sealed class JournalWindow : Window
{
    readonly TextBlock focusMetric = new() { FontSize = 13.5, Foreground = ImmortalUi.TextPrimary };
    readonly TextBlock taskMetric = new() { FontSize = 13.5, Foreground = ImmortalUi.TextPrimary };
    readonly TextBlock spiritMetric = new() { FontSize = 13.5, Foreground = ImmortalUi.GoldText, FontWeight = FontWeights.SemiBold };
    readonly Grid chartGrid = new() { Height = 128 };
    readonly ProductivityData data;
    readonly Progress progress;

    public JournalWindow(ProductivityData data, Progress progress)
    {
        this.data = data;
        this.progress = progress;
        Width = 400;
        Height = 545;
        MinWidth = 320;
        ImmortalUi.CreateCard(this, "Nhật ký tu luyện", out var body, panelKey: "journal");

        var dock = new DockPanel { Height = 422 };

        // Top hero card: chibi + Today metrics
        var heroCard = new Border
        {
            Background = ImmortalUi.ItemBg,
            BorderBrush = ImmortalUi.SubtleBorder,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(14),
            Padding = new Thickness(12, 12, 12, 12),
            Margin = new Thickness(0, 2, 0, 14)
        };
        var heroGrid = new Grid();
        heroGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        heroGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        var chibi = new CharacterRenderer { Width = 88, Height = 100, Margin = new Thickness(0, 0, 10, 0), VerticalAlignment = VerticalAlignment.Center };
        chibi.Equip(0, 0);
        chibi.Draw(Pose.Idle, 1.0, false, false);
        heroGrid.Children.Add(chibi);

        var metrics = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        var todayPill = new Border
        {
            Background = ImmortalUi.OutlineBg,
            BorderBrush = ImmortalUi.GoldBrush,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(12),
            Padding = new Thickness(12, 3, 12, 3),
            HorizontalAlignment = HorizontalAlignment.Left,
            Margin = new Thickness(0, 0, 0, 8),
            Child = new TextBlock { Text = "Hôm nay", Foreground = ImmortalUi.TextPrimary, FontSize = 12.5, FontWeight = FontWeights.SemiBold }
        };
        metrics.Children.Add(todayPill);
        metrics.Children.Add(MetricRow(new TextBlock { Text = "🎯", FontSize = 13.5, Foreground = ImmortalUi.GoldText }, focusMetric));
        metrics.Children.Add(MetricRow(new TextBlock { Text = "☑", FontSize = 13.5, Foreground = ImmortalUi.GoldText }, taskMetric));
        metrics.Children.Add(MetricRow(ImmortalUi.LotusGlyph(15, goldTint: true), spiritMetric));
        Grid.SetColumn(metrics, 1);
        heroGrid.Children.Add(metrics);
        heroCard.Child = heroGrid;
        DockPanel.SetDock(heroCard, Dock.Top);
        dock.Children.Add(heroCard);

        var footer = new StackPanel { Margin = new Thickness(0, 6, 0, 2) };
        footer.Children.Add(ImmortalUi.LotusDivider());
        var histBtn = ImmortalUi.PillButton("🕒  Xem lịch sử", true, (_, _) => OpenHistoryDialog(), 22);
        histBtn.Width = 220;
        histBtn.Height = 44;
        histBtn.FontSize = 14.5;
        histBtn.HorizontalAlignment = HorizontalAlignment.Center;
        histBtn.Margin = new Thickness(0, 6, 0, 0);
        footer.Children.Add(histBtn);
        DockPanel.SetDock(footer, Dock.Bottom);
        dock.Children.Add(footer);

        // 7-day bar chart card
        var chartCard = new Border
        {
            Background = ImmortalUi.ItemBg,
            BorderBrush = ImmortalUi.SubtleBorder,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(14),
            Padding = new Thickness(12, 14, 12, 12),
            VerticalAlignment = VerticalAlignment.Stretch
        };
        chartGrid.Height = 145;
        chartCard.Child = chartGrid;
        dock.Children.Add(chartCard);
        body.Children.Add(dock);

        Closing += (_, e) => { e.Cancel = true; Hide(); };
        Render();
    }

    static UIElement MetricRow(UIElement icon, TextBlock valueTb)
    {
        var sp = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 2, 0, 2) };
        if (icon is FrameworkElement fe)
        {
            fe.Margin = new Thickness(0, 0, 7, 0);
            fe.VerticalAlignment = VerticalAlignment.Center;
        }
        sp.Children.Add(icon);
        sp.Children.Add(valueTb);
        return sp;
    }

    public void Render()
    {
        var todayRec = data.GetOrCreateDay(DateTime.Today);
        focusMetric.Text = $"{todayRec.FocusMinutes} phút tập trung";
        taskMetric.Text = $"{todayRec.TasksCompleted} nhiệm vụ";
        spiritMetric.Text = $"+{todayRec.SpiritEarned} linh lực";

        var week = data.GetWeekStats(DateTime.Today);
        int maxMins = Math.Max(1, week.Max(w => w.FocusMinutes));
        string[] labels = ["T2", "T3", "T4", "T5", "T6", "T7", "CN"];

        chartGrid.Children.Clear();
        chartGrid.ColumnDefinitions.Clear();
        for (int i = 0; i < 7; i++)
        {
            chartGrid.ColumnDefinitions.Add(new ColumnDefinition());
            var rec = week[i];
            double h = rec.FocusMinutes == 0 ? 8 : Math.Max(14, 86.0 * rec.FocusMinutes / maxMins);
            var col = new DockPanel { Margin = new Thickness(3, 0, 3, 0) };
            var lbl = new TextBlock
            {
                Text = labels[i],
                Foreground = ImmortalUi.MutedText,
                FontSize = 11.5,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 6, 0, 0)
            };
            DockPanel.SetDock(lbl, Dock.Bottom);
            col.Children.Add(lbl);

            var bar = new Border
            {
                Width = 22,
                Height = h,
                CornerRadius = new CornerRadius(6, 6, 3, 3),
                Background = rec.FocusMinutes == 0 ? ImmortalUi.OutlineBg : ImmortalUi.ChartBarBrush,
                BorderBrush = ImmortalUi.SubtleBorder,
                BorderThickness = new Thickness(0.8),
                VerticalAlignment = VerticalAlignment.Bottom,
                ToolTip = $"{labels[i]} ({rec.DateYmd})\n{rec.FocusMinutes} phút tập trung • {rec.TasksCompleted} nhiệm vụ • +{rec.SpiritEarned} linh lực"
            };
            col.Children.Add(bar);
            Grid.SetColumn(col, i);
            chartGrid.Children.Add(col);
        }
    }

    void OpenHistoryDialog()
    {
        var dlg = new Window
        {
            Owner = this,
            Width = 370,
            SizeToContent = SizeToContent.Height,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Topmost = Topmost
        };
        ImmortalUi.CreateCard(dlg, "Lịch sử tu luyện", out var body);

        var stack = new StackPanel();
        var ordered = data.DailyStats
            .Where(d => d.FocusMinutes > 0 || d.TasksCompleted > 0 || d.SpiritEarned > 0)
            .OrderByDescending(d => d.DateYmd)
            .Take(14)
            .ToList();

        if (ordered.Count == 0)
        {
            stack.Children.Add(new TextBlock
            {
                Text = "Chưa có hoạt động nào được ghi nhận.",
                Foreground = ImmortalUi.MutedText,
                FontSize = 13,
                Margin = new Thickness(0, 4, 0, 8)
            });
        }
        else
        {
            foreach (var d in ordered)
            {
                stack.Children.Add(new Border
                {
                    Background = ImmortalUi.ItemBg,
                    BorderBrush = ImmortalUi.SubtleBorder,
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(10),
                    Padding = new Thickness(10, 7, 10, 7),
                    Margin = new Thickness(0, 0, 0, 6),
                    Child = new TextBlock
                    {
                        Text = $"{d.DateYmd}  •  {d.FocusMinutes}p tập trung  •  {d.TasksCompleted} việc  •  +{d.SpiritEarned} linh lực",
                        Foreground = ImmortalUi.TextPrimary,
                        FontSize = 12.5
                    }
                });
            }
        }

        if (progress.History.Count > 0)
        {
            stack.Children.Add(new TextBlock { Text = "Đột phá cảnh giới", Foreground = ImmortalUi.GoldText, FontSize = 13, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 6, 0, 4) });
            stack.Children.Add(new TextBlock
            {
                Text = string.Join("\n", progress.History.AsEnumerable().Reverse()),
                Foreground = ImmortalUi.MutedText,
                FontSize = 12,
                TextWrapping = TextWrapping.Wrap
            });
        }

        body.Children.Add(new ScrollViewer { MaxHeight = 280, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = stack });
        body.Children.Add(new TextBlock { Text = $"Tổng linh lực tích lũy: {data.SpiritPoints:N0}", Foreground = ImmortalUi.GoldText, FontSize = 12.5, Margin = new Thickness(0, 8, 0, 10) });
        body.Children.Add(ImmortalUi.PillButton("Đóng", true, (_, _) => dlg.Close()));
        dlg.ShowDialog();
    }
}
#endif
