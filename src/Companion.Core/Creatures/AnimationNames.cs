namespace Companion.Core.Creatures;

/// <summary>
/// Animation names that behaviours ask for. A pack provides them as sheet tags with the same name,
/// or maps them to other tags in creature.json. Directional variants use a suffix:
/// "walk-left" / "walk-right" win over "walk" (which is mirrored as needed).
/// </summary>
public static class AnimationNames
{
    public const string Sit = "sit";
    public const string Blink = "blink";
    public const string Happy = "happy";
    public const string Walk = "walk";
    public const string Run = "run";
    public const string Sleep = "sleep";
    public const string Fall = "fall";
    public const string Drag = "drag";
    public const string Land = "land";

    public const string LeftSuffix = "-left";
    public const string RightSuffix = "-right";

    /// <summary>Animations every creature must have (directly or as a directional pair).</summary>
    public static readonly IReadOnlyList<string> Required = [Sit, Walk];

    /// <summary>What to use when a creature lacks an animation. Followed until something exists.</summary>
    public static readonly IReadOnlyDictionary<string, string> Fallbacks = new Dictionary<string, string>
    {
        [Blink] = Sit,
        [Happy] = Sit,
        [Sleep] = Sit,
        [Drag] = Sit,
        [Fall] = Walk,
        [Run] = Walk,
        [Land] = Sit,
    };
}
