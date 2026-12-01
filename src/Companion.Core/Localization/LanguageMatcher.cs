namespace Companion.Core.Localization;

/// <summary>Picks the best available language for a requested one, e.g. "de-CH" -> "de".</summary>
public static class LanguageMatcher
{
    public const string Fallback = "en";

    /// <param name="requested">A culture name such as "de-CH", "fr" or "en-US"; null or empty means "no preference".</param>
    /// <param name="available">Language codes that exist (e.g. "en", "de", "fr").</param>
    public static string Best(string? requested, IEnumerable<string> available)
    {
        var list = available.ToList();
        if (list.Count == 0) throw new ArgumentException("No languages available.", nameof(available));

        if (!string.IsNullOrWhiteSpace(requested))
        {
            string? exact = list.FirstOrDefault(l => string.Equals(l, requested, StringComparison.OrdinalIgnoreCase));
            if (exact is not null) return exact;

            string baseLanguage = requested.Split('-', '_')[0];
            string? same = list.FirstOrDefault(l => string.Equals(l, baseLanguage, StringComparison.OrdinalIgnoreCase))
                ?? list.FirstOrDefault(l => l.StartsWith(baseLanguage + "-", StringComparison.OrdinalIgnoreCase));
            if (same is not null) return same;
        }

        return list.FirstOrDefault(l => string.Equals(l, Fallback, StringComparison.OrdinalIgnoreCase)) ?? list[0];
    }
}
