using System.Globalization;
using System.Reflection;
using Companion.Core.Localization;

namespace Companion.App;

/// <summary>Loads the interface text embedded in the exe (Strings/ui.&lt;lang&gt;.json).</summary>
internal static class UiStrings
{
    /// <summary>Language names shown in the Language menu, in their own language.</summary>
    public static readonly IReadOnlyDictionary<string, string> NativeNames = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["en"] = "English",
        ["de"] = "Deutsch",
        ["fr"] = "Français",
    };

    /// <param name="language">A language code, or null to follow the Windows display language.</param>
    public static UiText Load(string? language)
    {
        var assembly = Assembly.GetExecutingAssembly();
        var json = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (string resource in assembly.GetManifestResourceNames())
        {
            // Logical names are "ui.<lang>.json" (see Companion.App.csproj).
            if (!resource.StartsWith("ui.", StringComparison.Ordinal) || !resource.EndsWith(".json", StringComparison.Ordinal)) continue;
            string code = resource["ui.".Length..^".json".Length];
            using Stream stream = assembly.GetManifestResourceStream(resource)!;
            using var reader = new StreamReader(stream);
            json[code] = reader.ReadToEnd();
        }
        return UiText.Load(json, Effective(language));
    }

    /// <summary>The language to use: the chosen one, or the Windows display language when none is chosen.</summary>
    public static string Effective(string? language) =>
        string.IsNullOrWhiteSpace(language) ? CultureInfo.CurrentUICulture.Name : language;

    public static string NativeName(string code) =>
        NativeNames.TryGetValue(code, out var name) ? name : CultureInfo.GetCultureInfo(code).NativeName;
}
