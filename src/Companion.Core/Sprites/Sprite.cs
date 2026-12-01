namespace Companion.Core.Sprites;

/// <summary>
/// A pixel-art frame stored as text rows. Each character is a palette key;
/// '.' (or any key missing from the palette) is transparent.
/// Step 2 of the roadmap replaces this with PNG sprite sheets.
/// </summary>
public sealed class Sprite
{
    public const char Transparent = '.';

    private readonly string[] rows;

    public Sprite(params string[] rows)
    {
        ArgumentNullException.ThrowIfNull(rows);
        if (rows.Length == 0) throw new ArgumentException("A sprite needs at least one row.", nameof(rows));
        int width = rows[0].Length;
        for (int i = 0; i < rows.Length; i++)
        {
            if (rows[i].Length != width)
                throw new ArgumentException($"Row {i} is {rows[i].Length} wide, expected {width}.", nameof(rows));
        }
        this.rows = (string[])rows.Clone();
        Width = width;
        Height = rows.Length;
    }

    public int Width { get; }
    public int Height { get; }

    public char this[int x, int y] => rows[y][x];

    /// <summary>Returns a copy with some rows replaced, handy for blink/expression variants.</summary>
    public Sprite WithRows(params (int Row, string Text)[] changes)
    {
        string[] copy = (string[])rows.Clone();
        foreach (var (row, text) in changes) copy[row] = text;
        return new Sprite(copy);
    }

    public IEnumerable<char> DistinctKeys() => rows.SelectMany(r => r).Distinct();
}
