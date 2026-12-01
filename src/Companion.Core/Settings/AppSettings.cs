using System.Text.Json;
using System.Text.Json.Serialization;
using Companion.Core.Behaviour;

namespace Companion.Core.Settings;

/// <summary>What the app remembers between runs.</summary>
public sealed class AppSettings
{
    /// <summary>Id of the active creature pack.</summary>
    public string? Creature { get; set; }

    /// <summary>Id of the active variant (coat) inside that pack.</summary>
    public string? Variant { get; set; }

    /// <summary>Size multiplier on top of the pack's own scale and the display scaling (1 = pack default).</summary>
    public double Zoom { get; set; } = DefaultZoom;

    /// <summary>Language code ("en", "de", "fr"), or null to follow the Windows display language.</summary>
    public string? Language { get; set; }

    /// <summary>How lively the companion is.</summary>
    public ActivityLevel Activity { get; set; } = ActivityLevel.Normal;

    public const double DefaultZoom = 2.0;
    public const double MinZoom = 0.5;
    public const double MaxZoom = 6.0;

    /// <summary><see cref="Zoom"/> clamped to a sane range (a hand-edited file may hold anything).</summary>
    public double EffectiveZoom => double.IsFinite(Zoom) ? Math.Clamp(Zoom, MinZoom, MaxZoom) : DefaultZoom;

    /// <summary>
    /// Whole-number art-to-screen scale, so pixel art stays crisp:
    /// pack scale x display scaling x zoom, rounded, at least 1.
    /// </summary>
    public int ScaleFor(int packScale, double dpiScale) =>
        Math.Max(1, (int)Math.Round(packScale * dpiScale * EffectiveZoom, MidpointRounding.AwayFromZero));
}

/// <summary>Reads and writes <see cref="AppSettings"/> as JSON. A missing or broken file gives defaults.</summary>
public sealed class SettingsStore
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        Converters = { new JsonStringEnumConverter() },
    };

    public SettingsStore(string path)
    {
        Path = path;
    }

    public string Path { get; }

    public AppSettings Load()
    {
        try
        {
            if (File.Exists(Path))
                return JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(Path), Options) ?? new AppSettings();
        }
        catch (JsonException) { }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
        return new AppSettings();
    }

    public void Save(AppSettings settings)
    {
        string? dir = System.IO.Path.GetDirectoryName(Path);
        if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
        string temp = Path + ".tmp";
        File.WriteAllText(temp, JsonSerializer.Serialize(settings, Options));
        File.Move(temp, Path, overwrite: true);
    }
}
