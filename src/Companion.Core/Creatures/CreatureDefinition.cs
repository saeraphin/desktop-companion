using System.Drawing;
using Companion.Core.Behaviour;
using Companion.Core.Sprites;

namespace Companion.Core.Creatures;

/// <summary>
/// Everything that makes a creature itself: art, palette, lines and tuning.
/// Behaviour code is shared by all creatures. In step 2 this is loaded from a creature pack folder.
/// </summary>
public sealed class CreatureDefinition
{
    public required string Id { get; init; }
    public required string Name { get; init; }

    /// <summary>Canvas size in art pixels. Frames are drawn bottom-aligned and horizontally centred.</summary>
    public required Size Canvas { get; init; }

    public required IReadOnlyDictionary<char, Color> Palette { get; init; }
    public required IReadOnlyDictionary<string, Animation> Animations { get; init; }
    public required IReadOnlyDictionary<ParticleKind, Sprite> Particles { get; init; }
    public required LineSet Lines { get; init; }

    /// <summary>Walking speed in art pixels per tick.</summary>
    public float WalkSpeed { get; init; } = 0.5f;

    /// <summary>Gravity in art pixels per tick squared.</summary>
    public float Gravity { get; init; } = 0.5f;

    public Animation GetAnimation(string name) =>
        Animations.TryGetValue(name, out var a)
            ? a
            : throw new KeyNotFoundException($"Creature '{Id}' has no '{name}' animation.");

    public bool HasAnimation(string name) => Animations.ContainsKey(name);
}
