using Companion.Core.Localization;

namespace Companion.Core.Creatures;

/// <summary>
/// A creature's speech in every language its pack provides (lines.&lt;lang&gt;.json).
/// A language that lacks some keys borrows them from English, so a partial translation still works.
/// </summary>
public sealed class LocalizedLines
{
    private readonly Dictionary<string, LineSet> byLanguage;
    private readonly Dictionary<string, LineSet> resolved = new(StringComparer.OrdinalIgnoreCase);

    public LocalizedLines(IDictionary<string, LineSet> byLanguage)
    {
        if (byLanguage.Count == 0) throw new ArgumentException("At least one language is needed.", nameof(byLanguage));
        this.byLanguage = new Dictionary<string, LineSet>(byLanguage, StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>Wraps a single set of lines as English.</summary>
    public LocalizedLines(LineSet english) : this(new Dictionary<string, LineSet> { [LanguageMatcher.Fallback] = english }) { }

    public IReadOnlyCollection<string> Languages => byLanguage.Keys;

    /// <summary>The lines for the best match of <paramref name="language"/> (e.g. "de-CH" uses "de"), with English filling gaps.</summary>
    public LineSet For(string? language)
    {
        string best = LanguageMatcher.Best(language, byLanguage.Keys);
        if (resolved.TryGetValue(best, out var cached)) return cached;

        LineSet set = byLanguage[best];
        string english = LanguageMatcher.Best(LanguageMatcher.Fallback, byLanguage.Keys);
        if (!string.Equals(best, english, StringComparison.OrdinalIgnoreCase)) set = set.WithFallback(byLanguage[english]);
        resolved[best] = set;
        return set;
    }

    /// <summary>The language code <see cref="For"/> would use for <paramref name="language"/>.</summary>
    public string Resolve(string? language) => LanguageMatcher.Best(language, byLanguage.Keys);
}
