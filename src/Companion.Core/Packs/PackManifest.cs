using System.Text.Json;

namespace Companion.Core.Packs;

/// <summary>The contents of a pack's creature.json. See docs/creature-packs.md.</summary>
public sealed class PackManifest
{
    public string? Id { get; set; }
    public string? Name { get; set; }
    public string? Title { get; set; }
    public string? Credits { get; set; }
    public int Scale { get; set; } = 1;
    public bool PixelArt { get; set; } = true;
    public CanvasSize? Canvas { get; set; }
    public string Facing { get; set; } = "right";
    public float WalkSpeed { get; set; } = 0.5f;
    public float Gravity { get; set; } = 0.5f;
    /// <summary>Speech file prefix: "lines" loads lines.en.json, lines.de.json, ... ("lines.en.json" works too).</summary>
    public string Lines { get; set; } = "lines";
    public EffectsSection? Effects { get; set; }

    /// <summary>Behaviour animation name to sheet tag, optionally "tag:frameIndex" for a single frame.</summary>
    public Dictionary<string, string>? Animations { get; set; }

    public string? DefaultVariant { get; set; }
    public List<VariantSection>? Variants { get; set; }

    public sealed class CanvasSize
    {
        public int Width { get; set; }
        public int Height { get; set; }
    }

    public sealed class EffectsSection
    {
        public string? Sheet { get; set; }
        public HeartsSection? Hearts { get; set; }
        public PointSection? Zzz { get; set; }
    }

    public sealed class HeartsSection
    {
        public int MinX { get; set; }
        public int MaxX { get; set; }
        public int Y { get; set; }
    }

    public sealed class PointSection
    {
        public int X { get; set; }
        public int Y { get; set; }
    }

    public sealed class VariantSection
    {
        public string? Id { get; set; }
        public string? Name { get; set; }
        public string? Sheet { get; set; }
    }

    internal static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
    };
}
