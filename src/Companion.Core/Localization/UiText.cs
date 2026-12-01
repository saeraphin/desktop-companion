using System.Text.Json;

namespace Companion.Core.Localization;

/// <summary>
/// Interface text (menus, notifications) in several languages, loaded from ui.&lt;lang&gt;.json files.
/// Missing keys fall back to English, then to the key itself. Placeholders look like {name}.
/// </summary>
public sealed class UiText
{
    private readonly Dictionary<string, Dictionary<string, string>> languages;
    private readonly Dictionary<string, string> current;
    private readonly Dictionary<string, string> english;

    private UiText(Dictionary<string, Dictionary<string, string>> languages, string language)
    {
        this.languages = languages;
        Language = language;
        current = languages[language];
        english = languages[LanguageMatcher.Best(LanguageMatcher.Fallback, languages.Keys)];
    }

    /// <summary>The language in use, e.g. "de".</summary>
    public string Language { get; }

    public IReadOnlyCollection<string> AvailableLanguages => languages.Keys;

    /// <param name="jsonByLanguage">Language code to the contents of its ui.&lt;lang&gt;.json.</param>
    /// <param name="requested">Preferred language (culture name); null picks English.</param>
    public static UiText Load(IDictionary<string, string> jsonByLanguage, string? requested)
    {
        var languages = new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);
        var options = new JsonSerializerOptions { ReadCommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };
        foreach (var (language, json) in jsonByLanguage)
        {
            languages[language] = JsonSerializer.Deserialize<Dictionary<string, string>>(json, options)
                ?? new Dictionary<string, string>();
        }
        if (languages.Count == 0) languages[LanguageMatcher.Fallback] = new Dictionary<string, string>();
        return new UiText(languages, LanguageMatcher.Best(requested, languages.Keys));
    }

    /// <summary>The same texts in another language.</summary>
    public UiText WithLanguage(string? requested) => new(languages, LanguageMatcher.Best(requested, languages.Keys));

    public IReadOnlyCollection<string> KeysOf(string language) =>
        languages.TryGetValue(language, out var d) ? d.Keys : Array.Empty<string>();

    /// <summary>The text for <paramref name="key"/> with {placeholders} filled in.</summary>
    public string Get(string key, params (string Name, object? Value)[] args)
    {
        string text = current.TryGetValue(key, out var t) ? t
            : english.TryGetValue(key, out var e) ? e
            : key;
        foreach (var (name, value) in args)
            text = text.Replace("{" + name + "}", value?.ToString() ?? "", StringComparison.Ordinal);
        return text;
    }
}
