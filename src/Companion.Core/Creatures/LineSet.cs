namespace Companion.Core.Creatures;

/// <summary>Speech lines in one language, keyed by <see cref="LineKeys"/>; each key has one or more variants.</summary>
public sealed class LineSet
{
    private readonly Dictionary<string, string[]> lines;

    public LineSet(IDictionary<string, string[]> lines)
    {
        this.lines = new Dictionary<string, string[]>(lines, StringComparer.Ordinal);
    }

    public IReadOnlyCollection<string> Keys => lines.Keys;

    public bool Has(string key) => lines.TryGetValue(key, out var v) && v.Length > 0;

    public IReadOnlyList<string> All(string key) =>
        lines.TryGetValue(key, out var v) ? v : Array.Empty<string>();

    /// <summary>A random variant, or the key itself if missing (so gaps are visible, not crashes).</summary>
    public string Pick(string key, Random random) =>
        lines.TryGetValue(key, out var v) && v.Length > 0 ? v[random.Next(v.Length)] : key;

    /// <summary>These lines, with any key that's missing or empty taken from <paramref name="fallback"/>.</summary>
    public LineSet WithFallback(LineSet fallback)
    {
        var merged = new Dictionary<string, string[]>(fallback.lines, StringComparer.Ordinal);
        foreach (var (key, value) in lines)
        {
            if (value.Length > 0) merged[key] = value;
        }
        return new LineSet(merged);
    }
}
