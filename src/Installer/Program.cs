using System.Diagnostics;
using System.IO.Compression;
using System.Net.Http;
using System.Reflection;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace TienLinhAI.Installer;

internal static class Program
{
    private const string AppName = "TienLinhAI";
    private const string DisplayName = "Tiên Linh AI";
    internal static string AppVersion => Assembly.GetExecutingAssembly().GetName().Version!.ToString(3);
    private const string UninstallRegPath = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\TienLinhAI";
    private const string RunRegPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string WebView2ClientGuid = "{F3017226-FE2A-4295-8BDF-00C3A9A7E4C5}";

    [STAThread]
    private static int Main(string[] args)
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.SetHighDpiMode(HighDpiMode.SystemAware);

        bool isUninstall = args.Any(a => a.Equals("--uninstall", StringComparison.OrdinalIgnoreCase));
        bool isSilent = args.Any(a => a.Equals("--silent", StringComparison.OrdinalIgnoreCase));

        if (isUninstall)
        {
            return RunUninstall(isSilent);
        }

        if (isSilent)
        {
            string? customDir = null;
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i].Equals("--dir", StringComparison.OrdinalIgnoreCase))
                {
                    customDir = args[i + 1];
                    break;
                }
            }
            string targetDir = string.IsNullOrWhiteSpace(customDir) ? GetDefaultInstallDir() : customDir;
            InstallCore(targetDir, createDesktopShortcut: false, createStartMenuShortcut: false, runAtStartup: false, checkWebView2: false, null);
            return 0;
        }

        Application.Run(new InstallerForm());
        return 0;
    }

    internal static string GetDefaultInstallDir() =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", AppName);

    internal static void InstallCore(
        string installDir,
        bool createDesktopShortcut,
        bool createStartMenuShortcut,
        bool runAtStartup,
        bool checkWebView2,
        Action<int, string>? reportProgress)
    {
        reportProgress?.Invoke(5, "Đang kiểm tra tiến trình đang chạy...");
        // Share the desktop singleton guard until installation completes.
        using var guard = new Mutex(true, @"Local\TienLinhAI.Desktop", out bool first);
        if (!first)
            throw new InvalidOperationException("Hãy chọn Thoát trong menu Tiên Linh AI để lưu tu vi, sau đó bấm Cài đặt lại.");
        reportProgress?.Invoke(10, "Đang sao lưu dữ liệu tu luyện...");
        string dataDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), AppName);
        BackupProgress(dataDir, installDir);
        Directory.CreateDirectory(installDir);

        reportProgress?.Invoke(15, "Đang giải nén tệp chương trình...");
        ExtractPayload(installDir, reportProgress);

        reportProgress?.Invoke(80, "Đang sao chép trình gỡ cài đặt...");
        string? selfPath = Environment.ProcessPath;
        string uninstallerPath = Path.Combine(installDir, "Uninstall.exe");
        if (!string.IsNullOrWhiteSpace(selfPath) &&
            File.Exists(selfPath) &&
            !string.Equals(Path.GetFullPath(selfPath), Path.GetFullPath(uninstallerPath), StringComparison.OrdinalIgnoreCase))
        {
            File.Copy(selfPath, uninstallerPath, overwrite: true);
        }

        string exePath = Path.Combine(installDir, "TienLinhAI.exe");

        reportProgress?.Invoke(86, "Đang tạo lối tắt...");
        if (createDesktopShortcut)
        {
            string desktopLnk = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), $"{DisplayName}.lnk");
            CreateShortcut(desktopLnk, exePath, installDir, "Trợ lý desktop Tiên Linh AI");
        }

        if (createStartMenuShortcut)
        {
            string startMenuDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), DisplayName);
            Directory.CreateDirectory(startMenuDir);
            CreateShortcut(Path.Combine(startMenuDir, $"{DisplayName}.lnk"), exePath, installDir, "Trợ lý desktop Tiên Linh AI");
            CreateShortcut(Path.Combine(startMenuDir, $"Gỡ cài đặt {DisplayName}.lnk"), uninstallerPath, installDir, "Gỡ cài đặt Tiên Linh AI", "--uninstall");
        }

        if (runAtStartup)
        {
            using RegistryKey? runKey = Registry.CurrentUser.OpenSubKey(RunRegPath, writable: true)
                ?? Registry.CurrentUser.CreateSubKey(RunRegPath);
            runKey?.SetValue(AppName, $"\"{exePath}\"");
        }

        reportProgress?.Invoke(92, "Đang đăng ký thông tin ứng dụng...");
        RegisterUninstaller(installDir, exePath, uninstallerPath);

        if (checkWebView2 && !IsWebView2Installed())
        {
            reportProgress?.Invoke(95, "Đang tải và cài đặt Microsoft Edge WebView2 Runtime...");
            TryInstallWebView2();
        }

        reportProgress?.Invoke(100, "Cài đặt hoàn tất!");
    }

    internal static void BackupProgress(string dataDir, string installDir)
    {
        string root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(dataDir));
        string target = Path.TrimEndingDirectorySeparator(Path.GetFullPath(installDir));
        if (target.Equals(root, StringComparison.OrdinalIgnoreCase) ||
            target.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) ||
            root.StartsWith(target + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Hãy chọn thư mục cài đặt riêng với thư mục dữ liệu tu luyện.");
        string db = Path.Combine(root, "pet.db");
        if (!File.Exists(db)) return;
        using var source = new FileStream(db, FileMode.Open, FileAccess.Read, FileShare.None);
        foreach (string suffix in new[] { "-wal", "-journal" })
            if (File.Exists(db + suffix) && new FileInfo(db + suffix).Length > 0)
                throw new IOException("Dữ liệu chưa lưu xong. Hãy mở lại Tiên Linh AI rồi chọn Thoát trước khi cập nhật.");
        string backups = Directory.CreateDirectory(Path.Combine(root, "Backups")).FullName;
        string path = Path.Combine(backups, $"pet-{DateTime.Now:yyyyMMdd-HHmmss}-{Guid.NewGuid():N}.db");
        using var backup = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        source.CopyTo(backup);
        backup.Flush(true);
    }

    private static void ExtractPayload(string installDir, Action<int, string>? reportProgress)
    {
        Assembly asm = Assembly.GetExecutingAssembly();
        using Stream? stream = asm.GetManifestResourceStream("TienLinhAI.payload.zip");
        if (stream == null)
        {
            throw new InvalidOperationException("Không tìm thấy gói dữ liệu cài đặt (payload.zip) bên trong bộ cài.");
        }

        using var archive = new ZipArchive(stream, ZipArchiveMode.Read);
        int total = Math.Max(archive.Entries.Count, 1);
        int current = 0;

        string fullInstallRoot = Path.GetFullPath(installDir);
        if (!fullInstallRoot.EndsWith(Path.DirectorySeparatorChar))
        {
            fullInstallRoot += Path.DirectorySeparatorChar;
        }

        foreach (ZipArchiveEntry entry in archive.Entries)
        {
            current++;
            string destPath = Path.GetFullPath(Path.Combine(installDir, entry.FullName));
            if (!destPath.StartsWith(fullInstallRoot, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidDataException($"Đường dẫn không hợp lệ trong gói cài đặt: {entry.FullName}");
            }

            if (string.IsNullOrEmpty(entry.Name))
            {
                Directory.CreateDirectory(destPath);
                continue;
            }

            string? parentDir = Path.GetDirectoryName(destPath);
            if (!string.IsNullOrEmpty(parentDir))
            {
                Directory.CreateDirectory(parentDir);
            }

            entry.ExtractToFile(destPath, overwrite: true);

            if (current % 10 == 0 || current == total)
            {
                int pct = 15 + (int)(65.0 * current / total);
                reportProgress?.Invoke(pct, $"Đang giải nén ({current}/{total}): {entry.Name}");
            }
        }
    }

    private static void RegisterUninstaller(string installDir, string exePath, string uninstallerPath)
    {
        long totalBytes = Directory.EnumerateFiles(installDir, "*", SearchOption.AllDirectories)
            .Sum(f => new FileInfo(f).Length);
        int estimatedKb = (int)Math.Max(1, totalBytes / 1024);

        using RegistryKey key = Registry.CurrentUser.CreateSubKey(UninstallRegPath);
        key.SetValue("DisplayName", DisplayName);
        key.SetValue("DisplayVersion", AppVersion);
        key.SetValue("Publisher", "TienLinhAI");
        key.SetValue("InstallLocation", installDir);
        key.SetValue("DisplayIcon", exePath);
        key.SetValue("UninstallString", $"\"{uninstallerPath}\" --uninstall");
        key.SetValue("NoModify", 1, RegistryValueKind.DWord);
        key.SetValue("NoRepair", 1, RegistryValueKind.DWord);
        key.SetValue("EstimatedSize", estimatedKb, RegistryValueKind.DWord);
    }

    private static int RunUninstall(bool silent)
    {
        if (!silent)
        {
            DialogResult confirm = MessageBox.Show(
                $"Bạn có chắc chắn muốn gỡ cài đặt {DisplayName} không?",
                $"Gỡ cài đặt {DisplayName}",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);
            if (confirm != DialogResult.Yes)
            {
                return 0;
            }
        }

        KillRunningApp();

        string? installDir = null;
        using (RegistryKey? key = Registry.CurrentUser.OpenSubKey(UninstallRegPath))
        {
            installDir = key?.GetValue("InstallLocation") as string;
        }

        if (string.IsNullOrWhiteSpace(installDir))
        {
            installDir = Path.GetDirectoryName(Environment.ProcessPath);
        }

        try { Registry.CurrentUser.DeleteSubKeyTree(UninstallRegPath, throwOnMissingSubKey: false); } catch { }
        try
        {
            using RegistryKey? runKey = Registry.CurrentUser.OpenSubKey(RunRegPath, writable: true);
            runKey?.DeleteValue(AppName, throwOnMissingValue: false);
        }
        catch { }

        string desktopLnk = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), $"{DisplayName}.lnk");
        if (File.Exists(desktopLnk))
        {
            try { File.Delete(desktopLnk); } catch { }
        }

        string startMenuDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), DisplayName);
        if (Directory.Exists(startMenuDir))
        {
            try { Directory.Delete(startMenuDir, recursive: true); } catch { }
        }

        if (!string.IsNullOrWhiteSpace(installDir) && Directory.Exists(installDir))
        {
            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = "cmd.exe",
                    Arguments = $"/c timeout /t 2 /nobreak >nul & rmdir /s /q \"{installDir}\"",
                    CreateNoWindow = true,
                    UseShellExecute = false
                });
            }
            catch { }
        }

        if (!silent)
        {
            MessageBox.Show(
                $"Đã gỡ cài đặt {DisplayName} khỏi máy tính.",
                $"Gỡ cài đặt {DisplayName}",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }

        return 0;
    }

    private static void KillRunningApp()
    {
        foreach (Process proc in Process.GetProcessesByName(AppName))
        {
            try
            {
                proc.Kill(entireProcessTree: true);
                proc.WaitForExit(3000);
            }
            catch { }
        }
    }

    private static bool IsWebView2Installed()
    {
        string[] paths =
        [
            $@"SOFTWARE\WOW6432Node\Microsoft\EdgeUpdate\Clients\{WebView2ClientGuid}",
            $@"SOFTWARE\Microsoft\EdgeUpdate\Clients\{WebView2ClientGuid}"
        ];

        foreach (string path in paths)
        {
            using RegistryKey? hklm = Registry.LocalMachine.OpenSubKey(path);
            if (!string.IsNullOrWhiteSpace(hklm?.GetValue("pv") as string)) return true;

            using RegistryKey? hkcu = Registry.CurrentUser.OpenSubKey(path);
            if (!string.IsNullOrWhiteSpace(hkcu?.GetValue("pv") as string)) return true;
        }
        return false;
    }

    private static void TryInstallWebView2()
    {
        try
        {
            string tempExe = Path.Combine(Path.GetTempPath(), "MicrosoftEdgeWebview2Setup.exe");
            using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
            byte[] bytes = http.GetByteArrayAsync("https://go.microsoft.com/fwlink/p/?LinkId=2124703").GetAwaiter().GetResult();
            File.WriteAllBytes(tempExe, bytes);
            using Process? p = Process.Start(new ProcessStartInfo
            {
                FileName = tempExe,
                Arguments = "/silent /install",
                UseShellExecute = true
            });
            p?.WaitForExit(120_000);
        }
        catch
        {
            // Non-fatal: app can still run or user can install WebView2 manually if offline.
        }
    }

    private static void CreateShortcut(string shortcutPath, string targetPath, string workingDir, string description, string arguments = "")
    {
        Exception? threadError = null;
        var sta = new Thread(() =>
        {
            try
            {
                string? dir = Path.GetDirectoryName(shortcutPath);
                if (!string.IsNullOrEmpty(dir))
                {
                    Directory.CreateDirectory(dir);
                }

                Type? shellType = Type.GetTypeFromProgID("WScript.Shell");
                if (shellType == null) return;

                object? shell = Activator.CreateInstance(shellType);
                if (shell == null) return;

                try
                {
                    object? shortcut = shellType.InvokeMember(
                        "CreateShortcut",
                        BindingFlags.InvokeMethod,
                        null,
                        shell,
                        [shortcutPath]);

                    if (shortcut == null) return;
                    Type scType = shortcut.GetType();
                    scType.InvokeMember("TargetPath", BindingFlags.SetProperty, null, shortcut, [targetPath]);
                    scType.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, shortcut, [workingDir]);
                    scType.InvokeMember("Description", BindingFlags.SetProperty, null, shortcut, [description]);
                    scType.InvokeMember("IconLocation", BindingFlags.SetProperty, null, shortcut, [$"{targetPath},0"]);
                    if (!string.IsNullOrEmpty(arguments))
                    {
                        scType.InvokeMember("Arguments", BindingFlags.SetProperty, null, shortcut, [arguments]);
                    }
                    scType.InvokeMember("Save", BindingFlags.InvokeMethod, null, shortcut, null);
                    Marshal.FinalReleaseComObject(shortcut);
                }
                finally
                {
                    Marshal.FinalReleaseComObject(shell);
                }
            }
            catch (Exception ex)
            {
                threadError = ex;
            }
        });
        sta.SetApartmentState(ApartmentState.STA);
        sta.Start();
        sta.Join();

        // Fallback: if COM shortcut fails (e.g. restricted WSH policy), do not abort installation.
        if (threadError != null)
        {
            try
            {
                string psScript = $"$s=(New-Object -COM WScript.Shell).CreateShortcut('{shortcutPath.Replace("'", "''")}');" +
                    $"$s.TargetPath='{targetPath.Replace("'", "''")}';" +
                    $"$s.WorkingDirectory='{workingDir.Replace("'", "''")}';" +
                    $"$s.Description='{description.Replace("'", "''")}';" +
                    $"$s.IconLocation='{targetPath.Replace("'", "''")},0';" +
                    (string.IsNullOrEmpty(arguments) ? "" : $"$s.Arguments='{arguments.Replace("'", "''")}';") +
                    "$s.Save()";
                using var p = Process.Start(new ProcessStartInfo
                {
                    FileName = "powershell.exe",
                    Arguments = $"-NoProfile -WindowStyle Hidden -Command \"{psScript}\"",
                    CreateNoWindow = true,
                    UseShellExecute = false
                });
                p?.WaitForExit(5000);
            }
            catch { }
        }
    }
}

internal sealed class InstallerForm : Form
{
    private readonly TextBox txtPath;
    private readonly Button btnBrowse;
    private readonly CheckBox chkDesktop;
    private readonly CheckBox chkStartMenu;
    private readonly CheckBox chkStartup;
    private readonly CheckBox chkLaunch;
    private readonly ProgressBar progressBar;
    private readonly Label lblStatus;
    private readonly Button btnInstall;
    private readonly Button btnCancel;

    public InstallerForm()
    {
        Text = $"Cài đặt Tiên Linh AI (v{Program.AppVersion})";
        if (!string.IsNullOrEmpty(Environment.ProcessPath))
        {
            Icon = Icon.ExtractAssociatedIcon(Environment.ProcessPath);
        }
        Width = 520;
        Height = 360;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Segoe UI", 9.5f);

        var lblTitle = new Label
        {
            Text = "Cài đặt Tiên Linh AI cho Windows x64",
            Font = new Font("Segoe UI", 13f, FontStyle.Bold),
            Location = new Point(20, 16),
            AutoSize = true
        };

        var lblSub = new Label
        {
            Text = "Trợ lý desktop & hình nền động Tiên Cảnh (bao gồm .NET Runtime & tài nguyên).",
            UseMnemonic = false,
            ForeColor = Color.DimGray,
            Location = new Point(20, 46),
            AutoSize = true
        };

        var lblDir = new Label
        {
            Text = "Thư mục cài đặt:",
            Location = new Point(20, 82),
            AutoSize = true
        };

        txtPath = new TextBox
        {
            Text = Program.GetDefaultInstallDir(),
            Location = new Point(20, 106),
            Width = 375
        };

        btnBrowse = new Button
        {
            Text = "Chọn...",
            Location = new Point(405, 104),
            Width = 80,
            Height = 27
        };
        btnBrowse.Click += (_, _) =>
        {
            using var dlg = new FolderBrowserDialog { SelectedPath = txtPath.Text };
            if (dlg.ShowDialog(this) == DialogResult.OK)
            {
                txtPath.Text = dlg.SelectedPath;
            }
        };

        chkDesktop = new CheckBox { Text = "Tạo biểu tượng trên Desktop", Checked = true, Location = new Point(20, 146), AutoSize = true };
        chkStartMenu = new CheckBox { Text = "Tạo lối tắt trong Start Menu", Checked = true, Location = new Point(20, 172), AutoSize = true };
        chkStartup = new CheckBox { Text = "Khởi động cùng Windows", Checked = false, Location = new Point(260, 146), AutoSize = true };
        chkLaunch = new CheckBox { Text = "Mở Tiên Linh AI sau khi cài", Checked = true, Location = new Point(260, 172), AutoSize = true };

        lblStatus = new Label
        {
            Text = "Sẵn sàng cài đặt.",
            Location = new Point(20, 212),
            Width = 465,
            AutoEllipsis = true
        };

        progressBar = new ProgressBar
        {
            Location = new Point(20, 236),
            Width = 465,
            Height = 20,
            Minimum = 0,
            Maximum = 100
        };

        btnInstall = new Button
        {
            Text = "Cài đặt",
            Location = new Point(305, 274),
            Width = 90,
            Height = 32
        };
        btnInstall.Click += OnInstallClick;

        btnCancel = new Button
        {
            Text = "Thoát",
            Location = new Point(405, 274),
            Width = 80,
            Height = 32
        };
        btnCancel.Click += (_, _) => Close();

        Controls.AddRange([lblTitle, lblSub, lblDir, txtPath, btnBrowse, chkDesktop, chkStartMenu, chkStartup, chkLaunch, lblStatus, progressBar, btnInstall, btnCancel]);
    }

    private async void OnInstallClick(object? sender, EventArgs e)
    {
        string targetDir = txtPath.Text.Trim();
        if (string.IsNullOrWhiteSpace(targetDir))
        {
            MessageBox.Show(this, "Vui lòng chọn thư mục cài đặt hợp lệ.", "Thiếu thư mục", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        btnInstall.Enabled = false;
        btnBrowse.Enabled = false;
        txtPath.Enabled = false;
        chkDesktop.Enabled = false;
        chkStartMenu.Enabled = false;
        chkStartup.Enabled = false;
        chkLaunch.Enabled = false;

        bool desktop = chkDesktop.Checked;
        bool startMenu = chkStartMenu.Checked;
        bool startup = chkStartup.Checked;
        bool launch = chkLaunch.Checked;

        try
        {
            await Task.Run(() => Program.InstallCore(
                targetDir,
                desktop,
                startMenu,
                startup,
                checkWebView2: true,
                (pct, msg) => BeginInvoke(() =>
                {
                    progressBar.Value = Math.Clamp(pct, 0, 100);
                    lblStatus.Text = msg;
                })));

            if (launch)
            {
                string exePath = Path.Combine(targetDir, "TienLinhAI.exe");
                if (File.Exists(exePath))
                {
                    Process.Start(new ProcessStartInfo { FileName = exePath, WorkingDirectory = targetDir, UseShellExecute = true });
                }
            }

            MessageBox.Show(this, $"Đã cài đặt Tiên Linh AI thành công tại:\n{targetDir}", "Hoàn tất", MessageBoxButtons.OK, MessageBoxIcon.Information);
            Close();
        }
        catch (Exception ex)
        {
            string detail = ex.InnerException?.Message ?? ex.Message;
            MessageBox.Show(this, $"Lỗi khi cài đặt:\n{detail}", "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
            btnInstall.Enabled = true;
            btnBrowse.Enabled = true;
            txtPath.Enabled = true;
            chkDesktop.Enabled = true;
            chkStartMenu.Enabled = true;
            chkStartup.Enabled = true;
            chkLaunch.Enabled = true;
        }
    }
}
