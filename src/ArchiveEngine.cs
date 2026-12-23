using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;

namespace PrimeExtractor;

/// <summary>One file or folder inside an archive.</summary>
public record Entry(string Path, bool IsFolder, long Size, long Packed, DateTime? Modified, bool Encrypted, string Crc = "");

public record EngineResult(bool Ok, bool NeedsPassword, string Message);

public enum Existing { Replace, Skip, KeepBoth }

/// <summary>Runs the bundled 7-Zip engine. Every value goes as a separate argument, never through a shell.</summary>
public static class ArchiveEngine
{
    public static string ExePath { get; set; } = System.IO.Path.Combine(AppContext.BaseDirectory, "engine", "7z.exe");

    public const string OpenFilter = "Archives and disk images|*.zip;*.rar;*.7z;*.iso;*.tar;*.gz;*.tgz;*.bz2;*.tbz2;*.xz;*.txz;*.zst;*.cab;*.arj;*.lzh;*.wim;*.esd;*.img;*.dmg;*.vhd;*.vhdx;*.msi;*.jar;*.apk;*.001|All files|*.*";

    private static async Task<(int Code, string Output)> RunAsync(IEnumerable<string> args, string password, Action<int>? progress, CancellationToken stop)
    {
        var info = new ProcessStartInfo(ExePath)
        {
            UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true, RedirectStandardInput = true,
            StandardInputEncoding = new UTF8Encoding(false),
            StandardOutputEncoding = Encoding.UTF8, StandardErrorEncoding = Encoding.UTF8,
        };
        foreach (var a in args) info.ArgumentList.Add(a);
        using var process = Process.Start(info) ?? throw new InvalidOperationException("The archive engine could not start.");
        // The password is typed to the engine, not put on its command line: any character works and other programs cannot read it.
        try { await process.StandardInput.WriteLineAsync(password); process.StandardInput.Close(); }
        catch (IOException) { }   // it finished before asking
        using var kill = stop.Register(() => { try { process.Kill(true); } catch (InvalidOperationException) { } });
        var errors = process.StandardError.ReadToEndAsync();
        var output = new StringBuilder();
        var line = new StringBuilder();
        var buffer = new char[4096];
        var returned = false;
        void Finish(bool newLine)
        {
            var text = line.ToString().TrimEnd(); line.Clear();
            var trimmed = text.TrimStart();
            var percent = trimmed.IndexOf('%');
            if (percent is > 0 and <= 3 && int.TryParse(trimmed[..percent], out var p)) progress?.Invoke(p);
            else if (newLine || trimmed.Length > 0) output.Append(text).Append('\n');
        }
        int read;
        while ((read = await process.StandardOutput.ReadAsync(buffer)) > 0)
            for (var i = 0; i < read; i++)
            {
                var c = buffer[i];
                if (c == '\r') { returned = true; continue; }          // "\r\n" is one line end; a lone "\r" redraws the progress line
                if (returned && c != '\n') Finish(false);
                returned = false;
                if (c is '\n' or '\b') Finish(c == '\n'); else line.Append(c);
            }
        Finish(false);
        await process.WaitForExitAsync();
        stop.ThrowIfCancellationRequested();
        return (process.ExitCode, output + await errors);
    }

    private static EngineResult Result(int code, string output)
    {
        if (code == 0) return new(true, false, "Done.");
        if (output.Contains("Wrong password", StringComparison.OrdinalIgnoreCase) || output.Contains("encrypted archive", StringComparison.OrdinalIgnoreCase))
            return new(false, true, "This archive needs a password, or the password is wrong.");
        var errors = output.Split('\n').Where(l => l.Contains("ERROR", StringComparison.OrdinalIgnoreCase) || l.Contains("WARNING", StringComparison.OrdinalIgnoreCase)
            || l.Contains("Can not", StringComparison.OrdinalIgnoreCase) || l.Contains("Cannot", StringComparison.OrdinalIgnoreCase)).Distinct().Take(6).ToList();
        var message = errors.Count > 0 ? string.Join("\n", errors) : "The engine reported an error (code " + code + ").";
        return new(false, false, message);
    }

    public static async Task<(EngineResult Result, List<Entry> Entries)> ListAsync(string archive, string password = "", CancellationToken stop = default)
    {
        var (code, output) = await RunAsync(new[] { "l", "-slt", "-sccUTF-8", "--", archive }, password, null, stop);
        var entries = new List<Entry>();
        var start = output.IndexOf("\n----------", StringComparison.Ordinal);
        if (start >= 0)
        {
            var fields = new Dictionary<string, string>();
            void Add()
            {
                if (fields.TryGetValue("Path", out var path) && path.Length > 0)
                {
                    var folder = fields.GetValueOrDefault("Folder") == "+" || fields.GetValueOrDefault("Attributes", "").StartsWith('D');
                    long.TryParse(fields.GetValueOrDefault("Size"), out var size);
                    long.TryParse(fields.GetValueOrDefault("Packed Size"), out var packed);
                    var stamp = fields.GetValueOrDefault("Modified", "");
                    DateTime? modified = stamp.Length >= 19 && DateTime.TryParseExact(stamp[..19], "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) ? d : null;
                    entries.Add(new Entry(path.Replace('/', '\\').TrimEnd('\\'), folder, size, packed, modified, fields.GetValueOrDefault("Encrypted") == "+", fields.GetValueOrDefault("CRC", "")));
                }
                fields.Clear();
            }
            foreach (var l in output[(start + 11)..].Split('\n'))
            {
                var at = l.IndexOf(" =", StringComparison.Ordinal);
                if (l.Length == 0) Add();
                else if (at > 0) fields[l[..at]] = l.Length > at + 3 ? l[(at + 3)..] : "";
            }
            Add();
        }
        return (Result(code, output), entries);
    }

    /// <summary>Extracts everything, or only the given paths (a folder brings what is inside it).</summary>
    public static async Task<EngineResult> ExtractAsync(string archive, string folder, IReadOnlyList<string>? only = null, string password = "",
        Existing existing = Existing.KeepBoth, Action<int>? progress = null, CancellationToken stop = default)
    {
        // -spd: names are taken as they are, not as wildcards. -snz: files from a downloaded archive stay marked as downloaded.
        var args = new List<string> { "x", "-y", "-bsp1", "-sccUTF-8", "-spd", "-snz", "-o" + folder,
            existing switch { Existing.Replace => "-aoa", Existing.Skip => "-aos", _ => "-aou" }, "--", archive };
        if (only != null) args.AddRange(only);
        var (code, output) = await RunAsync(args, password, progress, stop);
        return Result(code, output);
    }

    public static async Task<EngineResult> TestAsync(string archive, string password = "", Action<int>? progress = null, CancellationToken stop = default)
    {
        var (code, output) = await RunAsync(new[] { "t", "-bsp1", "-sccUTF-8", "--", archive }, password, progress, stop);
        return Result(code, output);
    }

    /// <summary>Makes a new .zip or .7z. It is built beside the target first, so a failure never harms an existing file.
    /// With volumeMb the archive is cut into name.001, name.002 ...; selfExtract makes a 7z that is its own .exe.</summary>
    public static async Task<EngineResult> CreateAsync(string archive, IReadOnlyList<string> inputs, string password = "",
        Action<int>? progress = null, CancellationToken stop = default, int level = 5, int volumeMb = 0, bool selfExtract = false)
    {
        var zip = archive.EndsWith(".zip", StringComparison.OrdinalIgnoreCase);
        if (selfExtract) { zip = false; volumeMb = 0; }
        if (volumeMb > 0 && File.Exists(archive + ".001")) return new(false, false, $"\"{archive}.001\" already exists. Choose another name.");
        var part = volumeMb > 0 ? archive : archive + "." + Guid.NewGuid().ToString("N")[..8] + ".part";
        var args = new List<string> { "a", zip ? "-tzip" : "-t7z", "-bsp1", "-sccUTF-8", "-spd", "-mx=" + level };
        if (volumeMb > 0) args.Add("-v" + volumeMb + "m");
        if (selfExtract) args.Add("-sfx" + SfxModule);
        if (password.Length > 0) { args.Add("-p"); args.Add(zip ? "-mem=AES256" : "-mhe=on"); }
        args.Add("--"); args.Add(part); args.AddRange(inputs);
        var done = false;
        try
        {
            var (code, output) = await RunAsync(args, password, progress, stop);
            var result = Result(code, output);
            if (result.Ok && volumeMb == 0) File.Move(part, archive, true);
            done = result.Ok;
            return result;
        }
        finally
        {
            if (volumeMb == 0) { if (File.Exists(part)) File.Delete(part); }
            else if (!done)   // only the pieces this run made: none existed before
                for (var n = 1; File.Exists($"{archive}.{n:000}"); n++) File.Delete($"{archive}.{n:000}");
        }
    }

    private static string SfxModule => System.IO.Path.Combine(System.IO.Path.GetDirectoryName(ExePath)!, "7z.sfx");

    /// <summary>An .exe that unpacks itself: the small unpacker followed by the 7z archive.</summary>
    public static void MakeSelfExtracting(string archive, string target)
    {
        using var output = new FileStream(target, FileMode.CreateNew);
        using (var head = File.OpenRead(SfxModule)) head.CopyTo(output);
        using var body = File.OpenRead(archive); body.CopyTo(output);
    }

    public static async Task<EngineResult> RenameAsync(string archive, string from, string to, Action<int>? progress = null, CancellationToken stop = default)
    {
        var (code, output) = await RunAsync(new[] { "rn", "-bsp1", "-sccUTF-8", "-spd", "--", archive, from, to }, "", progress, stop);
        return Result(code, output);
    }

    /// <summary>Only plain zip and 7z files without a password are changed in place.</summary>
    public static bool CanChange(string archive, IEnumerable<Entry> entries) =>
        (archive.EndsWith(".zip", StringComparison.OrdinalIgnoreCase) || archive.EndsWith(".7z", StringComparison.OrdinalIgnoreCase)) && !entries.Any(e => e.Encrypted);

    /// <summary>Adds files to (or removes entries from) an existing archive; 7-Zip writes a new copy and swaps it in.</summary>
    public static async Task<EngineResult> ChangeAsync(string archive, IReadOnlyList<string> names, bool remove, Action<int>? progress = null, CancellationToken stop = default)
    {
        var args = new List<string> { remove ? "d" : "a", "-bsp1", "-sccUTF-8", "-spd", "--", archive };
        args.AddRange(names);
        var (code, output) = await RunAsync(args, "", progress, stop);
        return Result(code, output);
    }

    /// <summary>.tar.gz and friends are a tar inside a compressor; this says whether to open the inner tar straight away.</summary>
    public static bool IsWrappedTar(string path) => new[] { ".tar.gz", ".tgz", ".tar.xz", ".txz", ".tar.bz2", ".tbz2", ".tar.zst" }
        .Any(e => path.EndsWith(e, StringComparison.OrdinalIgnoreCase));
}
