namespace Companion.Core.Behaviour;

/// <summary>
/// Tuning for flight after a throw or drop. Speeds are in screen pixels per tick (20 ticks per second);
/// gravity comes from the creature pack, scaled like the art.
/// </summary>
public static class Physics
{
    /// <summary>Horizontal speed kept each tick in the air (a little air resistance).</summary>
    public const float AirDrag = 0.99f;

    /// <summary>Share of speed kept when pushed back by a side wall or the ceiling.</summary>
    public const float WallBounce = 0.5f;

    /// <summary>
    /// Cats don't bounce: they absorb a landing by crouching, then skid out the sideways speed.
    /// Impacts faster than this (art pixels per tick) get a crouch.
    /// </summary>
    public const float SoftLandingSpeed = 3f;

    /// <summary>Crouch length per art pixel per tick of impact speed, and its limits.</summary>
    public const float CrouchTicksPerSpeed = 1.2f;
    public const int MinCrouchTicks = 4;
    public const int MaxCrouchTicks = 18;

    /// <summary>Share of sideways speed kept each tick while skidding after a landing.</summary>
    public const float SkidFriction = 0.82f;

    /// <summary>Fastest throw, in creature widths per tick, so a wild flick can't fling it into orbit.</summary>
    public const float MaxThrowWidthsPerTick = 0.8f;

    /// <summary>How far back drag samples count when working out a throw's velocity.</summary>
    public static readonly TimeSpan ThrowWindow = TimeSpan.FromMilliseconds(100);

    /// <summary>Throws faster than this, in art pixels per tick, count as a real throw (for speech).</summary>
    public const float ThrowSpeech = 6f;
}
