using Companion.Core.Creatures;
using Companion.Core.Sprites;

namespace Companion.App;

/// <summary>Draws text-grid sprites as scaled blocks. Replaced by PNG sprite sheets in roadmap step 2.</summary>
internal sealed class SpriteRenderer : IDisposable
{
    private readonly Dictionary<char, SolidBrush> brushes = [];

    public SpriteRenderer(CreatureDefinition creature)
    {
        foreach (var (key, color) in creature.Palette) brushes[key] = new SolidBrush(color);
    }

    /// <param name="originX">Left edge in art pixels.</param>
    /// <param name="originY">Top edge in art pixels.</param>
    public void Draw(Graphics g, Sprite sprite, int originX, int originY, int scale, bool flip)
    {
        for (int y = 0; y < sprite.Height; y++)
        {
            for (int x = 0; x < sprite.Width; x++)
            {
                char key = sprite[flip ? sprite.Width - 1 - x : x, y];
                if (brushes.TryGetValue(key, out SolidBrush? brush))
                    g.FillRectangle(brush, (originX + x) * scale, (originY + y) * scale, scale, scale);
            }
        }
    }

    public void Dispose()
    {
        foreach (SolidBrush b in brushes.Values) b.Dispose();
        brushes.Clear();
    }
}
