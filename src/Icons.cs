using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace PrimeExtractor;

/// <summary>The toolbar pictures (drawn here, our own) and the Windows icons for files and folders.</summary>
public static class Icons
{
    // each shape: fill colour and path, on a 48 x 48 sheet
    private static ImageSource Draw(params (string Fill, string Path)[] shapes)
    {
        var group = new DrawingGroup();
        group.Children.Add(new GeometryDrawing(Brushes.Transparent, null, new RectangleGeometry(new Rect(0, 0, 48, 48))));
        foreach (var (fill, path) in shapes)
        {
            var c = (Color)ColorConverter.ConvertFromString(fill);
            var light = Color.FromRgb((byte)(c.R + (255 - c.R) / 2), (byte)(c.G + (255 - c.G) / 2), (byte)(c.B + (255 - c.B) / 2));
            var brush = new LinearGradientBrush(light, c, 75);
            var edge = new Pen(new SolidColorBrush(Color.FromRgb((byte)(c.R * 6 / 10), (byte)(c.G * 6 / 10), (byte)(c.B * 6 / 10))), 1);
            group.Children.Add(new GeometryDrawing(brush, edge, Geometry.Parse(path)));
        }
        var image = new DrawingImage(group); image.Freeze();
        return image;
    }

    public static readonly ImageSource Add = Draw(("#C98A2E", "M4,20 L36,20 36,44 4,44 Z"), ("#E5B25A", "M2,14 L38,14 38,21 2,21 Z"), ("#2E9E4B", "M32,2 L40,2 40,8 46,8 46,16 40,16 40,22 32,22 32,16 26,16 26,8 32,8 Z"));
    public static readonly ImageSource Extract = Draw(("#D99A1E", "M3,10 L18,10 22,15 42,15 42,42 3,42 Z"), ("#F4C84A", "M9,22 L47,22 41,43 3,43 Z"), ("#2F7FE0", "M22,30 L22,13 16,13 27,2 38,13 32,13 32,30 Z"));
    public static readonly ImageSource Test = Draw(("#4F7FC4", "M8,6 L40,6 40,45 8,45 Z"), ("#F2F4F8", "M12,11 L36,11 36,41 12,41 Z"), ("#B9C2D0", "M17,2 L31,2 31,10 17,10 Z"), ("#2E9E4B", "M15,26 L19,22 23,26 32,16 36,20 23,35 Z"));
    public static readonly ImageSource View = Draw(("#EEF1F7", "M8,3 L30,3 40,13 40,45 8,45 Z"), ("#7D8CA3", "M13,16 L32,16 32,19 13,19 Z M13,23 L28,23 28,26 13,26 Z"), ("#8B5A2B", "M33,34 L37,30 46,39 42,43 Z"), ("#5AA9E6", "M26,18 A9.5,9.5 0 1 0 26.1,18 Z"));
    public static readonly ImageSource Delete = Draw(("#C9352B", "M11,14 L37,14 34,45 14,45 Z"), ("#E2574C", "M7,8 L41,8 41,14 7,14 Z"), ("#A32A22", "M18,3 L30,3 30,8 18,8 Z"), ("#F6D5D2", "M17,19 L20,19 21,40 18,40 Z M23,19 L26,19 26,40 23,40 Z M29,19 L32,19 30,40 27,40 Z"));
    public static readonly ImageSource Find = Draw(("#8B5A2B", "M28,31 L33,26 46,39 41,44 Z"), ("#C9A227", "M19,3 A16,16 0 1 0 19.1,3 Z"), ("#BFE3F7", "M19,8 A11,11 0 1 0 19.1,8 Z"));
    public static readonly ImageSource Info = Draw(("#2F6FD0", "M24,3 A21,21 0 1 0 24.1,3 Z"), ("#FFFFFF", "M20,20 L28,20 28,37 20,37 Z M24,9 A4.2,4.2 0 1 0 24.1,9 Z"));

    public static readonly ImageSource Mount = Draw(("#9AA7BD", "M24,4 A18,18 0 1 0 24.1,4 Z"), ("#E8ECF4", "M24,15 A7,7 0 1 0 24.1,15 Z"), ("#2E9E4B", "M28,30 L36,30 36,22 42,22 42,30 47,30 39,45 31,30 Z"));
    public static readonly ImageSource Scan = Draw(("#2F7A4F", "M24,3 L43,10 C43,28 36,40 24,45 C12,40 5,28 5,10 Z"), ("#FFFFFF", "M14,23 L19,18 23,22 31,13 36,18 23,32 Z"));
    public static readonly ImageSource Convert = Draw(("#7A52C7", "M6,20 C8,8 24,3 34,11 L40,6 41,23 24,22 30,17 C23,12 14,13 12,22 Z"), ("#D9822B", "M42,28 C40,40 24,45 14,37 L8,42 7,25 24,26 18,31 C25,36 34,35 36,26 Z"));

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct ShellInfo
    {
        public IntPtr Icon; public int Index; public uint Attributes;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)] public string Name;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 80)] public string Type;
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] private static extern IntPtr SHGetFileInfo(string path, uint attributes, ref ShellInfo info, uint size, uint flags);
    [DllImport("user32.dll")] private static extern bool DestroyIcon(IntPtr icon);

    private static readonly Dictionary<string, (ImageSource? Image, string Type)> Cache = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Windows' own small icon and type name for this kind of file (the file itself need not exist).</summary>
    public static (ImageSource? Image, string Type) For(string name, bool folder, bool drive = false)
    {
        var key = drive ? name : folder ? "\\folder" : System.IO.Path.GetExtension(name);
        if (Cache.TryGetValue(key, out var known)) return known;
        var info = new ShellInfo();
        const uint Icon = 0x100, Small = 0x1, TypeName = 0x400, ByAttributes = 0x10;
        var probe = drive ? name : folder ? "folder" : "file" + key;
        SHGetFileInfo(probe, folder ? 0x10u : 0x80u, ref info, (uint)Marshal.SizeOf<ShellInfo>(), Icon | Small | TypeName | (drive ? 0 : ByAttributes));
        ImageSource? image = null;
        if (info.Icon != IntPtr.Zero)
        {
            image = Imaging.CreateBitmapSourceFromHIcon(info.Icon, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
            image.Freeze(); DestroyIcon(info.Icon);
        }
        return Cache[key] = (image, info.Type ?? "");
    }
}
