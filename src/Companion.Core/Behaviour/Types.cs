using System.Drawing;

namespace Companion.Core.Behaviour;

public enum CompanionState
{
    Sit,
    Walk,
    Sleep,
    Happy,
    Fall,
    Drag,

    /// <summary>Trotting over to see what the cursor is up to.</summary>
    Curious,

    /// <summary>Absorbing a landing: a short crouch while skidding to a stop.</summary>
    Land,
}

public enum ParticleKind
{
    Heart,
    Zed,
}

/// <summary>A small floating effect (heart, "z"). Coordinates are in art pixels on the creature canvas.</summary>
public sealed class Particle
{
    public required ParticleKind Kind { get; init; }
    public float X { get; set; }
    public float Y { get; set; }
    public int Life { get; set; }
}

/// <summary>Something the companion wants to say, and for how long the balloon should stay up.</summary>
public readonly record struct Speech(string Text, TimeSpan Duration);

/// <summary>What the companion can perceive each tick. Supplied by the platform layer.</summary>
/// <param name="WorkArea">Usable area of the monitor the companion is on (excludes the taskbar), in screen pixels.
/// Its bottom is the floor.</param>
/// <param name="Cursor">Mouse position in screen pixels.</param>
/// <param name="Now">Current local time.</param>
/// <param name="Arena">Where a thrown companion can fly: walls and ceiling. Defaults to <paramref name="WorkArea"/>;
/// pass the whole virtual screen so throws can cross monitors.</param>
/// <param name="Platforms">Surfaces it can land on, stand on and walk off; their top edge is what counts
/// (e.g. window title bars, roadmap step 5). Null means none.</param>
public readonly record struct World(
    Rectangle WorkArea,
    Point Cursor,
    DateTime Now,
    Rectangle? Arena = null,
    IReadOnlyList<Rectangle>? Platforms = null)
{
    public Rectangle Bounds => Arena ?? WorkArea;

    public IReadOnlyList<Rectangle> Surfaces => Platforms ?? Array.Empty<Rectangle>();
}
