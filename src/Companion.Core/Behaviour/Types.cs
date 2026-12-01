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
/// <param name="WorkArea">Usable area of the monitor the companion is on (excludes the taskbar), in screen pixels.</param>
/// <param name="Cursor">Mouse position in screen pixels.</param>
/// <param name="Now">Current local time.</param>
public readonly record struct World(Rectangle WorkArea, Point Cursor, DateTime Now);
