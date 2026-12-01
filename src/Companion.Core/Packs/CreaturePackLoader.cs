using System.Drawing;
using System.Text.Json;
using Companion.Core.Behaviour;
using Companion.Core.Creatures;
using Companion.Core.Sprites;

namespace Companion.Core.Packs;

/// <summary>Loads a creature pack folder (creature.json + sheets + lines) into a <see cref="CreaturePack"/>.</summary>
public static class CreaturePackLoader
{
    public const string ManifestFileName = "creature.json";

    public static CreaturePack Load(string directory)
    {
        string dir = Path.GetFullPath(directory);
        string manifestPath = Path.Combine(dir, ManifestFileName);
        if (!File.Exists(manifestPath)) throw new PackLoadException($"No {ManifestFileName} in {dir}");

        PackManifest manifest;
        try
        {
            manifest = JsonSerializer.Deserialize<PackManifest>(File.ReadAllText(manifestPath), PackManifest.JsonOptions)
                ?? throw new PackLoadException($"{manifestPath} is empty.");
        }
        catch (JsonException e)
        {
            throw new PackLoadException($"{manifestPath}: invalid JSON ({e.Message})", e);
        }

        string id = Require(manifest.Id, "id", manifestPath);
        string name = Require(manifest.Name, "name", manifestPath);
        if (manifest.Variants is null || manifest.Variants.Count == 0)
            throw new PackLoadException($"{manifestPath}: 'variants' must list at least one variant with a sheet.");
        if (manifest.Scale < 1) throw new PackLoadException($"{manifestPath}: 'scale' must be 1 or more.");

        LocalizedLines lines = LoadLines(dir, manifest.Lines, manifestPath);
        var (particles, effects) = LoadEffects(dir, manifest, manifestPath);

        var variants = new List<CreatureDefinition>();
        foreach (var v in manifest.Variants)
        {
            string variantId = Require(v.Id, "variants[].id", manifestPath);
            string sheetPath = Path.Combine(dir, Require(v.Sheet, $"variants[{variantId}].sheet", manifestPath));
            AsepriteSheet sheet = AsepriteSheet.Load(sheetPath);
            if (!File.Exists(sheet.ImagePath)) throw new PackLoadException($"{sheetPath}: image not found: {sheet.ImagePath}");

            var animations = BuildAnimations(sheet, manifest.Animations, $"{manifestPath} ({variantId})");
            Size canvas = manifest.Canvas is { Width: > 0, Height: > 0 } c
                ? new Size(c.Width, c.Height)
                : new Size(sheet.Frames.Max(f => f.FrameSize.Width), sheet.Frames.Max(f => f.FrameSize.Height));

            var creature = new CreatureDefinition
            {
                PackId = id,
                VariantId = variantId,
                Name = name,
                Title = manifest.Title ?? name,
                VariantName = v.Name ?? variantId,
                Canvas = canvas,
                BaseScale = manifest.Scale,
                PixelArt = manifest.PixelArt,
                ArtFacesLeft = string.Equals(manifest.Facing, "left", StringComparison.OrdinalIgnoreCase),
                WalkSpeed = manifest.WalkSpeed,
                Gravity = manifest.Gravity,
                Animations = animations,
                Particles = particles,
                Effects = effects,
                Lines = lines,
                Credits = manifest.Credits,
            };

            foreach (string required in AnimationNames.Required)
            {
                if (!creature.HasAnimation(required))
                    throw new PackLoadException($"{manifestPath} ({variantId}): missing required animation '{required}' (or '{required}-left'/'{required}-right').");
            }
            variants.Add(creature);
        }

        return new CreaturePack(id, manifest.Title ?? name, dir, variants, manifest.DefaultVariant ?? variants[0].VariantId);
    }

    /// <summary>All sheet tags by name, then creature.json mappings ("tag" or "tag:frameIndex") on top.</summary>
    internal static Dictionary<string, Animation> BuildAnimations(AsepriteSheet sheet, IDictionary<string, string>? mappings, string source)
    {
        var animations = new Dictionary<string, Animation>(sheet.Tags, StringComparer.Ordinal);
        if (mappings is null) return animations;

        foreach (var (behaviourName, target) in mappings)
        {
            string tag = target;
            int? frameIndex = null;
            int colon = target.LastIndexOf(':');
            if (colon > 0 && int.TryParse(target.AsSpan(colon + 1), out int idx))
            {
                tag = target[..colon];
                frameIndex = idx;
            }

            if (!sheet.Tags.TryGetValue(tag, out var anim))
                throw new PackLoadException($"{source}: animation '{behaviourName}' maps to unknown tag '{tag}'.");
            try
            {
                animations[behaviourName] = frameIndex is int i ? anim.Single(i) : anim;
            }
            catch (ArgumentOutOfRangeException e)
            {
                throw new PackLoadException($"{source}: '{behaviourName}': {e.Message}", e);
            }
        }
        return animations;
    }

    /// <summary>
    /// Loads every "&lt;prefix&gt;.&lt;lang&gt;.json" in the pack. The manifest's "lines" value gives the prefix,
    /// either as "lines" or as one of the files, e.g. "lines.en.json".
    /// </summary>
    private static LocalizedLines LoadLines(string dir, string? spec, string manifestPath)
    {
        string prefix = LinesPrefix(spec);
        var byLanguage = new Dictionary<string, LineSet>(StringComparer.OrdinalIgnoreCase);
        foreach (string path in Directory.EnumerateFiles(dir, prefix + ".*.json"))
        {
            string name = Path.GetFileNameWithoutExtension(path); // e.g. "lines.de"
            string language = name[(prefix.Length + 1)..];
            if (language.Length == 0 || language.Contains('.')) continue;
            try
            {
                var lines = JsonSerializer.Deserialize<Dictionary<string, string[]>>(File.ReadAllText(path), PackManifest.JsonOptions)
                    ?? throw new PackLoadException($"{path} is empty.");
                byLanguage[language] = new LineSet(lines);
            }
            catch (JsonException e)
            {
                throw new PackLoadException($"{path}: invalid JSON ({e.Message})", e);
            }
        }
        if (byLanguage.Count == 0)
            throw new PackLoadException($"{manifestPath}: no speech files found (expected {prefix}.en.json and optionally {prefix}.de.json, ...).");
        return new LocalizedLines(byLanguage);
    }

    internal static string LinesPrefix(string? spec)
    {
        string s = string.IsNullOrWhiteSpace(spec) ? "lines" : spec.Trim();
        if (s.EndsWith(".json", StringComparison.OrdinalIgnoreCase)) s = s[..^5];
        int dot = s.LastIndexOf('.');
        if (dot > 0) s = s[..dot]; // "lines.en" -> "lines"
        return s;
    }

    private static (Dictionary<ParticleKind, Animation>, EffectsLayout) LoadEffects(string dir, PackManifest manifest, string manifestPath)
    {
        var particles = new Dictionary<ParticleKind, Animation>();
        var e = manifest.Effects;
        int canvasWidth = manifest.Canvas?.Width ?? 0;
        var layout = new EffectsLayout(
            e?.Hearts?.MinX ?? canvasWidth / 6,
            e?.Hearts?.MaxX ?? canvasWidth / 2,
            e?.Hearts?.Y ?? 0,
            e?.Zzz?.X ?? canvasWidth * 2 / 3,
            e?.Zzz?.Y ?? 0);

        if (e?.Sheet is { Length: > 0 } sheetFile)
        {
            AsepriteSheet sheet = AsepriteSheet.Load(Path.Combine(dir, sheetFile));
            if (sheet.Tags.TryGetValue("heart", out var heart)) particles[ParticleKind.Heart] = heart;
            if (sheet.Tags.TryGetValue("zzz", out var zzz)) particles[ParticleKind.Zed] = zzz;
            if (particles.Count == 0)
                throw new PackLoadException($"{manifestPath}: effects sheet has neither a 'heart' nor a 'zzz' tag.");
        }
        return (particles, layout);
    }

    private static string Require(string? value, string field, string source) =>
        string.IsNullOrWhiteSpace(value) ? throw new PackLoadException($"{source}: '{field}' is required.") : value;
}
