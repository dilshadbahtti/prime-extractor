using System.IO;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;

namespace PrimeExtractor;

internal static class Dialogs
{
    private static Window Make(Window owner, string title, UIElement body, out Button ok, bool closesOnOk = true)
    {
        ok = new Button { Content = "OK", IsDefault = true, MinWidth = 90, Margin = new Thickness(0, 0, 8, 0) };
        var cancel = new Button { Content = "Cancel", IsCancel = true, MinWidth = 90 };
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 14, 0, 0), Children = { ok, cancel } };
        var window = new Window
        {
            Title = title, Owner = owner, SizeToContent = SizeToContent.Height, Width = 470, ResizeMode = ResizeMode.NoResize,
            WindowStartupLocation = WindowStartupLocation.CenterOwner, ShowInTaskbar = false, Background = SystemColors.ControlBrush,
            Content = new StackPanel { Margin = new Thickness(16), Children = { body, buttons } },
        };
        if (closesOnOk) ok.Click += (_, _) => window.DialogResult = true;
        return window;
    }

    private static TextBlock Label(string text) => new() { Text = text, Margin = new Thickness(0, 6, 0, 3) };

    public static string? Text(Window owner, string title, string question, bool secret)
    {
        var plain = new TextBox { Padding = new Thickness(3) };
        var hidden = new PasswordBox { Padding = new Thickness(3) };
        Control box = secret ? hidden : plain;
        var w = Make(owner, title, new StackPanel { Children = { Label(question), box } }, out _);
        w.Loaded += (_, _) => box.Focus();
        return w.ShowDialog() == true ? (secret ? hidden.Password : plain.Text) : null;
    }

    public record ExtractChoice(string Folder, Existing Existing);

    public static ExtractChoice? Extract(Window owner, string destination)
    {
        var path = new TextBox { Text = destination, Padding = new Thickness(3) };
        var browse = new Button { Content = "Browse...", Margin = new Thickness(6, 0, 0, 0) };
        var row = new DockPanel(); DockPanel.SetDock(browse, Dock.Right); row.Children.Add(browse); row.Children.Add(path);
        var both = new RadioButton { Content = "Keep both (rename the new file)", IsChecked = true };
        var replace = new RadioButton { Content = "Replace existing files" };
        var skip = new RadioButton { Content = "Skip existing files" };
        var group = new GroupBox { Header = "If a file already exists", Padding = new Thickness(8), Margin = new Thickness(0, 12, 0, 0), Content = new StackPanel { Children = { both, replace, skip } } };
        var w = Make(owner, "Extraction path and options", new StackPanel { Children = { Label("Destination folder (it is made if missing):"), row, group } }, out _);
        browse.Click += (_, _) =>
        {
            var dlg = new OpenFolderDialog { InitialDirectory = Path.GetDirectoryName(path.Text) };
            if (dlg.ShowDialog(w) == true) path.Text = dlg.FolderName;
        };
        if (w.ShowDialog() != true || !Path.IsPathFullyQualified(path.Text.Trim())) return null;
        return new ExtractChoice(path.Text.Trim(), replace.IsChecked == true ? Existing.Replace : skip.IsChecked == true ? Existing.Skip : Existing.KeepBoth);
    }

    public record AddChoice(string Archive, string Password, int Level, int VolumeMb, bool SelfExtract, bool TestAfter, bool DeleteAfter);

    public static AddChoice? Add(Window owner, string suggestion, string title = "Archive name and parameters")
    {
        var path = new TextBox { Text = suggestion, Padding = new Thickness(3) };
        var browse = new Button { Content = "Browse...", Margin = new Thickness(6, 0, 0, 0) };
        var row = new DockPanel(); DockPanel.SetDock(browse, Dock.Right); row.Children.Add(browse); row.Children.Add(path);
        var zip = new RadioButton { Content = "ZIP", IsChecked = !suggestion.EndsWith(".7z"), Margin = new Thickness(0, 0, 20, 0) };
        var seven = new RadioButton { Content = "7z (smaller)" };
        var format = new GroupBox { Header = "Archive format", Padding = new Thickness(8), Margin = new Thickness(0, 12, 0, 0), Content = new StackPanel { Orientation = Orientation.Horizontal, Children = { zip, seven } } };
        var level = new ComboBox { ItemsSource = new[] { "Store (no compression)", "Fast", "Normal", "Best" }, SelectedIndex = 2 };
        var password = new PasswordBox { Padding = new Thickness(3) };
        var again = new PasswordBox { Padding = new Thickness(3) };
        var split = new TextBox { Padding = new Thickness(3) };
        var sfx = new CheckBox { Content = "Make a self-extracting .exe (7z)" };
        var test = new CheckBox { Content = "Test the archive after packing" };
        var delete = new CheckBox { Content = "Move the files to the Recycle Bin after packing (tested first)" };
        var extra = new StackPanel { Margin = new Thickness(0, 10, 0, 0), Children = { sfx, test, delete } };
        foreach (CheckBox box in extra.Children) box.Margin = new Thickness(0, 2, 0, 2);
        var w = Make(owner, title, new StackPanel { Children = { Label("Archive name:"), row, format, Label("Compression method:"), level, Label("Split into pieces of (MB, empty = one file):"), split, Label("Password (optional):"), password, Label("Password again:"), again, extra } }, out var ok, closesOnOk: false);
        sfx.Checked += (_, _) => { seven.IsChecked = true; path.Text = Path.ChangeExtension(path.Text, ".exe"); split.Text = ""; split.IsEnabled = false; };
        sfx.Unchecked += (_, _) => { path.Text = Path.ChangeExtension(path.Text, seven.IsChecked == true ? ".7z" : ".zip"); split.IsEnabled = true; };
        int Pieces() => int.TryParse(split.Text.Trim(), out var mb) && mb > 0 ? mb : 0;
        zip.Checked += (_, _) => { sfx.IsChecked = false; path.Text = Path.ChangeExtension(path.Text, ".zip"); };
        seven.Checked += (_, _) => path.Text = Path.ChangeExtension(path.Text, sfx.IsChecked == true ? ".exe" : ".7z");
        browse.Click += (_, _) =>
        {
            var dlg = new SaveFileDialog { Filter = "ZIP archive|*.zip|7z archive|*.7z", FileName = Path.GetFileName(path.Text), InitialDirectory = Path.GetDirectoryName(path.Text), OverwritePrompt = false };
            if (dlg.ShowDialog(w) == true) { path.Text = dlg.FileName; seven.IsChecked = dlg.FileName.EndsWith(".7z", StringComparison.OrdinalIgnoreCase); zip.IsChecked = !seven.IsChecked; }
        };
        // the window stays open until what was typed is usable
        ok.Click += (_, _) =>
        {
            var target = path.Text.Trim();
            var problem = !Path.IsPathFullyQualified(target) ? "Give the full path of the archive." : password.Password != again.Password ? "The two passwords are not the same." : null;
            if (problem != null) { MessageBox.Show(w, problem, "Prime Extractor"); return; }
            if (split.Text.Trim().Length > 0 && Pieces() == 0) { MessageBox.Show(w, "Give the piece size as a whole number of MB.", "Prime Extractor"); return; }
            if (File.Exists(target) && MessageBox.Show(w, $"\"{target}\" already exists. Replace it?", "Prime Extractor", MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No) != MessageBoxResult.Yes) return;
            w.DialogResult = true;
        };
        return w.ShowDialog() == true ? new AddChoice(path.Text.Trim(), password.Password, new[] { 0, 1, 5, 9 }[level.SelectedIndex], Pieces(), sfx.IsChecked == true, test.IsChecked == true, delete.IsChecked == true) : null;
    }
}
