using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using System.Web.Script.Serialization;

static class Core
{
    public const string ThemeRel = @"themes\audio-archive";
    public const string JsRel = @"themes\audio-archive\js";
    public static readonly string[] PatchFiles = {
        @"lib\ring.js", "fx.js", "manager.js", "archive.js", @"lib\emblem.js", @"lib\bus.js", "signal.js",
        "style.js", @"lib\wallpaper.js"      // adaptive wallpaper: FIT / SIZE / SHIFT controls
    };
    public static readonly Dictionary<string, string> Markers = new Dictionary<string, string> {
        { @"lib\ring.js", "function angelina2D" },
        { "fx.js", "FILM_ACCENT && g >= 122" },
        { "manager.js", "function drawDeco" },
        { "archive.js", "no edge marker" },
        { @"lib\emblem.js", "SKYWALKER" },
        { @"lib\bus.js", "[\"skywalker\", \"SKYWALKER\"]" },
        { "signal.js", "dp(560) * clamp(sh.scale || 1" },
        { "style.js", "sty-wp-zoom" },
        { @"lib\wallpaper.js", "function wpFitMode" }
    };

    public static string BaseDir { get { return AppDomain.CurrentDomain.BaseDirectory; } }
    public static string PacksDir { get { return Path.Combine(BaseDir, "packs"); } }
    public static string PatchesDir { get { return Path.Combine(BaseDir, "patches"); } }

    static bool IsSafePackId(string id)
    {
        return !string.IsNullOrEmpty(id) && Regex.IsMatch(id, @"^[A-Za-z0-9][A-Za-z0-9._-]{0,63}$");
    }

    public static void EnsurePacksDir()
    {
        try
        {
            Directory.CreateDirectory(PacksDir);
            var note = Path.Combine(PacksDir, "把角色包压缩包放这里.txt");
            if (!File.Exists(note) && Directory.GetFiles(PacksDir).Length == 0 && Directory.GetDirectories(PacksDir).Length == 0)
                File.WriteAllText(note, "把角色包的发布 zip 拖进这个文件夹（或直接拖到安装器窗口），安装器会自动识别。\r\n不需要解压。\r\n", new UTF8Encoding(true));
        }
        catch { }
    }

    public static bool IsThemeDir(string profile)
    {
        return !string.IsNullOrEmpty(profile) && Directory.Exists(Path.Combine(profile, ThemeRel));
    }

    public static string DefaultProfile()
    {
        var cands = new List<string>();
        cands.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "foobar2000-v2"));
        cands.Add(Path.Combine(BaseDir, "profile"));
        try
        {
            foreach (var p in Process.GetProcessesByName("foobar2000"))
            {
                try
                {
                    var f = p.MainModule.FileName;
                    if (!string.IsNullOrEmpty(f)) cands.Add(Path.Combine(Path.GetDirectoryName(f), "profile"));
                }
                catch { }
            }
        }
        catch { }
        foreach (var c in cands) if (IsThemeDir(c)) return c;
        return cands[0];
    }

    public static string ThemeVersion(string profile)
    {
        try
        {
            var f = Path.Combine(profile, ThemeRel, "VERSION");
            return File.Exists(f) ? File.ReadAllText(f).Trim() : "";
        }
        catch { return ""; }
    }

    /// <summary>
    /// 判断主题版本是否属于指定的大版本.小版本系列，**只看前两位数字**。
    /// 例如 major=2, minor=4 时，2.4.0 / 2.4.2 / 2.4.3 / 2.4.17 都算通过；
    /// 2.5.x、3.x、2.3.x 不算。
    ///
    /// 为什么按「系列」而不是具体版本号：上游后续以小补丁和角色包为主，
    /// 很少改动本安装器覆盖的 9 个脚本，逐个版本号硬编码只会制造无意义的警告。
    /// </summary>
    public static bool InVersionSeries(string version, int major, int minor)
    {
        if (string.IsNullOrWhiteSpace(version)) return false;
        var s = version.Trim().TrimStart('v', 'V');
        var parts = s.Split(new[] { '.', '-', '_', ' ', '+' }, StringSplitOptions.RemoveEmptyEntries);
        int a, b;
        if (parts.Length < 2) return false;
        if (!int.TryParse(parts[0], out a) || !int.TryParse(parts[1], out b)) return false;
        return a == major && b == minor;
    }

    public static string ValidateTheme(string profile, out string message)
    {
        if (!IsThemeDir(profile))
        {
            message = "没有找到 themes\\audio-archive，请确认这是 foobar2000 v2 的配置目录，且已安装 RhinE 主题。";
            return "missing";
        }
        var ver = ThemeVersion(profile);
        // 只看前两位：2.4.x 系列一律放行。当前补丁基线是 2.4.4；上游更新后
        // 仍需人工核对被覆盖的 9 个脚本，避免把上游新改动盖回旧版。
        if (!InVersionSeries(ver, 2, 4))
        {
            message = "主题版本是 " + (string.IsNullOrEmpty(ver) ? "未知" : ver) + "，本安装器的补丁按 RhinE 2.4 系列编写。仍可继续，但界面异常时请还原备份。";
            return "warn";
        }
        message = "RhinE " + ver + " 已就绪。";
        return "ok";
    }

    public class PackInfo
    {
        public string Id;
        public string Dir;       // an unpacked pack folder, or null
        public string ZipPath;   // a release zip that contains <id>/pack.json, or null
        public string Name;
        public string Version;
        public int RingFrames;
        public long SizeBytes;

        public bool IsZip { get { return !string.IsNullOrEmpty(ZipPath); } }

        public override string ToString()
        {
            var s = Name + "  " + Version;
            s += "  ·  " + (SizeBytes / 1048576.0).ToString("0.0") + " MB";
            if (RingFrames > 0) s += "  ·  3D 环 " + RingFrames + " 帧";
            if (IsZip) s += "  ·  ZIP";
            return s;
        }
    }

    static string EntryText(ZipArchiveEntry e)
    {
        using (var s = e.Open())
        using (var r = new StreamReader(s, Encoding.UTF8))
            return r.ReadToEnd();
    }

    static void ReadMeta(string json, PackInfo info)
    {
        var ser = new JavaScriptSerializer();
        var d = ser.Deserialize<Dictionary<string, object>>(json);
        info.Name = GetStr(d, "name");
        info.Version = GetStr(d, "version");
        if (string.IsNullOrEmpty(info.Name)) info.Name = info.Id;
    }

    public static List<PackInfo> ListPacks()
    {
        var list = new List<PackInfo>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        EnsurePacksDir();

        // 1. unpacked pack folders
        foreach (var dir in Directory.GetDirectories(PacksDir))
        {
            var id = Path.GetFileName(dir);
            if (!IsSafePackId(id)) continue;
            var pj = Path.Combine(dir, "pack.json");
            if (!File.Exists(pj)) continue;
            var info = new PackInfo();
            info.Id = id;
            info.Dir = dir;
            try
            {
                ReadMeta(File.ReadAllText(pj), info);
                var ringDir = Path.Combine(dir, "ring");
                var ringJson = Path.Combine(ringDir, "ring.json");
                if (File.Exists(ringJson))
                {
                    var m = Regex.Match(File.ReadAllText(ringJson), "\"frames\"\\s*:\\s*(\\d+)");
                    info.RingFrames = m.Success ? int.Parse(m.Groups[1].Value) : Directory.GetFiles(ringDir, "frame-*.png").Length;
                }
                info.SizeBytes = DirSize(dir);
                seen.Add(info.Id);
                list.Add(info);
            }
            catch { }
        }

        // 2. release zips dropped into packs\ (no need to unpack)
        foreach (var zip in Directory.GetFiles(PacksDir, "*.zip"))
        {
            try
            {
                using (var za = ZipFile.OpenRead(zip))
                {
                    var pe = za.Entries.FirstOrDefault(e =>
                    {
                        var parts = e.FullName.Split('/');
                        return parts.Length == 2 &&
                               parts[1].Equals("pack.json", StringComparison.OrdinalIgnoreCase) &&
                               IsSafePackId(parts[0]);
                    });
                    if (pe == null) continue;
                    var id = pe.FullName.Split('/')[0];
                    if (!seen.Add(id)) continue;   // an unpacked folder of the same id wins

                    var info = new PackInfo();
                    info.Id = id;
                    info.ZipPath = zip;
                    try { ReadMeta(EntryText(pe), info); }
                    catch { info.Name = id; info.Version = ""; }

                    var ringEntry = za.Entries.FirstOrDefault(e =>
                        e.FullName.Equals(id + "/ring/ring.json", StringComparison.OrdinalIgnoreCase));
                    if (ringEntry != null)
                    {
                        var m = Regex.Match(EntryText(ringEntry), "\"frames\"\\s*:\\s*(\\d+)");
                        if (m.Success) info.RingFrames = int.Parse(m.Groups[1].Value);
                    }
                    if (info.RingFrames == 0)
                        info.RingFrames = za.Entries.Count(e =>
                            e.FullName.StartsWith(id + "/ring/frame-", StringComparison.OrdinalIgnoreCase) &&
                            e.FullName.EndsWith(".png", StringComparison.OrdinalIgnoreCase));

                    info.SizeBytes = za.Entries.Where(e => e.FullName.StartsWith(id + "/", StringComparison.OrdinalIgnoreCase))
                                               .Sum(e => e.Length);
                    list.Add(info);
                }
            }
            catch { }
        }
        return list.OrderBy(p => p.Name).ToList();
    }

    public static List<PackInfo> ListInstalled(string profile)
    {
        var list = new List<PackInfo>();
        var root = Path.Combine(profile, "audio-archive-packs");
        if (!Directory.Exists(root)) return list;
        foreach (var dir in Directory.GetDirectories(root))
        {
            var pj = Path.Combine(dir, "pack.json");
            if (!File.Exists(pj)) continue;
            var info = new PackInfo();
            info.Id = Path.GetFileName(dir);
            if (!IsSafePackId(info.Id)) continue;
            info.Dir = dir;
            try
            {
                ReadMeta(File.ReadAllText(pj), info);
                var ringDir = Path.Combine(dir, "ring");
                var ringJson = Path.Combine(ringDir, "ring.json");
                if (File.Exists(ringJson))
                {
                    var m = Regex.Match(File.ReadAllText(ringJson), "\"frames\"\\s*:\\s*(\\d+)");
                    info.RingFrames = m.Success ? int.Parse(m.Groups[1].Value) : Directory.GetFiles(ringDir, "frame-*.png").Length;
                }
                info.SizeBytes = DirSize(dir);
                list.Add(info);
            }
            catch { }
        }
        return list.OrderBy(p => p.Name).ToList();
    }

    static string GetStr(Dictionary<string, object> d, string key)
    {
        object v;
        if (d.TryGetValue(key, out v) && v != null) return v.ToString();
        return "";
    }

    public static long DirSize(string dir)
    {
        try { return Directory.GetFiles(dir, "*", SearchOption.AllDirectories).Sum(f => new FileInfo(f).Length); }
        catch { return 0; }
    }

    public static void CopyDir(string src, string dst)
    {
        Directory.CreateDirectory(dst);
        foreach (var f in Directory.GetFiles(src))
            File.Copy(f, Path.Combine(dst, Path.GetFileName(f)), true);
        foreach (var d in Directory.GetDirectories(src))
            CopyDir(d, Path.Combine(dst, Path.GetFileName(d)));
    }

    public static void ExtractZipPack(string zipPath, string id, string dst)
    {
        if (!IsSafePackId(id)) throw new Exception("角色包 id 非法: " + id);
        Directory.CreateDirectory(dst);
        var dstRoot = Path.GetFullPath(dst).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
        using (var za = ZipFile.OpenRead(zipPath))
        {
            var prefix = id + "/";
            foreach (var e in za.Entries)
            {
                if (!e.FullName.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) continue;
                if (e.FullName.EndsWith("/")) continue;
                var rel = e.FullName.Substring(prefix.Length).Replace('/', Path.DirectorySeparatorChar);
                var target = Path.GetFullPath(Path.Combine(dst, rel));
                if (!target.StartsWith(dstRoot, StringComparison.OrdinalIgnoreCase))
                    throw new Exception("角色包 zip 含越界路径: " + e.FullName);
                Directory.CreateDirectory(Path.GetDirectoryName(target));
                e.ExtractToFile(target, true);
            }
        }
    }

    public static bool FoobarRunning()
    {
        return Process.GetProcessesByName("foobar2000").Length > 0;
    }

    public static void CloseFoobar(out string exePath)
    {
        exePath = null;
        var ps = Process.GetProcessesByName("foobar2000");
        if (ps.Length == 0) return;
        try { exePath = ps[0].MainModule.FileName; } catch { }
        foreach (var p in ps) { try { p.CloseMainWindow(); } catch { } }
        foreach (var p in ps) { try { if (!p.WaitForExit(8000)) p.Kill(); } catch { } }
    }

    public static void StartFoobar(string exePath)
    {
        try
        {
            if (!string.IsNullOrEmpty(exePath) && File.Exists(exePath)) Process.Start(exePath);
        }
        catch { }
    }

    public static string Install(string profile, List<PackInfo> packs, bool restart, out string restartExe)
    {
        restartExe = null;
        var log = new StringBuilder();
        log.AppendLine("== RhinE 角色包安装 ==");
        log.AppendLine("配置目录: " + profile);
        log.AppendLine("主题版本: " + ThemeVersion(profile));
        log.AppendLine("时间: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
        log.AppendLine();

        if (!IsThemeDir(profile)) throw new Exception("配置目录里没有 themes\\audio-archive。");
        if (packs == null || packs.Count == 0) throw new Exception("没有选择角色包。");
        foreach (var p in packs)
        {
            if (!IsSafePackId(p.Id)) throw new Exception("角色包 id 非法: " + p.Id);
            if (!p.IsZip && string.IsNullOrEmpty(p.Dir)) throw new Exception("角色包 " + p.Id + " 没有可用来源。");
            if (p.IsZip && !File.Exists(p.ZipPath)) throw new Exception("角色包 zip 已不在: " + p.ZipPath);
        }

        if (FoobarRunning())
        {
            log.AppendLine("关闭 foobar2000 ...");
            CloseFoobar(out restartExe);
        }

        var stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss");
        var backup = Path.Combine(profile, "audio-archive-installer-backup", stamp);
        Directory.CreateDirectory(backup);

        foreach (var rel in PatchFiles)
        {
            var target = Path.Combine(profile, JsRel, rel);
            if (!File.Exists(target)) continue;
            var dst = Path.Combine(backup, "js", rel);
            Directory.CreateDirectory(Path.GetDirectoryName(dst));
            File.Copy(target, dst, true);
            log.AppendLine("备份 " + target);
        }
        var settings = Path.Combine(profile, "audio-archive-settings.json");
        if (File.Exists(settings)) File.Copy(settings, Path.Combine(backup, "audio-archive-settings.json"), true);

        foreach (var rel in PatchFiles)
        {
            var src = Path.Combine(PatchesDir, Path.GetFileName(rel));
            if (!File.Exists(src)) throw new Exception("安装器缺少补丁: " + src);
            var dst = Path.Combine(profile, JsRel, rel);
            Directory.CreateDirectory(Path.GetDirectoryName(dst));
            File.Copy(src, dst, true);
            log.AppendLine("补丁 " + rel);
        }

        var destRoot = Path.Combine(profile, "audio-archive-packs");
        Directory.CreateDirectory(destRoot);
        foreach (var pack in packs)
        {
            var dest = Path.Combine(destRoot, pack.Id);
            if (Directory.Exists(dest))
            {
                var old = Path.Combine(backup, "packs", pack.Id);
                Directory.CreateDirectory(Path.GetDirectoryName(old));
                try { Directory.Move(dest, old); }
                catch
                {
                    if (Directory.Exists(old)) Directory.Delete(old, true);
                    CopyDir(dest, old);
                    Directory.Delete(dest, true);
                }
                log.AppendLine("旧包备份 " + pack.Id);
            }
            if (pack.IsZip)
            {
                ExtractZipPack(pack.ZipPath, pack.Id, dest);
                log.AppendLine("解压角色包 " + pack.Name + " (" + Path.GetFileName(pack.ZipPath) + ") -> " + dest);
            }
            else
            {
                CopyDir(pack.Dir, dest);
                log.AppendLine("安装角色包 " + pack.Name + " -> " + dest);
            }
        }

        foreach (var kv in Markers)
        {
            var f = Path.Combine(profile, JsRel, kv.Key);
            if (!File.Exists(f)) throw new Exception("校验失败，缺少 " + f);
            if (!File.ReadAllText(f).Contains(kv.Value))
                throw new Exception("校验失败: " + kv.Key + " 不含标记 " + kv.Value);
        }
        log.AppendLine();
        log.AppendLine("补丁校验通过 (" + Markers.Count + "/" + Markers.Count + ")");
        foreach (var pack in packs)
        {
            var dest = Path.Combine(destRoot, pack.Id);
            if (!File.Exists(Path.Combine(dest, "pack.json"))) throw new Exception("校验失败: " + pack.Id + " 缺少 pack.json");
            if (pack.RingFrames > 0)
            {
                var n = Directory.GetFiles(Path.Combine(dest, "ring"), "frame-*.png").Length;
                if (n != pack.RingFrames)
                    throw new Exception("校验失败: " + pack.Id + " ring 帧数 " + n + "，应为 " + pack.RingFrames);
            }
            log.AppendLine("角色包校验通过 " + pack.Id + " " + pack.Version);
        }

        log.AppendLine();
        log.AppendLine("备份目录: " + backup);
        log.AppendLine("安装完成。打开 06 外观 → 06 预设 → 角色包，选择刚安装的角色包。");
        File.WriteAllText(Path.Combine(backup, "install-log.txt"), log.ToString(), new UTF8Encoding(true));

        if (restart && !FoobarRunning())
        {
            log.AppendLine("重启 foobar2000 ...");
            StartFoobar(restartExe);
        }
        return log.ToString();
    }

    public static string Uninstall(string profile, List<PackInfo> packs, out string restartExe)
    {
        restartExe = null;
        var log = new StringBuilder();
        log.AppendLine("== 删除已安装角色包 ==");
        log.AppendLine("配置目录: " + profile);
        log.AppendLine("时间: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
        log.AppendLine();
        if (!IsThemeDir(profile)) throw new Exception("配置目录里没有 themes\\audio-archive。");
        if (packs == null || packs.Count == 0) throw new Exception("没有选择要删除的角色包。");

        if (FoobarRunning())
        {
            log.AppendLine("关闭 foobar2000 ...");
            CloseFoobar(out restartExe);
        }

        var stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss");
        var backup = Path.Combine(profile, "audio-archive-installer-backup", stamp + "-uninstall");
        Directory.CreateDirectory(backup);

        var root = Path.Combine(profile, "audio-archive-packs");
        var settingsFile = Path.Combine(profile, "audio-archive-settings.json");
        string active = "";
        try
        {
            if (File.Exists(settingsFile))
            {
                var d = new JavaScriptSerializer().Deserialize<Dictionary<string, object>>(File.ReadAllText(settingsFile));
                active = GetStr(d, "pack");
                File.Copy(settingsFile, Path.Combine(backup, "audio-archive-settings.json"), true);
            }
        }
        catch { }

        foreach (var pack in packs)
        {
            var dir = Path.Combine(root, pack.Id);
            if (!Directory.Exists(dir)) { log.AppendLine("跳过（不存在）: " + pack.Id); continue; }
            var dest = Path.Combine(backup, "packs", pack.Id);
            Directory.CreateDirectory(Path.GetDirectoryName(dest));
            try { Directory.Move(dir, dest); }
            catch
            {
                if (Directory.Exists(dest)) Directory.Delete(dest, true);
                CopyDir(dir, dest);
                Directory.Delete(dir, true);
            }
            log.AppendLine("已删除 " + pack.Name + " " + pack.Version + " -> " + dest);
            if (string.Equals(active, pack.Id, StringComparison.OrdinalIgnoreCase))
                log.AppendLine("注意：这是当前正在使用的角色包；重启后在 06 外观 → 06 预设 → 角色包 重新选一个。");
        }

        log.AppendLine();
        log.AppendLine("备份目录: " + backup);
        log.AppendLine("需要恢复时，把 backup\\packs\\<包名> 整个目录复制回 audio-archive-packs 即可。");
        File.WriteAllText(Path.Combine(backup, "uninstall-log.txt"), log.ToString(), new UTF8Encoding(true));
        return log.ToString();
    }

    public static string LatestBackup(string profile)
    {
        var root = Path.Combine(profile, "audio-archive-installer-backup");
        if (!Directory.Exists(root)) return null;
        // 卸载备份（*-uninstall）里只有 packs、没有 js，不能拿来还原主题脚本。
        return Directory.GetDirectories(root)
            .Where(d => Directory.Exists(Path.Combine(d, "js")))
            .OrderByDescending(d => Path.GetFileName(d), StringComparer.Ordinal)
            .FirstOrDefault();
    }

    public static string RestoreLatest(string profile)
    {
        var backup = LatestBackup(profile);
        if (backup == null) throw new Exception("没有找到包含主题脚本的安装备份（卸载备份不参与还原）。");
        var log = new StringBuilder();
        log.AppendLine("从备份还原: " + backup);
        var jsBackup = Path.Combine(backup, "js");
        if (Directory.Exists(jsBackup))
        {
            foreach (var f in Directory.GetFiles(jsBackup, "*", SearchOption.AllDirectories))
            {
                var rel = f.Substring(jsBackup.Length).TrimStart('\\');
                var dst = Path.Combine(profile, JsRel, rel);
                Directory.CreateDirectory(Path.GetDirectoryName(dst));
                File.Copy(f, dst, true);
                log.AppendLine("还原 " + rel);
            }
        }
        var st = Path.Combine(backup, "audio-archive-settings.json");
        if (File.Exists(st)) File.Copy(st, Path.Combine(profile, "audio-archive-settings.json"), true);
        log.AppendLine("还原完成。角色包目录没有改动；如果装过新包，可在 06 外观 里切换。");
        return log.ToString();
    }
}

sealed class WheelScrollFilter : IMessageFilter
{
    readonly MainForm form;

    public WheelScrollFilter(MainForm form) { this.form = form; }

    public bool PreFilterMessage(ref Message m)
    {
        if (m.Msg != 0x020A) return false;                  // WM_MOUSEWHEEL
        var source = Control.FromHandle(m.HWnd);
        if (source == null || source.FindForm() != form) return false;
        long lp = m.LParam.ToInt64();
        var screenPoint = new Point((short)(lp & 0xFFFF), (short)((lp >> 16) & 0xFFFF));
        int delta = (short)((m.WParam.ToInt64() >> 16) & 0xFFFF);
        return form.ScrollByWheel(screenPoint, delta, source);
    }
}

public class MainForm : Form
{
    TextBox profileBox;
    Label statusLabel;
    CheckedListBox packList;
    CheckedListBox installedList;
    TextBox logBox;
    CheckBox restartBox;
    Button installBtn, restoreBtn, openBtn, exitBtn, detectBtn, browseBtn, deleteBtn, installedRefreshBtn;
    FileSystemWatcher watcher;
    Timer refreshTimer;
    Panel scrollPanel;
    WheelScrollFilter wheelFilter;

    public MainForm()
    {
        Text = "RhinE 角色包安装器";
        // 留够放竖向滚动条和底部边距的空间；窗口再缩小时由 scrollPanel 自动滚动。
        ClientSize = new Size(820, 820);
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Microsoft YaHei UI", 9F);
        BackColor = Color.FromArgb(246, 247, 250);
        AllowDrop = true;

        var title = new Label();
        title.Text = "RhinE 角色包安装器";
        title.Font = new Font("Microsoft YaHei UI", 16F, FontStyle.Bold);
        title.ForeColor = Color.FromArgb(30, 34, 44);
        title.AutoSize = true; title.Location = new Point(22, 16);
        Controls.Add(title);

        var sub = new Label();
        sub.Text = "把角色包 zip 拖进 packs 文件夹（或拖到本窗口），安装器会自动识别。";
        sub.ForeColor = Color.FromArgb(100, 106, 120);
        sub.AutoSize = true; sub.Location = new Point(24, 52);
        Controls.Add(sub);

        var lbl = new Label();
        lbl.Text = "foobar2000 配置目录"; lbl.AutoSize = true; lbl.Location = new Point(24, 92);
        Controls.Add(lbl);

        profileBox = new TextBox();
        profileBox.Location = new Point(24, 114); profileBox.Width = 600;
        Controls.Add(profileBox);

        browseBtn = new Button();
        browseBtn.Text = "浏览…"; browseBtn.Location = new Point(632, 112); browseBtn.Width = 72;
        browseBtn.Click += delegate { BrowseProfile(); };
        Controls.Add(browseBtn);

        detectBtn = new Button();
        detectBtn.Text = "自动检测"; detectBtn.Location = new Point(710, 112); detectBtn.Width = 76;
        detectBtn.Click += delegate { DetectProfile(); };
        Controls.Add(detectBtn);

        statusLabel = new Label();
        statusLabel.Location = new Point(24, 146); statusLabel.Width = 760; statusLabel.Height = 36;
        statusLabel.ForeColor = Color.FromArgb(80, 86, 100);
        Controls.Add(statusLabel);

        var packLabel = new Label();
        packLabel.Text = "选择要安装的角色包（安装器会同时安装 " + Core.PatchFiles.Length + " 个主题补丁）";
        packLabel.AutoSize = true; packLabel.Location = new Point(24, 188);
        Controls.Add(packLabel);

        packList = new CheckedListBox();
        packList.Location = new Point(24, 224); packList.Width = 762; packList.Height = 190;
        packList.CheckOnClick = true;
        packList.Font = new Font("Microsoft YaHei UI", 9F);
        packList.IntegralHeight = false;
        Controls.Add(packList);

        var installedLabel = new Label();
        installedLabel.Text = "已安装角色包（配置目录，删除会先移到备份）";
        installedLabel.AutoSize = true; installedLabel.Location = new Point(24, 424);
        Controls.Add(installedLabel);

        installedList = new CheckedListBox();
        installedList.Location = new Point(24, 448); installedList.Width = 762; installedList.Height = 150;
        installedList.CheckOnClick = true;
        installedList.Font = new Font("Microsoft YaHei UI", 9F);
        installedList.IntegralHeight = false;
        Controls.Add(installedList);

        deleteBtn = new Button();
        deleteBtn.Text = "删除所选"; deleteBtn.Location = new Point(24, 606); deleteBtn.Width = 130; deleteBtn.Height = 34;
        deleteBtn.Click += delegate { DeleteSelected(); };
        Controls.Add(deleteBtn);

        installedRefreshBtn = new Button();
        installedRefreshBtn.Text = "刷新已安装"; installedRefreshBtn.Location = new Point(166, 606); installedRefreshBtn.Width = 110; installedRefreshBtn.Height = 34;
        installedRefreshBtn.Click += delegate { RefreshInstalled(); };
        Controls.Add(installedRefreshBtn);

        restartBox = new CheckBox();
        restartBox.Text = "安装完成后重启 foobar2000";
        restartBox.Checked = true;
        restartBox.AutoSize = true;
        restartBox.Location = new Point(24, 650);
        Controls.Add(restartBox);

        installBtn = new Button();
        installBtn.Text = "安装所选"; installBtn.Location = new Point(24, 680); installBtn.Width = 130; installBtn.Height = 34;
        installBtn.BackColor = Color.FromArgb(45, 48, 58); installBtn.ForeColor = Color.White;
        installBtn.FlatStyle = FlatStyle.Flat; installBtn.FlatAppearance.BorderSize = 0;
        installBtn.Click += delegate { InstallSelected(); };
        Controls.Add(installBtn);

        restoreBtn = new Button();
        restoreBtn.Text = "还原最近备份"; restoreBtn.Location = new Point(166, 680); restoreBtn.Width = 130; restoreBtn.Height = 34;
        restoreBtn.Click += delegate { Restore(); };
        Controls.Add(restoreBtn);

        openBtn = new Button();
        openBtn.Text = "打开角色目录"; openBtn.Location = new Point(308, 680); openBtn.Width = 140; openBtn.Height = 34;
        openBtn.Click += delegate { OpenPacksDir(); };
        Controls.Add(openBtn);

        exitBtn = new Button();
        exitBtn.Text = "退出"; exitBtn.Location = new Point(686, 680); exitBtn.Width = 100; exitBtn.Height = 34;
        exitBtn.Click += delegate { Close(); };
        Controls.Add(exitBtn);

        logBox = new TextBox();
        logBox.Location = new Point(24, 726); logBox.Width = 762; logBox.Height = 76;
        logBox.Multiline = true; logBox.ReadOnly = true; logBox.ScrollBars = ScrollBars.Vertical;
        logBox.BackColor = Color.White;
        logBox.AllowDrop = true;
        logBox.DragEnter += Form_DragEnter;
        logBox.DragDrop += Form_DragDrop;
        Controls.Add(logBox);

        // 所有控件放进 AutoScroll 面板：窗口变矮时出现滚动条，底部按钮和日志仍可到达。
        scrollPanel = new Panel();
        scrollPanel.Dock = DockStyle.Fill;
        scrollPanel.AutoScroll = true;
        scrollPanel.AutoScrollMinSize = new Size(0, 812);
        scrollPanel.BackColor = BackColor;
        scrollPanel.AllowDrop = true;
        scrollPanel.DragEnter += Form_DragEnter;
        scrollPanel.DragDrop += Form_DragDrop;
        var content = new List<Control>();
        foreach (Control c in Controls) content.Add(c);
        Controls.Clear();
        scrollPanel.Controls.AddRange(content.ToArray());
        Controls.Add(scrollPanel);

        wheelFilter = new WheelScrollFilter(this);
        Application.AddMessageFilter(wheelFilter);

        DragEnter += Form_DragEnter;
        DragDrop += Form_DragDrop;

        Load += delegate
        {
            DetectProfile();
            RefreshPacks();
            RefreshInstalled();
            StartWatcher();
        };
        FormClosing += delegate { if (watcher != null) watcher.EnableRaisingEvents = false; };
        FormClosed += delegate { Application.RemoveMessageFilter(wheelFilter); };
    }

    // 鼠标滚轮按指针位置处理：内层可滚动控件（日志/列表）自己持有焦点且还能滚时，交给它；
    // 否则滚动整个安装器页面，所以窗口变矮后指针在空白处、按钮或列表上都能上下滚。
    internal bool ScrollByWheel(Point screenPoint, int delta, Control source)
    {
        if (scrollPanel == null || delta == 0 || !scrollPanel.VerticalScroll.Visible) return false;
        if (source == logBox && logBox.RectangleToScreen(logBox.ClientRectangle).Contains(screenPoint) && CanScrollLog(delta)) return false;
        if (source == packList && packList.RectangleToScreen(packList.ClientRectangle).Contains(screenPoint) && CanScrollList(packList, delta)) return false;
        if (source == installedList && installedList.RectangleToScreen(installedList.ClientRectangle).Contains(screenPoint) && CanScrollList(installedList, delta)) return false;

        int notches = delta / 120;
        if (notches == 0) return false;
        int lines = SystemInformation.MouseWheelScrollLines;
        int step = lines > 0 ? Math.Max(32, lines * 32) : Math.Max(96, scrollPanel.ClientSize.Height - 48);
        int current = -scrollPanel.AutoScrollPosition.Y;
        int max = Math.Max(0, scrollPanel.DisplayRectangle.Height - scrollPanel.ClientSize.Height);
        int next = Math.Max(0, Math.Min(max, current - notches * step));
        if (next == current) return false;
        scrollPanel.AutoScrollPosition = new Point(0, next);
        return true;
    }

    bool CanScrollList(ListBox list, int delta)
    {
        if (list.Items.Count == 0 || !list.IsHandleCreated) return false;
        int visible = Math.Max(1, list.ClientSize.Height / Math.Max(1, list.ItemHeight));
        int top = list.TopIndex;
        return delta < 0 ? top + visible < list.Items.Count : top > 0;
    }

    bool CanScrollLog(int delta)
    {
        if (!logBox.IsHandleCreated) return false;
        int first = logBox.GetLineFromCharIndex(logBox.GetCharIndexFromPosition(new Point(1, 1)));
        int total = logBox.GetLineFromCharIndex(logBox.TextLength) + 1;
        int visible = Math.Max(1, logBox.ClientSize.Height / Math.Max(1, logBox.Font.Height));
        return delta < 0 ? first + visible < total : first > 0;
    }

    void Form_DragEnter(object sender, DragEventArgs e)
    {
        if (e.Data.GetDataPresent(DataFormats.FileDrop)) e.Effect = DragDropEffects.Copy;
    }

    void Form_DragDrop(object sender, DragEventArgs e)
    {
        if (!e.Data.GetDataPresent(DataFormats.FileDrop)) return;
        Core.EnsurePacksDir();
        foreach (var p in (string[])e.Data.GetData(DataFormats.FileDrop))
        {
            try
            {
                if (Directory.Exists(p))
                {
                    var dest = Path.Combine(Core.PacksDir, Path.GetFileName(p));
                    if (!Directory.Exists(dest)) Core.CopyDir(p, dest);
                }
                else if (File.Exists(p) && Path.GetExtension(p).Equals(".zip", StringComparison.OrdinalIgnoreCase))
                {
                    File.Copy(p, Path.Combine(Core.PacksDir, Path.GetFileName(p)), true);
                }
            }
            catch (Exception ex) { Log("拖入失败: " + ex.Message); }
        }
        RefreshPacks();
    }

    void StartWatcher()
    {
        try
        {
            Core.EnsurePacksDir();
            refreshTimer = new Timer();
            refreshTimer.Interval = 600;
            refreshTimer.Tick += delegate { refreshTimer.Stop(); RefreshPacks(); };
            watcher = new FileSystemWatcher(Core.PacksDir);
            watcher.IncludeSubdirectories = false;
            watcher.EnableRaisingEvents = true;
            watcher.Created += delegate { refreshTimer.Stop(); refreshTimer.Start(); };
            watcher.Changed += delegate { refreshTimer.Stop(); refreshTimer.Start(); };
            watcher.Deleted += delegate { refreshTimer.Stop(); refreshTimer.Start(); };
            watcher.Renamed += delegate { refreshTimer.Stop(); refreshTimer.Start(); };
        }
        catch { }
    }

    void RefreshInstalled()
    {
        installedList.Items.Clear();
        var packs = Core.ListInstalled(profileBox.Text.Trim());
        foreach (var p in packs) installedList.Items.Add(p, false);
        if (packs.Count == 0) Log("配置目录里还没有已安装的角色包。");
        else Log("已安装 " + packs.Count + " 个角色包。");
    }

    void DeleteSelected()
    {
        var packs = installedList.CheckedItems.Cast<Core.PackInfo>().ToList();
        if (packs.Count == 0) { MessageBox.Show(this, "请先勾选要删除的已安装角色包。", "提示"); return; }
        var profile = profileBox.Text.Trim();
        if (!Core.IsThemeDir(profile))
        {
            MessageBox.Show(this, "配置目录无效：没有 themes\\audio-archive。", "无法删除", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }
        if (MessageBox.Show(this, "将删除:\r\n" + string.Join("\r\n", packs.Select(p => "· " + p.Name + " " + p.Version).ToArray()) +
            "\r\n\r\n删除的包会先移到安装备份目录，可以手动恢复。继续？", "确认删除", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        if (Core.FoobarRunning())
        {
            var r = MessageBox.Show(this, "删除前需要关闭 foobar2000，是否现在关闭？", "关闭播放器", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (r != DialogResult.Yes) return;
        }
        try
        {
            string exe;
            var log = Core.Uninstall(profile, packs, out exe);
            Log(log);
            RefreshInstalled();
            MessageBox.Show(this, "已删除所选角色包。\r\n\r\n需要恢复时，从 audio-archive-installer-backup 里的 packs 目录复制回去即可。", "完成", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            Log("错误: " + ex.Message);
            MessageBox.Show(this, "删除失败：\r\n" + ex.Message, "失败", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    void BrowseProfile()
    {
        using (var d = new FolderBrowserDialog())
        {
            d.Description = "选择 foobar2000 的配置目录（包含 themes\\audio-archive）";
            if (Directory.Exists(profileBox.Text)) d.SelectedPath = profileBox.Text;
            if (d.ShowDialog(this) == DialogResult.OK)
            {
                profileBox.Text = d.SelectedPath;
                CheckTheme();
            }
        }
    }

    void DetectProfile()
    {
        profileBox.Text = Core.DefaultProfile();
        CheckTheme();
    }

    void CheckTheme()
    {
        string msg;
        var state = Core.ValidateTheme(profileBox.Text, out msg);
        statusLabel.Text = msg;
        if (state == "ok") statusLabel.ForeColor = Color.FromArgb(20, 130, 80);
        else if (state == "warn") statusLabel.ForeColor = Color.FromArgb(180, 120, 20);
        else statusLabel.ForeColor = Color.FromArgb(180, 40, 40);
        Log("检测: " + msg);
    }

    void RefreshPacks()
    {
        packList.Items.Clear();
        var packs = Core.ListPacks();
        if (packs.Count == 0)
        {
            Log("还没有角色包。把角色包的发布 zip 放进 packs 文件夹，或直接拖到本窗口。");
            return;
        }
        foreach (var p in packs) packList.Items.Add(p, true);
        Log("找到 " + packs.Count + " 个角色包。");
    }

    void InstallSelected()
    {
        var packs = packList.CheckedItems.Cast<Core.PackInfo>().ToList();
        if (packs.Count == 0) { MessageBox.Show(this, "请至少勾选一个角色包。", "提示"); return; }
        var profile = profileBox.Text.Trim();
        if (!Core.IsThemeDir(profile))
        {
            MessageBox.Show(this, "配置目录无效：没有 themes\\audio-archive。", "无法安装", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }
        if (Core.FoobarRunning())
        {
            var r = MessageBox.Show(this, "安装需要先关闭 foobar2000，是否现在关闭？", "关闭播放器", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (r != DialogResult.Yes) return;
        }
        var confirm = MessageBox.Show(this, "将安装:\r\n" + string.Join("\r\n", packs.Select(p => "· " + p.Name + " " + p.Version).ToArray()) +
            "\r\n\r\n主题补丁会备份后覆盖，继续？", "确认安装", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
        if (confirm != DialogResult.Yes) return;

        installBtn.Enabled = false;
        try
        {
            string restartExe;
            var log = Core.Install(profile, packs, restartBox.Checked, out restartExe);
            Log(log);
            MessageBox.Show(this, "安装完成。\r\n\r\n打开 06 外观 → 06 预设 → 角色包，选择刚安装的角色包。", "完成", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            Log("错误: " + ex.Message);
            MessageBox.Show(this, "安装失败：\r\n" + ex.Message, "失败", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            installBtn.Enabled = true;
        }
    }

    void Restore()
    {
        var profile = profileBox.Text.Trim();
        try
        {
            if (MessageBox.Show(this, "将用最近一次安装备份还原 " + Core.PatchFiles.Length + " 个主题 js 和设置，继续？", "还原", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            if (Core.FoobarRunning())
            {
                var r = MessageBox.Show(this, "还原前需要关闭 foobar2000，是否现在关闭？", "关闭播放器", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (r != DialogResult.Yes) return;
                string exe;
                Core.CloseFoobar(out exe);
            }
            Log(Core.RestoreLatest(profile));
            MessageBox.Show(this, "已还原最近备份。重新启动 foobar2000 生效。", "完成");
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "还原失败：\r\n" + ex.Message, "失败", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    void OpenPacksDir()
    {
        try
        {
            Core.EnsurePacksDir();
            Process.Start("explorer.exe", Core.PacksDir);
        }
        catch { }
    }

    void Log(string s)
    {
        logBox.AppendText("[" + DateTime.Now.ToString("HH:mm:ss") + "] " + s.Replace("\r\n", "\r\n    ") + "\r\n");
    }
}

static class Program
{
    [STAThread]
    static void Main(string[] args)
    {
        if (args.Length > 0 && RunCli(args)) return;
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new MainForm());
    }

    static bool RunCli(string[] args)
    {
        try
        {
            if (args[0] == "--selftest" && args.Length >= 3)
            {
                var sb = new StringBuilder();
                var profile = args[1];
                sb.AppendLine("profile=" + profile);
                sb.AppendLine("theme=" + Core.IsThemeDir(profile));
                sb.AppendLine("version=" + Core.ThemeVersion(profile));
                string msg;
                sb.AppendLine("validate=" + Core.ValidateTheme(profile, out msg) + " " + msg);
                foreach (var p in Core.ListPacks())
                    sb.AppendLine("pack=" + p.Id + "|" + p.Name + "|" + p.Version + "|frames=" + p.RingFrames + "|mb=" + (p.SizeBytes / 1048576.0).ToString("0.0") + "|zip=" + p.IsZip);
                foreach (var kv in Core.Markers)
                {
                    // 检查 profile 里实际生效的主题脚本，而不是安装器自带的 patches\\。
                    var f = Path.Combine(profile, Core.JsRel, kv.Key);
                    sb.AppendLine("patch=" + Path.GetFileName(kv.Key) + "|exists=" + File.Exists(f) + "|marker=" + (File.Exists(f) && File.ReadAllText(f).Contains(kv.Value)));
                }
                File.WriteAllText(args[2], sb.ToString(), new UTF8Encoding(true));
                return true;
            }
            if (args[0] == "--install" && args.Length >= 4)
            {
                var profile = args[1];
                var ids = args[2].Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
                var all = Core.ListPacks();
                var packs = all.Where(p => ids.Contains(p.Id)).ToList();
                if (packs.Count == 0) { File.WriteAllText(args[3], "no matching packs"); return true; }
                string exe;
                var log = Core.Install(profile, packs, false, out exe);
                File.WriteAllText(args[3], log, new UTF8Encoding(true));
                return true;
            }
            if (args[0] == "--uninstall" && args.Length >= 4)
            {
                var profile = args[1];
                var ids = args[2].Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
                var packs = Core.ListInstalled(profile).Where(p => ids.Contains(p.Id)).ToList();
                if (packs.Count == 0) { File.WriteAllText(args[3], "no matching installed packs"); return true; }
                string exe;
                File.WriteAllText(args[3], Core.Uninstall(profile, packs, out exe), new UTF8Encoding(true));
                return true;
            }
            if (args[0] == "--restore" && args.Length >= 3)
            {
                File.WriteAllText(args[2], Core.RestoreLatest(args[1]), new UTF8Encoding(true));
                return true;
            }
        }
        catch (Exception ex)
        {
            try { File.WriteAllText(args[args.Length - 1], "ERROR: " + ex.ToString()); } catch { }
            return true;
        }
        return false;
    }
}
