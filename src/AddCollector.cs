using System.IO;
using System.IO.Pipes;

namespace PrimeExtractor;

/// <summary>
/// Explorer starts the program once for every selected file. For "Add to archive" the first copy gathers the
/// paths of the others, so one window opens with all of them.
/// </summary>
public static class AddCollector
{
    private static readonly string Name = "PrimeExtractor.Add." + Environment.UserName;
    private static Mutex? _first;

    /// <summary>All the paths to pack, or null when another copy has taken this one over.</summary>
    public static List<string>? Collect(string path)
    {
        _first = new Mutex(true, Name, out var first);
        if (!first) { _first.Dispose(); _first = null; return Send(path) ? null : new() { path }; }
        var paths = new List<string> { path };
        try
        {
            while (true)
            {
                using var pipe = new NamedPipeServerStream(Name, PipeDirection.In, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
                using var quiet = new CancellationTokenSource(1200);   // nobody new for a moment: that was all
                try { pipe.WaitForConnectionAsync(quiet.Token).GetAwaiter().GetResult(); }
                catch (OperationCanceledException) { break; }
                using var reader = new StreamReader(pipe);
                if (reader.ReadLine() is { Length: > 0 } line) paths.Add(line);
            }
        }
        catch (IOException) { }
        _first.ReleaseMutex(); _first.Dispose(); _first = null;
        return paths.Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(p => p, StringComparer.CurrentCultureIgnoreCase).ToList();
    }

    private static bool Send(string path)
    {
        try
        {
            using var pipe = new NamedPipeClientStream(".", Name, PipeDirection.Out, PipeOptions.CurrentUserOnly);
            pipe.Connect(5000);
            using var writer = new StreamWriter(pipe);
            writer.WriteLine(path);
            return true;
        }
        catch (Exception ex) when (ex is IOException or TimeoutException or UnauthorizedAccessException) { return false; }
    }
}
