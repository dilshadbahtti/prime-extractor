using System.Diagnostics;
using System.IO;

namespace PrimeExtractor;

/// <summary>Jobs that Windows itself does: mounting disk images and scanning with Defender.</summary>
public static class SystemTools
{
    private static async Task<(int Code, string Output)> RunAsync(string exe, IEnumerable<string> args, string? image = null)
    {
        var info = new ProcessStartInfo(exe) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true };
        foreach (var a in args) info.ArgumentList.Add(a);
        if (image != null) info.Environment["PE_IMAGE"] = image;   // the path never becomes part of a command
        using var p = Process.Start(info)!;
        var errors = p.StandardError.ReadToEndAsync();
        var output = await p.StandardOutput.ReadToEndAsync();
        await p.WaitForExitAsync();
        return (p.ExitCode, (output + await errors).Trim());
    }

    private static Task<(int Code, string Output)> PowerShellAsync(string script, string? image = null) =>
        RunAsync(Path.Combine(Environment.SystemDirectory, @"WindowsPowerShell\v1.0\powershell.exe"),
            new[] { "-NoProfile", "-NonInteractive", "-Command", "$ErrorActionPreference='Stop'; " + script }, image);

    public static bool CanMount(string path) => new[] { ".iso", ".img", ".vhd", ".vhdx" }.Any(e => path.EndsWith(e, StringComparison.OrdinalIgnoreCase));

    /// <summary>Makes the image appear as a drive. Returns the drive letter, or an error.</summary>
    public static async Task<(string? Drive, string Error)> MountAsync(string image)
    {
        var (code, output) = await PowerShellAsync(
            "$null = Mount-DiskImage -ImagePath $env:PE_IMAGE; Start-Sleep -Milliseconds 700; (Get-DiskImage -ImagePath $env:PE_IMAGE | Get-Volume).DriveLetter", image);
        var letter = output.Split('\n').Select(l => l.Trim()).FirstOrDefault(l => l.Length == 1 && char.IsLetter(l[0]));
        if (code == 0 && letter != null) return (letter + ":\\", "");
        return (null, code == 0 ? "The image was mounted but got no drive letter." : output);
    }

    public static async Task<string> UnmountImageAsync(string image)
    {
        var (code, output) = await PowerShellAsync("$null = Dismount-DiskImage -ImagePath $env:PE_IMAGE", image);
        return code == 0 ? "" : output;
    }

    public static async Task<string> UnmountDriveAsync(char letter)
    {
        if (!char.IsAsciiLetter(letter)) return "Not a drive letter.";
        var (code, output) = await PowerShellAsync($"$v = Get-Volume -DriveLetter {letter}; $i = Get-DiskImage -DevicePath ($v.Path.TrimEnd('\\')); $null = $i | Dismount-DiskImage");
        return code == 0 ? "" : output;
    }

    /// <summary>Asks Windows Defender to look at one file. It only reports; it does not remove anything.</summary>
    public static async Task<(bool Ran, bool Clean, string Message)> ScanAsync(string path)
    {
        var exe = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), @"Windows Defender\MpCmdRun.exe");
        if (!File.Exists(exe)) return (false, false, "Windows Defender was not found on this computer.");
        var (code, output) = await RunAsync(exe, new[] { "-Scan", "-ScanType", "3", "-File", path, "-DisableRemediation" });
        return code switch { 0 => (true, true, "No threats found."), 2 => (true, false, "Windows Defender found a threat:\n\n" + output), _ => (false, false, output) };
    }
}
