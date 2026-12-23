using System.Diagnostics;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using Microsoft.VisualBasic.FileIO;
using Microsoft.Win32;

namespace PrimeExtractor;

public partial class MainWindow
{
    private const string Found = "*found";   // the "all archives on this PC" list
    private string _defaultPassword = "";
    private static readonly string Settings = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "PrimeExtractor");
    private static string FavoritesFile => System.IO.Path.Combine(Settings, "favorites.txt");

    private void Say(string text) => MessageBox.Show(this, text, "Prime Extractor");

    /// <summary>The archive a command is about: the open one, else the one selected in the list.</summary>
    private string? Target() => _shownName ?? Chosen().FirstOrDefault(r => !r.IsFolder && IsArchive(r.Name))?.Path;

    private void Password_Click(object sender, RoutedEventArgs e)
    {
        if (Dialogs.Text(this, "Default password", "Password to try on locked archives (kept until you close the app; leave empty to clear):", true) is not { } typed) return;
        _defaultPassword = typed;
        Status.Text = typed.Length > 0 ? "Default password set." : "Default password cleared.";
    }

    private void SelectAll_Click(object sender, RoutedEventArgs e)
    {
        Files.SelectAll(); _userPicked = true;
        if (Files.Items.Count > 0 && Files.Items[0] is Row { IsUp: true } up) Files.SelectedItems.Remove(up);
    }

    private void Invert_Click(object sender, RoutedEventArgs e)
    {
        var chosen = Chosen().ToHashSet();
        Files.SelectedItems.Clear(); _userPicked = true;
        foreach (var row in Files.Items.Cast<Row>().Where(r => !r.IsUp && !chosen.Contains(r))) Files.SelectedItems.Add(row);
    }

    private async void Here_Click(object sender, RoutedEventArgs e)
    {
        if (_stop != null) return;
        if (Target() is not { } archive) { Say("Select an archive first."); return; }
        await ExtractToFolderAsync(archive, FolderFor(archive));
    }

    private async Task<bool> ExtractToFolderAsync(string archive, string folder)
    {
        var password = _shownName == archive && _password.Length > 0 ? _password : _defaultPassword;
        var file = _shownName == archive ? _archive! : archive;
        while (true)
        {
            var r = await WorkAsync("Extracting ...", (p, stop) => ArchiveEngine.ExtractAsync(file, folder, null, password, Existing.KeepBoth, p, stop));
            if (r == null) return false;
            if (r.NeedsPassword && Dialogs.Text(this, "Password", "Password for " + System.IO.Path.GetFileName(archive) + ":", true) is { Length: > 0 } typed) { password = typed; continue; }
            if (Failed(r)) return false;
            Done(folder);
            return true;
        }
    }

    private async void Rename_Click(object sender, RoutedEventArgs e)
    {
        if (_stop != null || Chosen().FirstOrDefault() is not { } row) return;
        if (_shownName != null && (_archive != _shownName || !ArchiveEngine.CanChange(_shownName, _entries))) { Say("Names can be changed only in a ZIP or 7z without a password."); return; }
        var box = Dialogs.Text(this, "Rename", $"New name for \"{row.Name}\":", false)?.Trim();
        if (string.IsNullOrEmpty(box) || box == row.Name) return;
        if (box.IndexOfAny(System.IO.Path.GetInvalidFileNameChars()) >= 0) { Say("A name cannot contain \\ / : * ? \" < > |"); return; }
        if (_shownName != null)
        {
            var archive = _shownName;
            var renamed = (_inside.Length == 0 ? "" : _inside + "\\") + box;
            if (_entries.Any(x => string.Equals(x.Path, renamed, StringComparison.OrdinalIgnoreCase))) { Say("That name is already used."); return; }
            if (Failed(await WorkAsync("Renaming ...", (p, stop) => ArchiveEngine.RenameAsync(archive, row.Path, renamed, p, stop)))) return;
            await OpenArchiveAsync(archive);
            return;
        }
        try
        {
            if (row.IsFolder) FileSystem.RenameDirectory(row.Path, box); else FileSystem.RenameFile(row.Path, box);
            Relist(System.IO.Path.Combine(System.IO.Path.GetDirectoryName(row.Path)!, box));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException) { Say(ex.Message); }
    }

    private void Relist(string? select = null)
    {
        if (_directory == Found) FindAll_Click(this, new RoutedEventArgs()); else Browse(_directory, select);
    }

    private async void Mount_Click(object sender, RoutedEventArgs e)
    {
        if (_stop != null) return;
        var image = _shownName ?? Chosen().FirstOrDefault(r => !r.IsFolder)?.Path;
        if (image == null || !SystemTools.CanMount(image)) { Say("Select an ISO, IMG or VHD file first."); return; }
        var r = await WorkAsync("Mounting ...", async (_, _) => Tuple.Create(await SystemTools.MountAsync(image)));
        if (r == null) return;
        var (drive, error) = r.Item1;
        if (drive == null) { Say("Windows could not mount this image.\n\n" + error); return; }
        Browse(drive);
        Status.Text = $"{System.IO.Path.GetFileName(image)} is now drive {drive}  -  use Unmount when finished.";
    }

    private async void Unmount_Click(object sender, RoutedEventArgs e)
    {
        if (_stop != null) return;
        var path = _shownName == null && Files.SelectedItem is Row { IsDrive: true } d ? d.Path
            : _shownName == null && _directory.Length > 1 && _directory != Found ? System.IO.Path.GetPathRoot(_directory)! : "";
        var image = _shownName ?? Chosen().FirstOrDefault(r => !r.IsFolder && SystemTools.CanMount(r.Name))?.Path;
        var isDisc = path.Length > 0 && new DriveInfo(path).DriveType == DriveType.CDRom;
        if (!isDisc && (image == null || !SystemTools.CanMount(image))) { Say("Select the mounted drive (in This PC) or the image file."); return; }
        var error = await WorkAsync("Unmounting ...", async (_, _) => isDisc ? await SystemTools.UnmountDriveAsync(path[0]) : await SystemTools.UnmountImageAsync(image!));
        if (error == null) return;
        if (error.Length > 0) { Say("Could not unmount.\n\n" + error); return; }
        if (isDisc) Browse("");
        Status.Text = "Unmounted.";
    }

    private async void Scan_Click(object sender, RoutedEventArgs e)
    {
        if (_stop != null) return;
        var file = _shownName ?? Chosen().FirstOrDefault()?.Path;
        if (file == null) { Say("Select a file first."); return; }
        var r = await WorkAsync("Windows Defender is scanning ...", async (_, _) => Tuple.Create(await SystemTools.ScanAsync(file)));
        if (r == null) return;
        var (ran, clean, message) = r.Item1;
        Status.Text = ran ? (clean ? "No threats found." : "Threat found!") : "Scan did not run.";
        MessageBox.Show(this, message, "Virus scan", MessageBoxButton.OK, clean ? MessageBoxImage.Information : MessageBoxImage.Warning);
    }

    private async void Convert_Click(object sender, RoutedEventArgs e)
    {
        if (_stop != null) return;
        if (Target() is not { } source) { Say("Select an archive first."); return; }
        var to = source.EndsWith(".zip", StringComparison.OrdinalIgnoreCase) ? ".7z" : ".zip";
        if (Dialogs.Add(this, FolderFor(source) + (source.EndsWith(to, StringComparison.OrdinalIgnoreCase) ? " (2)" : "") + to, "Convert archive (the old one is kept)") is not { } choice) return;
        if (string.Equals(choice.Archive, source, StringComparison.OrdinalIgnoreCase)) { Say("Give the new archive a different name."); return; }
        var work = System.IO.Path.Combine(_temp, "convert-" + Guid.NewGuid().ToString("N")[..6]);
        var password = _password.Length > 0 ? _password : _defaultPassword;
        var from = _shownName == source ? _archive! : source;
        while (true)
        {
            var r = await WorkAsync("Unpacking ...", (p, stop) => ArchiveEngine.ExtractAsync(from, work, null, password, Existing.Replace, p, stop));
            if (r == null) return;
            if (r.NeedsPassword && Dialogs.Text(this, "Password", "Password of the old archive:", true) is { Length: > 0 } typed) { password = typed; continue; }
            if (Failed(r)) return;
            break;
        }
        var inputs = Directory.GetFileSystemEntries(work).ToList();
        if (inputs.Count == 0) { Say("The archive is empty."); return; }
        if (!await MakeAsync(choice, inputs)) return;
        Directory.Delete(work, true);   // our own temporary copy
    }

    /// <summary>Packs, then does the extra things ticked in the dialog.</summary>
    private async Task<bool> MakeAsync(Dialogs.AddChoice choice, List<string> inputs)
    {
        if (Failed(await WorkAsync("Packing ...", (p, stop) => ArchiveEngine.CreateAsync(choice.Archive, inputs, choice.Password, p, stop, choice.Level, choice.VolumeMb, choice.SelfExtract)))) return false;
        var made = choice.VolumeMb > 0 ? choice.Archive + ".001" : choice.Archive;
        var tested = false;
        if (choice.TestAfter || choice.DeleteAfter)
        {
            if (Failed(await WorkAsync("Testing ...", (p, stop) => ArchiveEngine.TestAsync(made, choice.Password, p, stop)))) return false;
            tested = true;
        }
        if (choice.DeleteAfter && tested)
            try
            {
                foreach (var input in inputs)
                    if (Directory.Exists(input)) FileSystem.DeleteDirectory(input, UIOption.OnlyErrorDialogs, RecycleOption.SendToRecycleBin);
                    else FileSystem.DeleteFile(input, UIOption.OnlyErrorDialogs, RecycleOption.SendToRecycleBin);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or OperationCanceledException) { Say("The archive is made, but the old files could not all be moved:\n" + ex.Message); }
        Browse(System.IO.Path.GetDirectoryName(made)!, made);
        Status.Text = "Made " + made + (tested ? "  (tested: fine)" : "");
        return true;
    }

    private void Sfx_Click(object sender, RoutedEventArgs e)
    {
        if (_stop != null) return;
        if (Target() is not { } source || !source.EndsWith(".7z", StringComparison.OrdinalIgnoreCase)) { Say("A self-extracting .exe is made from a 7z archive. Use Convert first."); return; }
        var target = System.IO.Path.ChangeExtension(source, ".exe");
        if (File.Exists(target)) { Say($"\"{target}\" already exists."); return; }
        try { ArchiveEngine.MakeSelfExtracting(source, target); Browse(System.IO.Path.GetDirectoryName(target)!, target); Status.Text = "Made " + target; }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { Say(ex.Message); }
    }

    private void Report_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new SaveFileDialog { Filter = "Text file|*.txt", FileName = (_shownName != null ? System.IO.Path.GetFileNameWithoutExtension(_shownName) : "file-list") + "-report.txt" };
        if (dlg.ShowDialog(this) != true) return;
        var text = new StringBuilder().AppendLine(Address.Text).AppendLine($"Made by Prime Extractor on {DateTime.Now:dd-MMM-yyyy HH:mm}").AppendLine();
        if (_shownName != null) foreach (var x in _entries) text.AppendLine($"{(x.IsFolder ? "<folder>" : x.Size.ToString("N0")),14}  {x.Modified:dd-MM-yyyy HH:mm}  {x.Path}");
        else foreach (var r in Files.Items.Cast<Row>().Where(r => !r.IsUp)) text.AppendLine($"{(r.IsFolder ? "<folder>" : r.Size.ToString("N0")),14}  {r.Modified:dd-MM-yyyy HH:mm}  {r.Name}");
        try { File.WriteAllText(dlg.FileName, text.ToString()); Status.Text = "Report saved."; }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { Say(ex.Message); }
    }

    private async void FindAll_Click(object sender, RoutedEventArgs e)
    {
        if (_stop != null) return;
        string[] kinds = { ".zip", ".rar", ".7z", ".iso", ".tar", ".gz", ".tgz", ".bz2", ".xz", ".cab" };
        var rows = await WorkAsync("Searching this PC for archives ...", (_, stop) => Task.Run(() =>
        {
            var found = new List<Row>();
            var options = new EnumerationOptions { IgnoreInaccessible = true, RecurseSubdirectories = true, AttributesToSkip = FileAttributes.System | FileAttributes.ReparsePoint };
            var windows = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
            foreach (var drive in DriveInfo.GetDrives().Where(d => d.IsReady && d.DriveType is DriveType.Fixed or DriveType.Removable))
                foreach (var file in drive.RootDirectory.EnumerateFiles("*", options))
                {
                    stop.ThrowIfCancellationRequested();
                    if (!kinds.Contains(file.Extension, StringComparer.OrdinalIgnoreCase) || file.FullName.StartsWith(windows, StringComparison.OrdinalIgnoreCase)) continue;
                    found.Add(new Row(file.FullName, file.FullName, false, file.Length, 0, file.LastWriteTime, false));
                }
            return found.OrderByDescending(r => r.Modified).ToList();
        }, stop));
        if (rows == null) return;
        rows.Insert(0, new Row("..", "", true, 0, 0, null, false, IsUp: true));
        _directory = Found; _archive = _shownName = null; _entries = new(); _inside = ""; _password = "";
        Files.ItemsSource = rows; _userPicked = false;
        Address.Text = "All archives on this PC";
        Title = "Prime Extractor";
        Select(rows.ElementAtOrDefault(1) ?? rows[0]);
        Totals.Text = $"{rows.Count - 1} archives, {Row.Text(rows.Sum(r => r.Size))}";
        Status.Text = "Search finished.";
    }

    private void Favorites_Opened(object sender, RoutedEventArgs e)
    {
        if (e.OriginalSource != FavoritesMenu) return;
        FavoritesMenu.Items.Clear();
        var add = new MenuItem { Header = "_Add this place to favorites" };
        add.Click += (_, _) =>
        {
            var place = _shownName ?? (_directory == Found ? "" : _directory);
            if (place.Length == 0) return;
            Directory.CreateDirectory(Settings);
            if (!Favorites().Contains(place, StringComparer.OrdinalIgnoreCase)) File.AppendAllLines(FavoritesFile, new[] { place });
            Status.Text = "Added to favorites.";
        };
        FavoritesMenu.Items.Add(add);
        var clear = new MenuItem { Header = "_Clear favorites" };
        clear.Click += (_, _) => { if (File.Exists(FavoritesFile)) File.Delete(FavoritesFile); };
        FavoritesMenu.Items.Add(clear);
        FavoritesMenu.Items.Add(new Separator());
        foreach (var place in Favorites())
        {
            var item = new MenuItem { Header = place.Replace("_", "__") };
            item.Click += (_, _) => { Address.Text = place; Go(place); };
            FavoritesMenu.Items.Add(item);
        }
    }

    private static string[] Favorites() => File.Exists(FavoritesFile) ? File.ReadAllLines(FavoritesFile) : Array.Empty<string>();

    private void Go(string place)
    {
        if (Directory.Exists(place)) Browse(System.IO.Path.GetFullPath(place));
        else if (File.Exists(place)) { var full = System.IO.Path.GetFullPath(place); Browse(System.IO.Path.GetDirectoryName(full)!, full); _ = OpenArchiveAsync(full); }
        else Status.Text = "That folder or file was not found.";
    }

    private void Defaults_Click(object sender, RoutedEventArgs e)
    {
        Say("Windows lets only you choose the default app.\n\nOn the page that opens, click .zip (and .rar, .7z if you like) and choose Prime Extractor.");
        try { Process.Start(new ProcessStartInfo("ms-settings:defaultapps?registeredAppUser=Prime%20Extractor") { UseShellExecute = true }); }
        catch (Exception ex) { Say(ex.Message); }
    }

    /// <summary>What the right-click menu in Explorer asks for.</summary>
    private async Task StartAsync(string verb, string target)
    {
        var full = System.IO.Path.GetFullPath(target);
        if (verb == "--add") { Browse(System.IO.Path.GetDirectoryName(full.TrimEnd('\\')) ?? "", full); await PackAsync(App.ToAdd.Count > 0 ? App.ToAdd : new List<string> { full }); return; }
        if (!File.Exists(full)) { Browse(Directory.Exists(full) ? full : ""); return; }
        Browse(System.IO.Path.GetDirectoryName(full)!, full);
        if (verb == "--here") await ExtractToFolderAsync(full, System.IO.Path.GetDirectoryName(full)!);
        else if (verb == "--folder") await ExtractToFolderAsync(full, FolderFor(full));
        else if (verb == "--extract") Extract_Click(this, new RoutedEventArgs());
        else if (verb == "--mount") Mount_Click(this, new RoutedEventArgs());
        else await OpenArchiveAsync(full);
    }
}
