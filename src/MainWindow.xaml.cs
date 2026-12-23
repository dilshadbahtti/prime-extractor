using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Microsoft.VisualBasic.FileIO;
using Microsoft.Win32;

namespace PrimeExtractor;

public record Row(string Name, string Path, bool IsFolder, long Size, long Packed, DateTime? Modified, bool Encrypted, bool IsUp = false, bool IsDrive = false, string Crc = "")
{
    public ImageSource? Image => Icons.For(IsDrive ? Path : Name, IsFolder, IsDrive).Image;
    public string Type => IsUp ? "Folder" : Icons.For(IsDrive ? Path : Name, IsFolder, IsDrive).Type + (Encrypted ? "  (locked)" : "");
    public string SizeText => IsFolder ? "" : Size.ToString("N0");
    public string PackedText => IsFolder || Packed == 0 ? "" : Packed.ToString("N0");
    public static string Text(long bytes)
    {
        string[] units = { "B", "KB", "MB", "GB", "TB" };
        double v = bytes; var u = 0;
        while (v >= 1024 && u < units.Length - 1) { v /= 1024; u++; }
        return u == 0 ? $"{bytes} B" : $"{v:0.#} {units[u]}";
    }
}

/// <summary>Two views in one list: the folders of this computer, and the inside of an archive.</summary>
public partial class MainWindow : Window
{
    private static readonly string[] Risky = { ".exe", ".msi", ".bat", ".cmd", ".com", ".scr", ".ps1", ".vbs", ".js", ".jar", ".reg", ".lnk", ".hta", ".pif", ".wsf" };
    private static readonly string[] Packs = ArchiveEngine.OpenFilter.Split('|')[1].Split(';').Select(x => x.TrimStart('*')).ToArray();
    private static bool IsArchive(string path) => Packs.Any(x => path.EndsWith(x, StringComparison.OrdinalIgnoreCase));

    private readonly string _temp = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "PrimeExtractor", Guid.NewGuid().ToString("N")[..8]);
    private string _directory = "";   // folder on disk now shown ("" = list of drives)
    private string? _archive;         // the file being read (for .tar.gz this is the inner tar in temp)
    private string? _shownName;       // the archive the person opened; null while browsing the computer
    private string _password = "";
    private string _inside = "";      // folder inside the archive
    private List<Entry> _entries = new();
    private CancellationTokenSource? _stop;

    public MainWindow()
    {
        InitializeComponent();
        foreach (var (label, icon, click) in new (string, ImageSource, RoutedEventHandler)[]
        {
            ("Add", Icons.Add, Add_Click), ("Extract To", Icons.Extract, Extract_Click), ("Test", Icons.Test, Test_Click), ("View", Icons.View, View_Click),
            ("Delete", Icons.Delete, Delete_Click), ("Find", Icons.Find, Find_Click), ("Info", Icons.Info, Info_Click), ("Mount", Icons.Mount, Mount_Click), ("Virus Scan", Icons.Scan, Scan_Click), ("Convert", Icons.Convert, Convert_Click),
        })
        {
            var button = new Button
            {
                Style = (Style)FindResource("Tool"), ToolTip = label,
                Content = new StackPanel { Children = { new Image { Source = icon, Width = 40, Height = 40 }, new TextBlock { Text = label, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 2, 0, 0) } } },
            };
            button.Click += click;
            System.Windows.Automation.AutomationProperties.SetName(button, label);
            Toolbar.Children.Add(button);
        }
        PreviewKeyDown += Window_Keys;
        Loaded += async (_, _) =>
        {
            var args = Environment.GetCommandLineArgs().Skip(1).ToList();
            var downloads = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
            var target = args.Count > 0 ? args[^1] : "";
            if (args.Count > 1 && args[0].StartsWith("--")) await StartAsync(args[0], target);
            else if (File.Exists(target)) await StartAsync("--open", target);
            else Browse(Directory.Exists(target) ? System.IO.Path.GetFullPath(target) : Directory.Exists(downloads) ? downloads : "");
        };
        Closed += (_, _) => { try { if (Directory.Exists(_temp)) Directory.Delete(_temp, true); } catch (IOException) { } catch (UnauthorizedAccessException) { } };
    }

    // ------------------------------------------------------------ the computer's folders
    private void Browse(string directory, string? select = null)
    {
        var rows = new List<Row>();
        try
        {
            if (directory.Length == 0)
                rows.AddRange(DriveInfo.GetDrives().Where(d => d.IsReady).Select(d => new Row($"{d.Name}  {d.VolumeLabel}", d.Name, true, 0, 0, null, false, IsDrive: true)));
            else
            {
                var here = new DirectoryInfo(directory);
                var options = new EnumerationOptions { IgnoreInaccessible = true };
                rows.Add(new Row("..", here.Parent?.FullName ?? "", true, 0, 0, null, false, IsUp: true));
                rows.AddRange(here.GetDirectories("*", options).OrderBy(d => d.Name, StringComparer.CurrentCultureIgnoreCase).Select(d => new Row(d.Name, d.FullName, true, 0, 0, d.LastWriteTime, false)));
                rows.AddRange(here.GetFiles("*", options).OrderBy(f => f.Name, StringComparer.CurrentCultureIgnoreCase).Select(f => new Row(f.Name, f.FullName, false, f.Length, 0, f.LastWriteTime, false)));
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { MessageBox.Show(this, ex.Message, "Prime Extractor"); return; }
        _directory = directory; _archive = _shownName = null; _entries = new(); _password = ""; _inside = "";
        Files.ItemsSource = rows;
        _userPicked = false;
        Address.Text = directory.Length == 0 ? "This PC" : directory;
        Title = "Prime Extractor";
        // the archive is picked by itself: the one asked for, otherwise the newest one here
        Select(rows.FirstOrDefault(r => string.Equals(r.Path, select, StringComparison.OrdinalIgnoreCase) && !r.IsUp)
            ?? rows.Where(r => !r.IsFolder && IsArchive(r.Name)).OrderByDescending(r => r.Modified).FirstOrDefault()
            ?? rows.FirstOrDefault());
        Totals.Text = $"Total {rows.Count(r => r.IsFolder && !r.IsUp)} folders, {rows.Count(r => !r.IsFolder)} files";
    }

    private void Select(Row? row)
    {
        if (row == null) return;
        _auto = row;
        Files.SelectedItem = row;
        Dispatcher.BeginInvoke(() =>
        {
            Files.UpdateLayout(); Files.ScrollIntoView(row);
            if (Files.ItemContainerGenerator.ContainerFromItem(row) is DataGridRow line) line.MoveFocus(new TraversalRequest(FocusNavigationDirection.Next));
        }, System.Windows.Threading.DispatcherPriority.Background);
    }

    private List<Row> Chosen() => Files.SelectedItems.Cast<Row>().Where(r => !r.IsUp && !r.IsDrive).ToList();

    private void Files_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        // picking by mouse or keyboard counts; the line the program picked itself does not
        if (e.AddedItems.Count > 0 && !(Files.SelectedItems.Count == 1 && Equals(Files.SelectedItem, _auto))) _userPicked = true;
        var chosen = Chosen();
        Status.Text = chosen.Count == 0 ? "" : chosen.Count == 1 && chosen[0].IsFolder ? "Selected: " + chosen[0].Name
            : $"Selected {Row.Text(chosen.Sum(r => r.Size))} in {chosen.Count(r => !r.IsFolder)} file(s)" + (chosen.Any(r => r.IsFolder) ? $" and {chosen.Count(r => r.IsFolder)} folder(s)" : "");
    }

    // ------------------------------------------------------------ work with progress
    private async Task<T?> WorkAsync<T>(string what, Func<Action<int>, CancellationToken, Task<T>> job) where T : class
    {
        if (_stop != null) return null;
        _stop = new CancellationTokenSource();
        Status.Text = what; Progress.Value = 0; Working.Visibility = Visibility.Visible;
        Toolbar.IsEnabled = Files.IsEnabled = false;
        try { return await job(p => Dispatcher.BeginInvoke(() => Progress.Value = p), _stop.Token); }
        catch (OperationCanceledException) { Status.Text = "Cancelled."; return null; }
        catch (Exception ex) { Status.Text = "Failed."; MessageBox.Show(this, ex.Message, "Prime Extractor", MessageBoxButton.OK, MessageBoxImage.Error); return null; }
        finally
        {
            _stop.Dispose(); _stop = null;
            Working.Visibility = Visibility.Collapsed;
            Toolbar.IsEnabled = Files.IsEnabled = true;
        }
    }

    private void Cancel_Click(object sender, RoutedEventArgs e) => _stop?.Cancel();

    private bool Failed(EngineResult? r)
    {
        if (r == null) return true;
        if (r.Ok) return false;
        if (r.NeedsPassword) _password = "";
        Status.Text = "Failed.";
        MessageBox.Show(this, r.Message, "Prime Extractor", MessageBoxButton.OK, MessageBoxImage.Warning);
        return true;
    }

    // ------------------------------------------------------------ inside an archive
    public async Task OpenArchiveAsync(string path)
    {
        if (_stop != null) return;
        var file = path; var password = "";
        while (true)
        {
            var listed = await WorkAsync("Reading " + System.IO.Path.GetFileName(path) + " ...", async (_, stop) => Tuple.Create(await ArchiveEngine.ListAsync(file, password, stop)));
            if (listed == null) return;
            var (result, entries) = listed.Item1;
            if (result.NeedsPassword)
            {
                if (password.Length == 0 && _defaultPassword.Length > 0) { password = _defaultPassword; continue; }
                if (Dialogs.Text(this, "Password", password.Length > 0 ? "Wrong password. Try again:" : "Password for this archive:", true) is not { } typed) return;
                password = typed; continue;
            }
            if (!result.Ok && entries.Count == 0) { Failed(result); return; }
            if (file == path && ArchiveEngine.IsWrappedTar(path) && entries.Count <= 1)
            {
                var inner = System.IO.Path.Combine(_temp, Guid.NewGuid().ToString("N")[..6]);
                if (Failed(await WorkAsync("Unpacking ...", (p, stop) => ArchiveEngine.ExtractAsync(path, inner, null, password, Existing.Replace, p, stop)))) return;
                file = Directory.GetFiles(inner).FirstOrDefault() ?? path;
                if (file != path) continue;
            }
            _archive = file; _shownName = path; _password = password; _entries = entries; _inside = "";
            ShowInside();
            if (!result.Ok) Status.Text = "The archive has problems; use Test.";
            return;
        }
    }

    private void ShowInside(string? select = null)
    {
        var prefix = _inside.Length == 0 ? "" : _inside + "\\";
        var found = new Dictionary<string, Row>(StringComparer.OrdinalIgnoreCase);
        foreach (var e in _entries)
        {
            if (!e.Path.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) || e.Path.Length == prefix.Length) continue;
            var rest = e.Path[prefix.Length..];
            var cut = rest.IndexOf('\\');
            var name = cut < 0 ? rest : rest[..cut];
            var folder = cut >= 0 || e.IsFolder;
            if (!found.TryGetValue(name, out var row)) row = new Row(name, prefix + name, folder, 0, 0, null, false);
            found[name] = folder
                ? row with { IsFolder = true, Size = row.Size + e.Size, Packed = row.Packed + e.Packed, Modified = row.Modified ?? e.Modified }
                : row with { Size = e.Size, Packed = e.Packed, Modified = e.Modified, Encrypted = e.Encrypted, Crc = e.Crc };
        }
        var rows = new List<Row> { new("..", "", true, 0, 0, null, false, IsUp: true) };
        rows.AddRange(found.Values.OrderByDescending(r => r.IsFolder).ThenBy(r => r.Name, StringComparer.CurrentCultureIgnoreCase));
        Files.ItemsSource = rows;
        _userPicked = false;
        Address.Text = _shownName + (_inside.Length == 0 ? "" : "\\" + _inside);
        Title = System.IO.Path.GetFileName(_shownName) + " - Prime Extractor";
        Select(rows.FirstOrDefault(r => r.Path == select && !r.IsUp) ?? rows.ElementAtOrDefault(1) ?? rows[0]);
        Totals.Text = $"Total {_entries.Count(x => !x.IsFolder)} files, {_entries.Sum(x => x.Size):N0} bytes";
    }

    private bool EnsurePassword()
    {
        if (_password.Length == 0) _password = _defaultPassword;
        if (_password.Length > 0 || !_entries.Any(x => x.Encrypted)) return true;
        if (Dialogs.Text(this, "Password", "Password for the locked files:", true) is not { Length: > 0 } typed) return false;
        _password = typed; return true;
    }

    // ------------------------------------------------------------ moving around
    private void Up_Click(object sender, RoutedEventArgs e)
    {
        if (_stop != null) return;
        if (_shownName != null)
        {
            if (_inside.Length == 0) { var from = _shownName; Browse(System.IO.Path.GetDirectoryName(from)!, from); return; }
            var was = _inside;
            var cut = _inside.LastIndexOf('\\');
            _inside = cut < 0 ? "" : _inside[..cut];
            ShowInside(was);
        }
        else if (_directory == Found) Browse("");
        else if (_directory.Length > 0) Browse(Directory.GetParent(_directory)?.FullName ?? "", _directory);
    }

    private void Address_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter) return;
        Go(Address.Text.Trim().Trim('"'));
    }

    private void Files_DoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (ItemsControl.ContainerFromElement(Files, (DependencyObject)e.OriginalSource) is DataGridRow) _ = ActivateAsync();
    }

    private void Files_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter) { e.Handled = true; _ = ActivateAsync(); }
        else if (e.Key == Key.Back) { e.Handled = true; Up_Click(sender, e); }
        else if (e.Key == Key.Delete) { e.Handled = true; Delete_Click(sender, e); }
        else if (e.Key == Key.F2) { e.Handled = true; Rename_Click(sender, e); }
    }

    private void Window_Keys(object sender, KeyEventArgs e)
    {
        var alt = (Keyboard.Modifiers & ModifierKeys.Alt) != 0;
        var key = e.Key == Key.System ? e.SystemKey : e.Key;
        RoutedEventHandler? go = key == Key.F5 ? Refresh_Click : key == Key.F3 ? Find_Click
            : key == Key.O && (Keyboard.Modifiers & ModifierKeys.Control) != 0 ? Open_Click
            : !alt ? null : key switch { Key.A => Add_Click, Key.E => Extract_Click, Key.T => Test_Click, Key.V => View_Click, Key.I => Info_Click, Key.W => Here_Click, Key.D => Scan_Click, Key.Q => Convert_Click, Key.X => Sfx_Click, _ => null };
        if (go != null) { e.Handled = true; go(this, new RoutedEventArgs()); }
    }

    private async Task ActivateAsync()
    {
        if (_stop != null || Files.SelectedItem is not Row row) return;
        if (row.IsUp) { Up_Click(this, new RoutedEventArgs()); return; }
        if (_shownName == null)
        {
            if (row.IsFolder) Browse(row.Path);
            else if (IsArchive(row.Name)) await OpenArchiveAsync(row.Path);
            else Run(row.Path, row.Name, fromArchive: false);
            return;
        }
        if (row.IsFolder) { _inside = row.Path; ShowInside(); return; }
        if (!EnsurePassword()) return;
        var target = System.IO.Path.Combine(_temp, Guid.NewGuid().ToString("N")[..6]);
        if (Failed(await WorkAsync("Opening " + row.Name + " ...", (p, stop) => ArchiveEngine.ExtractAsync(_archive!, target, new[] { row.Path }, _password, Existing.Replace, p, stop)))) return;
        var file = System.IO.Path.GetFullPath(System.IO.Path.Combine(target, row.Path));
        if (!File.Exists(file) || !file.StartsWith(System.IO.Path.GetFullPath(target), StringComparison.OrdinalIgnoreCase)) return;
        Status.Text = "Opened a temporary copy of " + row.Name;
        if (IsArchive(row.Name) && !Risky.Contains(System.IO.Path.GetExtension(row.Name).ToLowerInvariant())) { await OpenArchiveAsync(file); return; }
        Run(file, row.Name, fromArchive: true);
    }

    private void Run(string file, string name, bool fromArchive)
    {
        if (fromArchive && Risky.Contains(System.IO.Path.GetExtension(name).ToLowerInvariant()) && MessageBox.Show(this,
                $"\"{name}\" is a program. Run it only if you trust where this archive came from.\n\nRun it?", "Prime Extractor",
                MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No) != MessageBoxResult.Yes) return;
        try { Process.Start(new ProcessStartInfo(file) { UseShellExecute = true }); }
        catch (Exception ex) { MessageBox.Show(this, ex.Message, "Prime Extractor"); }
    }

    // ------------------------------------------------------------ commands
    private void Open_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new OpenFileDialog { Filter = ArchiveEngine.OpenFilter };
        if (dlg.ShowDialog(this) != true) return;
        Browse(System.IO.Path.GetDirectoryName(dlg.FileName)!, dlg.FileName);
        _ = OpenArchiveAsync(dlg.FileName);
    }

    private void Refresh_Click(object sender, RoutedEventArgs e)
    {
        if (_stop != null) return;
        if (_shownName == null) Relist((Files.SelectedItem as Row)?.Path);
        else _ = OpenArchiveAsync(_shownName);
    }

    private void Exit_Click(object sender, RoutedEventArgs e) => Close();

    private async void Add_Click(object sender, RoutedEventArgs e)
    {
        if (_stop != null) return;
        if (_shownName != null)
        {
            if (_archive != _shownName || !ArchiveEngine.CanChange(_shownName, _entries)) { MessageBox.Show(this, "Files can be added only to a ZIP or 7z without a password.", "Prime Extractor"); return; }
            var dlg = new OpenFileDialog { Multiselect = true, Title = "Choose files to add to this archive" };
            if (dlg.ShowDialog(this) != true) return;
            var into = _shownName;
            if (Failed(await WorkAsync("Adding ...", (p, stop) => ArchiveEngine.ChangeAsync(into, dlg.FileNames, false, p, stop)))) return;
            await OpenArchiveAsync(into);
            return;
        }
        var chosen = Chosen();
        if (chosen.Count == 0) { MessageBox.Show(this, "Select the files or folders to pack first.", "Prime Extractor"); return; }
        await PackAsync(chosen.Select(r => r.Path).ToList());
    }

    private async Task PackAsync(List<string> inputs)
    {
        var first = inputs[0].TrimEnd('\\');
        var folder = System.IO.Path.GetDirectoryName(first)!;
        var name = inputs.Count == 1 ? System.IO.Path.GetFileNameWithoutExtension(first) : System.IO.Path.GetFileName(folder);
        var suggestion = System.IO.Path.Combine(folder, (name.Length == 0 ? "Archive" : name) + ".zip");
        if (inputs.Any(i => string.Equals(i, suggestion, StringComparison.OrdinalIgnoreCase))) suggestion = System.IO.Path.ChangeExtension(suggestion, null) + " (2).zip";
        if (Dialogs.Add(this, suggestion) is not { } choice) return;
        if (inputs.Any(i => string.Equals(i, choice.Archive, StringComparison.OrdinalIgnoreCase))) { MessageBox.Show(this, "The archive cannot replace one of the files being packed.", "Prime Extractor"); return; }
        await MakeAsync(choice, inputs);
    }

    private static string FolderFor(string archive)
    {
        var name = System.IO.Path.GetFileNameWithoutExtension(archive);
        if (name.EndsWith(".tar", StringComparison.OrdinalIgnoreCase)) name = name[..^4];
        return System.IO.Path.Combine(System.IO.Path.GetDirectoryName(archive)!, name);
    }

    private async void Extract_Click(object sender, RoutedEventArgs e)
    {
        if (_stop != null) return;
        if (_shownName != null)
        {
            // one chosen line that was picked by the program itself still means "everything"
            var picked = Chosen();
            var only = picked.Count > 0 && (picked.Count > 1 || _inside.Length > 0 || _userPicked) ? picked.Select(r => r.Path).ToList() : null;
            if (Dialogs.Extract(this, FolderFor(_shownName)) is not { } choice || !EnsurePassword()) return;
            if (Failed(await WorkAsync("Extracting ...", (p, stop) => ArchiveEngine.ExtractAsync(_archive!, choice.Folder, only, _password, choice.Existing, p, stop)))) return;
            Done(choice.Folder);
            return;
        }
        var archives = Chosen().Where(r => !r.IsFolder && IsArchive(r.Name)).ToList();
        if (archives.Count == 0) { MessageBox.Show(this, "Select an archive first.", "Prime Extractor"); return; }
        var target = archives.Count == 1 ? FolderFor(archives[0].Path) : _directory == Found ? System.IO.Path.GetDirectoryName(archives[0].Path)! : _directory;
        if (Dialogs.Extract(this, target) is not { } options) return;
        foreach (var a in archives)
        {
            var into = archives.Count == 1 ? options.Folder : System.IO.Path.Combine(options.Folder, System.IO.Path.GetFileName(FolderFor(a.Path)));
            var password = _defaultPassword;
            while (true)
            {
                var r = await WorkAsync("Extracting " + a.Name + " ...", (p, stop) => ArchiveEngine.ExtractAsync(a.Path, into, null, password, options.Existing, p, stop));
                if (r == null) return;
                if (r.NeedsPassword && Dialogs.Text(this, "Password", "Password for " + a.Name + ":", true) is { Length: > 0 } typed) { password = typed; continue; }
                if (Failed(r)) return;
                break;
            }
        }
        Done(options.Folder);
    }

    private bool _userPicked;
    private Row? _auto;
    protected override void OnPreviewMouseDown(MouseButtonEventArgs e)
    {
        base.OnPreviewMouseDown(e);
        if (e.OriginalSource is DependencyObject d && ItemsControl.ContainerFromElement(Files, d) is DataGridRow) _userPicked = true;
    }

    private void Done(string folder)
    {
        if (_shownName == null && _directory != Found) Browse(_directory, folder);
        Status.Text = "Extracted to " + folder;
        if (Directory.Exists(folder)) Process.Start(new ProcessStartInfo("explorer.exe") { ArgumentList = { folder } });
    }

    private async void Test_Click(object sender, RoutedEventArgs e)
    {
        if (_stop != null) return;
        var archive = _archive ?? Chosen().FirstOrDefault(r => !r.IsFolder && IsArchive(r.Name))?.Path;
        if (archive == null) { MessageBox.Show(this, "Select an archive first.", "Prime Extractor"); return; }
        if (_shownName != null && !EnsurePassword()) return;
        var password = _password;
        while (true)
        {
            var r = await WorkAsync("Testing ...", (p, stop) => ArchiveEngine.TestAsync(archive, password, p, stop));
            if (r == null) return;
            if (r.NeedsPassword && Dialogs.Text(this, "Password", "Password:", true) is { Length: > 0 } typed) { password = typed; continue; }
            if (Failed(r)) return;
            Status.Text = "Test passed.";
            MessageBox.Show(this, "No errors found in " + System.IO.Path.GetFileName(archive), "Prime Extractor", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }
    }

    private void View_Click(object sender, RoutedEventArgs e) => _ = ActivateAsync();

    private async void Delete_Click(object sender, RoutedEventArgs e)
    {
        if (_stop != null) return;
        var chosen = Chosen();
        if (chosen.Count == 0) return;
        var what = chosen.Count == 1 ? $"\"{chosen[0].Name}\"" : chosen.Count + " items";
        if (_shownName != null)
        {
            if (_archive != _shownName || !ArchiveEngine.CanChange(_shownName, _entries)) { MessageBox.Show(this, "Files can be deleted only from a ZIP or 7z without a password.", "Prime Extractor"); return; }
            if (MessageBox.Show(this, $"Delete {what} from the archive? This cannot be undone.", "Prime Extractor", MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No) != MessageBoxResult.Yes) return;
            var from = _shownName;
            if (Failed(await WorkAsync("Deleting ...", (p, stop) => ArchiveEngine.ChangeAsync(from, chosen.Select(r => r.Path).ToList(), true, p, stop)))) return;
            await OpenArchiveAsync(from);
            return;
        }
        if (MessageBox.Show(this, $"Move {what} to the Recycle Bin?", "Prime Extractor", MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) != MessageBoxResult.Yes) return;
        try
        {
            foreach (var r in chosen)
                if (r.IsFolder) FileSystem.DeleteDirectory(r.Path, UIOption.OnlyErrorDialogs, RecycleOption.SendToRecycleBin);
                else FileSystem.DeleteFile(r.Path, UIOption.OnlyErrorDialogs, RecycleOption.SendToRecycleBin);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or OperationCanceledException) { MessageBox.Show(this, ex.Message, "Prime Extractor"); }
        Relist();
    }

    private void Find_Click(object sender, RoutedEventArgs e)
    {
        if (Dialogs.Text(this, "Find", "Name (or part of it) to find in this list:", false) is not { Length: > 0 } text) return;
        var rows = Files.Items.Cast<Row>().ToList();
        var start = Files.SelectedIndex + 1;
        var found = rows.Skip(start).Concat(rows.Take(start)).FirstOrDefault(r => !r.IsUp && r.Name.Contains(text, StringComparison.CurrentCultureIgnoreCase));
        if (found != null) Select(found);
        else if (_shownName != null && _entries.FirstOrDefault(x => System.IO.Path.GetFileName(x.Path).Contains(text, StringComparison.CurrentCultureIgnoreCase)) is { } deep)
        {
            _inside = System.IO.Path.GetDirectoryName(deep.Path) ?? "";
            ShowInside(deep.Path);
        }
        else Status.Text = "Not found: " + text;
    }

    private void Info_Click(object sender, RoutedEventArgs e)
    {
        var text = _shownName != null
            ? $"{_shownName}\n\nFiles: {_entries.Count(x => !x.IsFolder)}\nFolders: {_entries.Count(x => x.IsFolder)}\nSize: {Row.Text(_entries.Sum(x => x.Size))}\nArchive file: {Row.Text(new FileInfo(_shownName).Length)}\nLocked files: {(_entries.Any(x => x.Encrypted) ? "yes" : "no")}"
            : Chosen().FirstOrDefault() is { } r ? $"{r.Path}\n\n{r.Type}\n{(r.IsFolder ? "" : Row.Text(r.Size))}\nChanged: {r.Modified:dd-MMM-yyyy HH:mm}" : "Select a file first.";
        MessageBox.Show(this, text, "Information");
    }

    private void About_Click(object sender, RoutedEventArgs e) =>
        MessageBox.Show(this, "Prime Extractor 1.0.1\nby Dilshad\n\nUses the 7-Zip engine (www.7-zip.org), GNU LGPL; see engine\\License.txt.", "About");

    private void Window_Drop(object sender, DragEventArgs e)
    {
        if (_stop != null || e.Data.GetData(DataFormats.FileDrop) is not string[] { Length: > 0 } paths) return;
        if (paths.Length == 1 && Directory.Exists(paths[0])) Browse(paths[0]);
        else if (paths.Length == 1 && IsArchive(paths[0])) Go(paths[0]);
        else _ = PackAsync(paths.ToList());
    }
}
