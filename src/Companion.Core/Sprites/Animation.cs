namespace Companion.Core.Sprites;

/// <summary>Playback direction, matching Aseprite's tag directions.</summary>
public enum PlaybackDirection
{
    Forward,
    Reverse,
    PingPong,
    PingPongReverse,
}

/// <summary>A looping sequence of frames played by elapsed time.</summary>
public sealed class Animation
{
    private readonly SpriteFrame[] sequence;
    private readonly int totalMs;

    public Animation(IReadOnlyList<SpriteFrame> frames, PlaybackDirection direction = PlaybackDirection.Forward)
    {
        ArgumentNullException.ThrowIfNull(frames);
        if (frames.Count == 0) throw new ArgumentException("An animation needs at least one frame.", nameof(frames));
        Frames = frames;
        Direction = direction;
        sequence = BuildSequence(frames, direction);
        totalMs = sequence.Sum(f => Math.Max(1, f.DurationMs));
    }

    public IReadOnlyList<SpriteFrame> Frames { get; }
    public PlaybackDirection Direction { get; }

    /// <summary>The frames in play order, e.g. 0 1 2 1 for a three-frame ping-pong.</summary>
    public IReadOnlyList<SpriteFrame> Sequence => sequence;

    public SpriteFrame FrameAt(long elapsedMs)
    {
        if (sequence.Length == 1) return sequence[0];
        long t = ((elapsedMs % totalMs) + totalMs) % totalMs;
        foreach (SpriteFrame frame in sequence)
        {
            int d = Math.Max(1, frame.DurationMs);
            if (t < d) return frame;
            t -= d;
        }
        return sequence[^1];
    }

    /// <summary>A one-frame animation holding frame <paramref name="index"/> of this one.</summary>
    public Animation Single(int index)
    {
        if (index < 0 || index >= Frames.Count)
            throw new ArgumentOutOfRangeException(nameof(index), $"Frame {index} doesn't exist; this animation has {Frames.Count}.");
        return new Animation([Frames[index]]);
    }

    private static SpriteFrame[] BuildSequence(IReadOnlyList<SpriteFrame> frames, PlaybackDirection direction)
    {
        var forward = frames.ToList();
        var reverse = Enumerable.Reverse(forward).ToList();
        return direction switch
        {
            PlaybackDirection.Reverse => reverse.ToArray(),
            PlaybackDirection.PingPong => forward.Concat(reverse.Skip(1).Take(Math.Max(0, frames.Count - 2))).ToArray(),
            PlaybackDirection.PingPongReverse => reverse.Concat(forward.Skip(1).Take(Math.Max(0, frames.Count - 2))).ToArray(),
            _ => forward.ToArray(),
        };
    }
}
