using System.Drawing;
using Companion.Core.Sprites;

namespace Companion.Core.Tests;

public class AnimationTests
{
    private static SpriteFrame F(int i, int ms = 100) => new("sheet.png", new Rectangle(i * 10, 0, 10, 10), Point.Empty, new Size(10, 10), ms);

    [Fact]
    public void Ping_pong_plays_back_without_repeating_the_ends()
    {
        var a = new Animation([F(0), F(1), F(2)], PlaybackDirection.PingPong);
        Assert.Equal([0, 10, 20, 10], a.Sequence.Select(f => f.Source.X));
    }

    [Fact]
    public void Frames_follow_their_durations_and_loop()
    {
        var a = new Animation([F(0, 100), F(1, 300)]);
        Assert.Equal(0, a.FrameAt(0).Source.X);
        Assert.Equal(0, a.FrameAt(99).Source.X);
        Assert.Equal(10, a.FrameAt(100).Source.X);
        Assert.Equal(10, a.FrameAt(399).Source.X);
        Assert.Equal(0, a.FrameAt(400).Source.X);
    }

    [Fact]
    public void Single_picks_one_frame()
    {
        var a = new Animation([F(0), F(1), F(2)]).Single(1);
        Assert.Single(a.Frames);
        Assert.Equal(10, a.FrameAt(12345).Source.X);
    }
}
