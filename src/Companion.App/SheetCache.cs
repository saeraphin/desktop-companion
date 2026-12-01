using System.Drawing.Imaging;

namespace Companion.App;

/// <summary>Loads sprite sheet images once and keeps them in memory, keyed by full path.</summary>
internal sealed class SheetCache : IDisposable
{
    private readonly Dictionary<string, Bitmap> sheets = new(StringComparer.OrdinalIgnoreCase);

    public Bitmap Get(string path)
    {
        if (sheets.TryGetValue(path, out Bitmap? cached)) return cached;
        // Copy into a 32bpp bitmap so the file isn't kept locked and drawing is fast.
        using var loaded = new Bitmap(path);
        var copy = new Bitmap(loaded.Width, loaded.Height, PixelFormat.Format32bppPArgb);
        using (Graphics g = Graphics.FromImage(copy))
        {
            g.Clear(Color.Transparent);
            g.DrawImage(loaded, new Rectangle(0, 0, loaded.Width, loaded.Height));
        }
        sheets[path] = copy;
        return copy;
    }

    public void Dispose()
    {
        foreach (Bitmap b in sheets.Values) b.Dispose();
        sheets.Clear();
    }
}
