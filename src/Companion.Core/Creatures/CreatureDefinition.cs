using System.Drawing;
using Companion.Core.Behaviour;
using Companion.Core.Sprites;

namespace Companion.Core.Creatures;

/// <summary>Where floating effects appear, in art pixels on the canvas (for a creature facing right).</summary>
public sealed record EffectsLayout(int HeartMinX, int HeartMaxX, int HeartY, int ZzzX, int ZzzY);

/// <summary>
/// One playable creature: a pack plus one of its variants (coats). Loaded from a creature pack by
/// <see cref="Packs.CreaturePackLoader"/>. Behaviour code is shared by all creatures.
/// </summary>
public sealed class CreatureDefinition
{
    public required string PackId { get; init; }
    public required string VariantId { get; init; }

    /// <summary>The creature's own name, used in speech ("I'm {name}") and menus.</summary>
    public required string Name { get; init; }

    /// <summary>Pack title for menus, e.g. "Biscuit (8 coats)".</summary>
    public required string Title { get; init; }

    public required string VariantName { get; init; }

    /// <summary>Canvas size in art pixels. Frames are drawn bottom-aligned and horizontally centred.</summary>
    public required Size Canvas { get; init; }

    /// <summary>Art pixels to screen pixels at 100% display scaling.</summary>
    public int BaseScale { get; init; } = 1;

    /// <summary>True for pixel art: scale with nearest-neighbour sampling.</summary>
    public bool PixelArt { get; init; } = true;

    /// <summary>Which way the art faces in animations without a -left/-right suffix.</summary>
    public bool ArtFacesLeft { get; init; }

    /// <summary>Walking speed in art pixels per tick.</summary>
    public float WalkSpeed { get; init; } = 0.5f;

    /// <summary>Gravity in art pixels per tick squared.</summary>
    public float Gravity { get; init; } = 0.5f;

    public required IReadOnlyDictionary<string, Animation> Animations { get; init; }
    public required IReadOnlyDictionary<ParticleKind, Animation> Particles { get; init; }
    public required EffectsLayout Effects { get; init; }
    /// <summary>Speech in every language the pack provides.</summary>
    public required LocalizedLines Lines { get; init; }
    public string? Credits { get; init; }

    public bool HasAnimation(string name) =>
        Animations.ContainsKey(name)
        || Animations.ContainsKey(name + AnimationNames.LeftSuffix)
        || Animations.ContainsKey(name + AnimationNames.RightSuffix);

    /// <summary>
    /// Finds the animation to play for <paramref name="name"/> and whether to mirror it, following
    /// <see cref="AnimationNames.Fallbacks"/> when the creature lacks it.
    /// </summary>
    public (Animation Animation, bool Flip) Resolve(string name, bool facingLeft)
    {
        string? current = name;
        var seen = new HashSet<string>(StringComparer.Ordinal);
        while (current is not null && seen.Add(current))
        {
            string wanted = current + (facingLeft ? AnimationNames.LeftSuffix : AnimationNames.RightSuffix);
            string opposite = current + (facingLeft ? AnimationNames.RightSuffix : AnimationNames.LeftSuffix);
            if (Animations.TryGetValue(wanted, out var directional)) return (directional, false);
            if (Animations.TryGetValue(current, out var plain)) return (plain, facingLeft != ArtFacesLeft);
            if (Animations.TryGetValue(opposite, out var mirrored)) return (mirrored, true);
            current = AnimationNames.Fallbacks.TryGetValue(current, out var next) ? next : null;
        }
        throw new KeyNotFoundException($"Creature '{PackId}/{VariantId}' has no '{name}' animation or fallback.");
    }

    public override string ToString() => $"{PackId}/{VariantId}";
}
