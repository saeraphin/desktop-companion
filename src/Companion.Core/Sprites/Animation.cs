namespace Companion.Core.Sprites;

/// <summary>A looping sequence of frames. <see cref="TicksPerFrame"/> is in simulation ticks.</summary>
public sealed class Animation
{
    public Animation(int ticksPerFrame, params Sprite[] frames)
    {
        if (frames.Length == 0) throw new ArgumentException("An animation needs at least one frame.", nameof(frames));
        if (ticksPerFrame < 1) throw new ArgumentOutOfRangeException(nameof(ticksPerFrame));
        Frames = frames;
        TicksPerFrame = ticksPerFrame;
    }

    public IReadOnlyList<Sprite> Frames { get; }
    public int TicksPerFrame { get; }

    public Sprite FrameAt(int tick) => Frames[(tick / TicksPerFrame) % Frames.Count];
}
