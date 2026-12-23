using System.IO;
using System.IO.Compression;
using PrimeExtractor;
using Xunit;

public sealed class EngineTests : IDisposable
{
    private readonly string _dir = Directory.CreateTempSubdirectory("pe-test").FullName;
    public void Dispose() => Directory.Delete(_dir, true);
    private string At(string name) => Path.Combine(_dir, name);

    private string Source()
    {
        var src = At("data");
        Directory.CreateDirectory(Path.Combine(src, "sub folder"));
        File.WriteAllText(Path.Combine(src, "a[1] *note.txt".Replace("*", "")), "hello");
        File.WriteAllText(Path.Combine(src, "sub folder", "اردو.txt"), "salam");
        File.WriteAllText(Path.Combine(src, "-dash @at.txt"), "x");
        return src;
    }

    [Theory]
    [InlineData("a.zip", "")]
    [InlineData("a.7z", "")]
    [InlineData("b.zip", "pass 123\"x")]
    [InlineData("b.7z", "pass 123\"x")]
    public async Task Make_list_test_and_extract(string name, string password)
    {
        var made = await ArchiveEngine.CreateAsync(At(name), new[] { Source() }, password);
        Assert.True(made.Ok, made.Message);
        var (listed, entries) = await ArchiveEngine.ListAsync(At(name), password);
        Assert.True(listed.Ok, listed.Message);
        Assert.Equal(3, entries.Count(e => !e.IsFolder));
        Assert.True((await ArchiveEngine.TestAsync(At(name), password)).Ok);
        Assert.True((await ArchiveEngine.ExtractAsync(At(name), At("out"), null, password)).Ok);
        Assert.Equal("salam", File.ReadAllText(At(@"out\data\sub folder\اردو.txt")));
        // only the chosen ones, names with brackets, dash and @ included
        Assert.True((await ArchiveEngine.ExtractAsync(At(name), At("one"), new[] { @"data\a[1] note.txt", @"data\-dash @at.txt" }, password)).Ok);
        Assert.Equal(2, Directory.GetFiles(At("one"), "*", SearchOption.AllDirectories).Length);
        if (password.Length > 0)
        {
            var wrong = await ArchiveEngine.ExtractAsync(At(name), At("bad"), null, "nope");
            Assert.False(wrong.Ok);
            Assert.True(wrong.NeedsPassword, wrong.Message);
        }
    }

    [Fact]
    public async Task Names_hidden_by_password_ask_for_it()
    {
        await ArchiveEngine.CreateAsync(At("h.7z"), new[] { Source() }, "secret");
        var (result, entries) = await ArchiveEngine.ListAsync(At("h.7z"));
        Assert.True(result.NeedsPassword, result.Message);
        Assert.Empty(entries);
    }

    [Fact]
    public async Task A_zip_cannot_write_outside_the_chosen_folder()
    {
        using (var zip = ZipFile.Open(At("evil.zip"), ZipArchiveMode.Create))
            foreach (var bad in new[] { "../../escaped.txt", "..\\escaped2.txt" })
            {
                using var w = new StreamWriter(zip.CreateEntry(bad).Open()); w.Write("x");
            }
        await ArchiveEngine.ExtractAsync(At("evil.zip"), At(@"deep\er\out"));
        Assert.All(Directory.GetFiles(_dir, "escaped*", SearchOption.AllDirectories), f => Assert.StartsWith(At(@"deep\er\out"), f));
    }

    [Fact]
    public async Task A_broken_file_fails_politely()
    {
        File.WriteAllText(At("junk.rar"), "this is not an archive");
        var (result, entries) = await ArchiveEngine.ListAsync(At("junk.rar"));
        Assert.False(result.Ok);
        Assert.Empty(entries);
    }

    [Fact]
    public async Task Real_disk_images_and_rar_files_open()
    {
        foreach (var file in (Environment.GetEnvironmentVariable("PE_SAMPLES") ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries))
        {
            var (result, entries) = await ArchiveEngine.ListAsync(file);
            Assert.True(result.Ok, file + ": " + result.Message);
            Assert.NotEmpty(entries);
        }
    }
}

public sealed class ChangeTests : IDisposable
{
    private readonly string _dir = Directory.CreateTempSubdirectory("pe-change").FullName;
    public void Dispose() => Directory.Delete(_dir, true);

    [Theory]
    [InlineData("c.zip")]
    [InlineData("c.7z")]
    public async Task Add_and_delete_inside_an_archive(string name)
    {
        var src = Path.Combine(_dir, "data"); Directory.CreateDirectory(Path.Combine(src, "sub"));
        File.WriteAllText(Path.Combine(src, "keep.txt"), "k"); File.WriteAllText(Path.Combine(src, "sub", "gone.txt"), "g");
        var archive = Path.Combine(_dir, name);
        Assert.True((await ArchiveEngine.CreateAsync(archive, new[] { src }, level: 9)).Ok);
        var extra = Path.Combine(_dir, "extra.txt"); File.WriteAllText(extra, "e");
        Assert.True((await ArchiveEngine.ChangeAsync(archive, new[] { extra }, false)).Ok);
        Assert.True((await ArchiveEngine.ChangeAsync(archive, new[] { @"data\sub" }, true)).Ok);
        var (_, entries) = await ArchiveEngine.ListAsync(archive);
        Assert.Equal(new[] { @"data\keep.txt", "extra.txt" }, entries.Where(e => !e.IsFolder).Select(e => e.Path).Order());
        Assert.DoesNotContain(entries, e => e.Path.StartsWith(@"data\sub"));
    }
}

public sealed class MoreTests : IDisposable
{
    private readonly string _dir = Directory.CreateTempSubdirectory("pe-more").FullName;
    public void Dispose() => Directory.Delete(_dir, true);
    private string At(string n) => Path.Combine(_dir, n);

    private string Source()
    {
        var src = At("data"); Directory.CreateDirectory(Path.Combine(src, "old"));
        var bytes = new byte[2_500_000]; new Random(1).NextBytes(bytes);
        File.WriteAllBytes(Path.Combine(src, "old", "big.bin"), bytes);
        return src;
    }

    [Fact]
    public async Task Split_into_pieces_and_rename_and_self_extract()
    {
        var made = await ArchiveEngine.CreateAsync(At("s.7z"), new[] { Source() }, "pw", volumeMb: 1);
        Assert.True(made.Ok, made.Message);
        Assert.True(File.Exists(At("s.7z.003")));
        Assert.True((await ArchiveEngine.TestAsync(At("s.7z.001"), "pw")).Ok);
        Assert.False((await ArchiveEngine.CreateAsync(At("s.7z"), new[] { At("data") }, volumeMb: 1)).Ok);   // pieces are never overwritten

        Assert.True((await ArchiveEngine.CreateAsync(At("r.zip"), new[] { At("data") })).Ok);
        var renamed = await ArchiveEngine.RenameAsync(At("r.zip"), @"data\old", @"data\new");
        Assert.True(renamed.Ok, renamed.Message);
        var (_, entries) = await ArchiveEngine.ListAsync(At("r.zip"));
        Assert.Contains(entries, e => e.Path == @"data\new\big.bin" && e.Crc.Length == 8);

        Assert.True((await ArchiveEngine.CreateAsync(At("x.exe"), new[] { At("data") }, selfExtract: true)).Ok);
        Assert.Equal((byte)'M', File.ReadAllBytes(At("x.exe"))[0]);
        Assert.True((await ArchiveEngine.ListAsync(At("x.exe"))).Entries.Count > 0);
    }

    [Fact]
    public async Task An_iso_mounts_as_a_drive_and_unmounts()
    {
        var iso = (Environment.GetEnvironmentVariable("PE_MOUNT") ?? "");
        if (iso.Length == 0) return;
        var (drive, error) = await SystemTools.MountAsync(iso);
        Assert.True(drive != null, error);
        try { Assert.NotEmpty(Directory.GetFileSystemEntries(drive!)); }
        finally { Assert.Equal("", await SystemTools.UnmountDriveAsync(drive![0])); }
        Assert.False(Directory.Exists(drive));
    }
}
