using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Win32.SafeHandles;
using ElansAddonHub.Services;

namespace ElansAddonHub.Lodge
{
    // Shared files (Lodge server 2.14, feature "files"): the rules that need no network. The server checks everything again; checking here first
    // just spares an upload that would be refused. Mirrors server/Lodge.Server/FilesModule.cs (FileRules).
    public static class LodgeFiles
    {
        public static bool IsZipName(string path) => Elans.Shared.DangerousFiles.Extension(Path.GetFileName(path ?? "")) == "zip";

        // why a file can't be an addon, and what to do: only zips are unpacked on members' PCs (the one archive reader we trust there - .NET's
        // own, with our checks on top); other archives are named so the uploader knows to zip the addon folder instead
        static readonly string[] OtherArchives = { "rar", "7z", "gz", "tgz", "tar", "bz2", "xz", "zst", "cab", "arj", "lzh" };
        public static string NotZipHint(string fileName)
        {
            var ext = Elans.Shared.DangerousFiles.Extension(Path.GetFileName(fileName ?? ""));
            if (Array.IndexOf(OtherArchives, ext) >= 0)
                return "This is a ." + ext + " - only a .zip can be an addon (it's the one kind of archive members' PCs unpack). To share an addon, zip its folder instead: in Explorer, "
                    + "right-click the addon's folder (the one with the .toc in it) and choose Compress to ZIP file.";
            return "Only a .zip of addon folders can be an addon" + (ext.Length > 0 ? " - this file is a ." + ext : "") + ".";
        }

        // 2.33 cover pictures: the type by the file's own first bytes (png, jpg, gif, webp), null = not one of them
        public static string PictureType(string file)
        {
            try
            {
                var h = new byte[12];
                using (var fs = File.OpenRead(file)) if (fs.Read(h, 0, 12) < 12) return null;
                if (h[0] == 0x89 && h[1] == 0x50 && h[2] == 0x4E && h[3] == 0x47) return "png";
                if (h[0] == 0xFF && h[1] == 0xD8 && h[2] == 0xFF) return "jpg";
                if (h[0] == 0x47 && h[1] == 0x49 && h[2] == 0x46 && h[3] == 0x38) return "gif";
                if (h[0] == 0x52 && h[1] == 0x49 && h[2] == 0x46 && h[3] == 0x46 && h[8] == 0x57 && h[9] == 0x45 && h[10] == 0x42 && h[11] == 0x50) return "webp";
            }
            catch { }
            return null;
        }

        // decoded once, small (decodeWidth px wide), frozen; null when it can't be read
        public static System.Windows.Media.ImageSource LoadPicture(string file, int decodeWidth)
        {
            try
            {
                var bi = new System.Windows.Media.Imaging.BitmapImage();
                bi.BeginInit();
                bi.CacheOption = System.Windows.Media.Imaging.BitmapCacheOption.OnLoad;
                bi.CreateOptions = System.Windows.Media.Imaging.BitmapCreateOptions.IgnoreColorProfile;
                bi.DecodePixelWidth = decodeWidth;
                bi.UriSource = new Uri(file);
                bi.EndInit();
                bi.Freeze();
                return bi;
            }
            catch { return null; }
        }
        public static readonly Version Server = new Version(2, 14, 0);

        // 3.1.1: the one list (Elans.Shared.DangerousFiles) - the same types are refused for an upload and warned about before a download / save
        public static IReadOnlyCollection<string> Blocked => Elans.Shared.DangerousFiles.Extensions;

        public const int MaxNameChars = 60, MaxNoteChars = 200, KeptVersions = 3;

        // the last extension, trailing dots and spaces ignored ("setup.exe. " is setup.exe on Windows)
        public static string Extension(string name)
        {
            name = (name ?? "").Trim(' ', '.', '\t');
            var dot = name.LastIndexOf('.');
            var slash = name.LastIndexOfAny(new[] { '/', '\\' });
            return dot > slash && dot >= 0 ? name.Substring(dot + 1).Trim().ToLowerInvariant() : "";
        }

        public static bool IsBlockedName(string name) => Elans.Shared.DangerousFiles.IsDangerous(name);


        // ---- opening a file the lodge sent: by its REAL extension, never by the MIME type the server claims (a hostile server can call a program "image/png").
        // Only pictures, text and PDF open from the chat; a zip, a program, a script, a shortcut or anything unknown is never handed to the shell.
        public static readonly HashSet<string> ImageExtensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "png", "jpg", "jpeg", "gif", "webp", "bmp" };
        public static readonly HashSet<string> OpenExtensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "png", "jpg", "jpeg", "gif", "webp", "bmp", "txt", "pdf" };

        public static bool IsImageName(string name) => ImageExtensions.Contains(Extension(name));

        // ---- a pasted picture (Ctrl+V in the chat): saved as PNG, but a big one (a full-screen game shot is often 8+ MB as PNG, over
        // FileVM.AutoImageMax, so it showed as a download card) is saved as a JPEG instead, which shows in the chat. Small pastes stay PNG
        // so text stays sharp. Only the copy that is sent changes; nothing the user owns is touched. Returns the path to share.
        public const long PasteJpegOver = 2L * 1024 * 1024;
        public const int PasteJpegQuality = 90;

        public static string SavePastedImage(System.Windows.Media.Imaging.BitmapSource img, string dir, DateTime now)
        {
            var stem = Path.Combine(dir, $"pasted-{now:yyyyMMdd-HHmmss}");
            var png = stem + ".png";
            var enc = new System.Windows.Media.Imaging.PngBitmapEncoder();
            enc.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(img));
            using (var fs = File.Create(png)) enc.Save(fs);
            if (new FileInfo(png).Length <= PasteJpegOver) return png;
            var jpg = stem + ".jpg";
            var jenc = new System.Windows.Media.Imaging.JpegBitmapEncoder { QualityLevel = PasteJpegQuality };
            jenc.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(img));
            using (var fs = File.Create(jpg)) jenc.Save(fs);
            if (new FileInfo(jpg).Length >= new FileInfo(png).Length) { File.Delete(jpg); return png; }   // JPEG no smaller: keep the PNG
            File.Delete(png);
            return jpg;
        }
        public static bool CanOpenDirectly(string pathOrName) => !string.IsNullOrEmpty(pathOrName) && !IsBlockedName(pathOrName) && OpenExtensions.Contains(Extension(pathOrName));

        // true = handed to the shell. False when the extension is not on the list (nothing is started) or Windows could not open it.
        public static bool TryOpen(string path)
        {
            if (!CanOpenDirectly(path)) { Util.Log("files: not opening a file with extension ." + Extension(path) + " from the chat"); return false; }
            try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(path) { UseShellExecute = true }); return true; }
            catch (Exception) { return false; }
        }

        public static bool UnsafeEntryPath(string path) => Elans.Shared.ZipCheck.UnsafeEntryPath(path);

        // null = fine. Lists a zip's entries (and those of a zip inside it), never extracts: the server's check (Elans.Shared.ZipCheck).
        public static string CheckZip(string path)
        {
            try
            {
                using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
                {
                    var why = Elans.Shared.ZipCheck.Check(fs);
                    return why != null && why.StartsWith("The zip contains a program") ? why + " - those can't be shared here" : why;
                }
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { return "Couldn't read that file"; }
        }

        // why this file can't be uploaded (null = go ahead): the same refusals the server would give, in friendly words
        public static string CheckUpload(string path, int maxMb)
        {
            try
            {
                if (string.IsNullOrEmpty(path) || !File.Exists(path)) return "Pick a file first";
                var name = Path.GetFileName(path);
                if (IsBlockedName(name)) return "Programs and scripts (." + Extension(name) + ") can't be shared here";
                var len = new FileInfo(path).Length;
                if (len <= 0) return "That file is empty";
                if (len > maxMb * 1024L * 1024L) return "That file is larger than " + maxMb + " MB";
                if (Extension(name) == "zip") return CheckZip(path);
                return null;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { return "Couldn't read that file"; }
        }

        public static string Sha256(string path)
        {
            using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 81920))
            using (var h = SHA256.Create()) return Hex(h.ComputeHash(fs));
        }

        public static string Hex(byte[] b) => string.Concat(b.Select(x => x.ToString("x2")));

        public static string Size(long bytes)
        {
            if (bytes < 1024) return bytes + " B";
            if (bytes < 1024 * 1024) return (bytes / 1024.0).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) + " KB";
            return (bytes / 1048576.0).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) + " MB";
        }

        public static string Stamp(long ms) =>
            new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddMilliseconds(ms).ToLocalTime().ToString("d MMM HH:mm", System.Globalization.CultureInfo.InvariantCulture);

        // "Updated" when this PC saved this slot before and the lodge's newest differs from what it saved; "New" when it never saved it
        public static string Badge(SlotVersionInfo newest, SavedRecord saved)
        {
            if (newest == null) return "";
            if (saved == null) return "New";
            return string.Equals(saved.Sha, newest.Sha256, StringComparison.OrdinalIgnoreCase) ? "" : "Updated";
        }

        public static string NoticeText(string action, string by, string name, int v)
        {
            switch (action)
            {
                case "new": return by + " added " + name + " (v" + v + ")";
                case "version": return by + " updated " + name + " (v" + v + ")";
                case "rollback": return by + " rolled " + name + " back to v" + v;
                case "delete": /* not-a-lodge-type: a files.changed action */ return by + " removed " + name;
                default: return null;
            }
        }

        // ---- Downloads folder (a Save-as dialog starts here)
        [DllImport("shell32.dll")]
        static extern int SHGetKnownFolderPath([MarshalAs(UnmanagedType.LPStruct)] Guid id, uint flags, IntPtr token, out IntPtr path);

        public static string DownloadsFolder()
        {
            try
            {
                if (SHGetKnownFolderPath(new Guid("374DE290-123F-4565-9164-39C4925E467B"), 0, IntPtr.Zero, out var p) == 0)
                {
                    var s = Marshal.PtrToStringUni(p);
                    Marshal.FreeCoTaskMem(p);
                    if (!string.IsNullOrEmpty(s) && Directory.Exists(s)) return s;
                }
            }
            catch { }
            var fallback = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
            return Directory.Exists(fallback) ? fallback : Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        }

        // ---- Mark of the Web: the Zone.Identifier alternate data stream with ZoneId=3 (Internet), so Windows treats the file as downloaded
        // (SmartScreen, Office protected view). .NET Framework refuses a ':' in a path, hence CreateFile directly.
        const uint GenericRead = 0x80000000, GenericWrite = 0x40000000, CreateAlways = 2, OpenExisting = 3, ShareRead = 1, ShareWrite = 2;

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        static extern SafeFileHandle CreateFileW(string name, uint access, uint share, IntPtr security, uint disposition, uint flags, IntPtr template);

        public static bool MarkOfTheWeb(string file)
        {
            try
            {
                using (var h = CreateFileW(Path.GetFullPath(file) + ":Zone.Identifier", GenericWrite, ShareRead, IntPtr.Zero, CreateAlways, 0x80, IntPtr.Zero))
                {
                    if (h.IsInvalid) return false;
                    using (var fs = new FileStream(h, FileAccess.Write))
                    {
                        var b = Encoding.ASCII.GetBytes("[ZoneTransfer]\r\nZoneId=3\r\n");
                        fs.Write(b, 0, b.Length);
                    }
                }
                return true;
            }
            catch (Exception e) { Util.Log("files: could not mark the download (" + e.GetType().Name + ")"); return false; }
        }

        // the ZoneId of a file, -1 when it has none
        public static int ZoneId(string file)
        {
            try
            {
                using (var h = CreateFileW(Path.GetFullPath(file) + ":Zone.Identifier", GenericRead, ShareRead | ShareWrite, IntPtr.Zero, OpenExisting, 0x80, IntPtr.Zero))
                {
                    if (h.IsInvalid) return -1;
                    using (var fs = new FileStream(h, FileAccess.Read))
                    using (var r = new StreamReader(fs, Encoding.ASCII))
                        foreach (var line in r.ReadToEnd().Split('\n'))
                            if (line.Trim().StartsWith("ZoneId=") && int.TryParse(line.Trim().Substring(7), out var z)) return z;
                }
            }
            catch { }
            return -1;
        }
    }

    // what this PC last saved of a slot (kept in the Outpost's own data folder, per lodge)
    public sealed class SavedRecord { public int V; public string Sha; }

    public sealed class SavedFiles
    {
        readonly string path, tag;
        Dictionary<string, SavedRecord> map;

        public SavedFiles(string server, string dataDir = null)
        {
            path = Path.Combine(dataDir ?? Util.DataDir, "files-saved.txt");
            tag = "server\t" + (server ?? "");
        }

        Dictionary<string, SavedRecord> Map()
        {
            if (map != null) return map;
            map = new Dictionary<string, SavedRecord>(StringComparer.Ordinal);
            try
            {
                if (File.Exists(path))
                {
                    var lines = File.ReadAllLines(path);
                    if (lines.Length > 0 && lines[0] == tag)
                        foreach (var l in lines.Skip(1))
                        {
                            var p = l.Split('\t');
                            if (p.Length == 3 && p[0].Length == 32 && int.TryParse(p[1], out var v)) map[p[0]] = new SavedRecord { V = v, Sha = p[2] };
                        }
                }
            }
            catch (Exception e) { Util.Log("files: could not read the saved record (" + e.GetType().Name + ")"); }
            return map;
        }

        public SavedRecord Get(string slotId) => slotId != null && Map().TryGetValue(slotId, out var r) ? r : null;

        public void Set(string slotId, int v, string sha)
        {
            Map()[slotId] = new SavedRecord { V = v, Sha = sha };
            try
            {
                var tmp = path + ".tmp";
                File.WriteAllLines(tmp, new[] { tag }.Concat(Map().Select(kv => kv.Key + "\t" + kv.Value.V + "\t" + kv.Value.Sha)), new UTF8Encoding(false));
                if (File.Exists(path)) File.Replace(tmp, path, null); else File.Move(tmp, path);
            }
            catch (Exception e) { Util.Log("files: could not save the saved record (" + e.GetType().Name + ")"); }
        }
    }

    // 3.5.4: what a shared text is, read from the text itself (no server field: any Lodge works) - a macro, a WeakAura, an addon profile,
    // a talent build or some other import string. Its group is where it sorts and filters on the Library page.
    public static class ImportText
    {
        public static string Kind(string text)
        {
            var t = (text ?? "").TrimStart('\uFEFF', ' ', '\t', '\r', '\n');
            if (t.Length == 0) return "import";
            if (t.StartsWith(ElansMagic + " ", StringComparison.Ordinal)) return "elans";       // 3.9.6: Elan addon settings (ElansLib Share)
            if (t.StartsWith("!WA:", StringComparison.Ordinal)) return "weakaura";
            if (t.StartsWith("!PLATER", StringComparison.OrdinalIgnoreCase)) return "plater";
            if (t.IndexOf("::profile", StringComparison.Ordinal) > 0 || t.IndexOf("::private", StringComparison.Ordinal) > 0) return "elvui";
            if (t.StartsWith("ETB1-", StringComparison.Ordinal) || t.IndexOf("/talent-calc", StringComparison.OrdinalIgnoreCase) >= 0) return "talents";
            if (t.StartsWith("#show", StringComparison.OrdinalIgnoreCase) || t.StartsWith("/", StringComparison.Ordinal)) return "macro";
            return "import";
        }

        public static string Label(string kind) =>
            kind == "macro" ? "Macro" : kind == "weakaura" ? "WeakAura" : kind == "plater" ? "Plater profile" : kind == "elvui" ? "ElvUI profile"
            : kind == "talents" ? "Talent build" : kind == "elans" ? "Elan's settings" : "Import string";

        // the Library's group: macros, WeakAuras and profiles (Elan's settings too), talent builds (with the files of that category), the rest as import strings
        public static string Group(string kind) =>
            kind == "macro" ? "macro" : kind == "weakaura" || kind == "plater" || kind == "elvui" || kind == "elans" ? "profile" : kind == "talents" ? "build" : "text";

        // where it goes in the game, for the Copy note
        public static string PasteHint(string kind) =>
            kind == "macro" ? "paste it into a new macro (/macro)" : kind == "weakaura" ? "paste it into WeakAuras' Import (/wa)" : kind == "plater" ? "paste it into Plater's profile import (/plater)"
            : kind == "elvui" ? "paste it into ElvUI's profile import (/ec)" : kind == "talents" ? "open it in the Outpost's talent calculator (Import)"
            : kind == "elans" ? "paste it in game: an Elan addon's Settings > Import settings..." : "paste it in the game";

        // 3.9.6: Elan addon settings (ElansLib Share in the addons): "ELANS1 <addon> (<version>)" starts each addon's block
        public const string ElansMagic = "ELANS1";

        // the line a card shows under its name: for Elan's settings the addons in it ("Elan's Hunter Helper 1.27.7 · Elan's Toolkit 0.24.1"),
        // for everything else the text's first line
        public static string FirstLine(string text, string kind)
        {
            var lines = (text ?? "").TrimStart('﻿').Split('\n').Select(l => l.Trim()).Where(l => l.Length > 0);
            if (kind != "elans") return lines.FirstOrDefault() ?? "";
            var addons = new List<string>();
            foreach (var l in lines)
            {
                if (!l.StartsWith(ElansMagic + " ", StringComparison.Ordinal)) continue;
                var m = System.Text.RegularExpressions.Regex.Match(l.Substring(ElansMagic.Length + 1), @"^(.*?)\s*\(([^()]*)\)\s*$");
                var name = (m.Success ? m.Groups[1].Value : l.Substring(ElansMagic.Length + 1)).Trim();
                var ver = m.Success ? m.Groups[2].Value.Trim() : "";
                if (name.Length == 0) continue;
                addons.Add(ver.Length > 0 && ver != "?" ? name + " " + ver : name);
            }
            if (addons.Count == 0) return "";
            const int show = 3;
            var shown = string.Join(" · ", addons.Take(show));
            return addons.Count > show ? shown + " and " + (addons.Count - show) + " more" : shown;
        }
    }
}
