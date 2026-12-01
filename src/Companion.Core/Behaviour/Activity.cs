namespace Companion.Core.Behaviour;

/// <summary>How lively the companion is. Chosen in the Activity menu.</summary>
public enum ActivityLevel
{
    Lazy,
    Normal,
    Playful,
}

/// <summary>Tuning numbers for one <see cref="ActivityLevel"/>. Durations in ticks are at 20 ticks per second.</summary>
public sealed record ActivityProfile(
    ActivityLevel Level,
    int SitMinTicks,
    int SitMaxTicks,
    int WalkMinTicks,
    int WalkMaxTicks,
    double WalkChance,
    double RunChance,
    double TurnChance,
    double CuriosityChance,
    TimeSpan CuriosityCooldown,
    TimeSpan IdleBeforeSleep,
    double SleepChance)
{
    /// <summary>Running speed as a multiple of walking speed.</summary>
    public float RunSpeed { get; init; } = 2.2f;

    /// <summary>How much faster the walk animation plays while running (when a pack has no "run" animation).</summary>
    public double RunAnimationSpeed { get; init; } = 2.0;

    /// <param name="WalkChance">When a sit ends: chance to go for a walk (otherwise sit a while longer).</param>
    /// <param name="RunChance">When a walk starts: chance it's a run.</param>
    /// <param name="TurnChance">Per walking tick: chance to turn around.</param>
    /// <param name="CuriosityChance">When the cursor does something interesting nearby: chance to go and check it out.</param>
    /// <param name="CuriosityCooldown">Minimum time between two cursor checks.</param>
    /// <param name="IdleBeforeSleep">Time without interaction before naps can happen.</param>
    /// <param name="SleepChance">Once idle, when a sit ends: chance to nap.</param>
    public static ActivityProfile For(ActivityLevel level) => level switch
    {
        ActivityLevel.Lazy => new(level, 120, 400, 30, 100, 0.40, 0.00, 0.002, 0.30, TimeSpan.FromSeconds(120), TimeSpan.FromSeconds(90), 0.70),
        ActivityLevel.Playful => new(level, 30, 120, 60, 240, 0.80, 0.35, 0.008, 0.85, TimeSpan.FromSeconds(15), TimeSpan.FromMinutes(6), 0.30),
        _ => new(ActivityLevel.Normal, 60, 220, 40, 160, 0.67, 0.15, 0.004, 0.50, TimeSpan.FromSeconds(45), TimeSpan.FromMinutes(3), 0.50),
    };
}
