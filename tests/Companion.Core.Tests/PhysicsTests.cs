using System.Drawing;
using Companion.Core.Behaviour;

namespace Companion.Core.Tests;

public class PhysicsTests
{
    private static readonly Rectangle WorkArea = new(0, 0, 1920, 1040);
    private static readonly DateTime Start = new(2026, 12, 1, 10, 0, 0);

    private static CompanionBrain Brain(Point at) =>
        new(TestPacks.Testcat(), 4, at, Start, new Random(5), greet: false);

    private static int Floor(CompanionBrain b) => WorkArea.Bottom - b.Size.Height;

    /// <summary>Runs ticks, calling <paramref name="each"/> after every one; returns the time reached.</summary>
    private static DateTime Run(CompanionBrain b, int ticks, DateTime now, IReadOnlyList<Rectangle>? platforms = null, Action<CompanionBrain>? each = null)
    {
        for (int i = 0; i < ticks; i++)
        {
            now = now.AddMilliseconds(CompanionBrain.MsPerTick);
            b.Tick(new World(WorkArea, new Point(-5000, -5000), now, null, platforms));
            each?.Invoke(b);
        }
        return now;
    }

    /// <summary>Grabs the companion and flicks the mouse by (dx, dy) per 10 ms for 50 ms, then lets go.</summary>
    private static DateTime Throw(CompanionBrain b, DateTime now, int dx, int dy)
    {
        var p = new Point(b.Position.X + 10, b.Position.Y + 10);
        b.BeginDrag(p, now);
        for (int i = 1; i <= 5; i++)
        {
            now = now.AddMilliseconds(10);
            p = new Point(p.X + dx, p.Y + dy);
            b.DragTo(p, now);
        }
        b.EndDrag(now);
        return now;
    }

    [Fact]
    public void A_throw_carries_the_companion_sideways_and_it_lands_on_the_floor()
    {
        var b = Brain(new Point(300, 100));
        var now = Run(b, 100, Start);
        int startX = b.Position.X;

        now = Throw(b, now, dx: 30, dy: -10);
        Assert.Equal(CompanionState.Fall, b.State);
        Run(b, 300, now);

        Assert.True(b.Position.X > startX + 300, $"only moved from {startX} to {b.Position.X}");
        Assert.Equal(Floor(b), b.Position.Y);
        Assert.NotEqual(CompanionState.Fall, b.State);
    }

    [Fact]
    public void Letting_go_without_moving_drops_straight_down()
    {
        var b = Brain(new Point(600, 100));
        var now = Run(b, 100, Start);
        b.BeginDrag(new Point(b.Position.X + 5, b.Position.Y + 5), now);
        b.DragTo(new Point(b.Position.X + 5, 205), now.AddMilliseconds(500));
        b.EndDrag(now.AddMilliseconds(900)); // mouse still for 400 ms: no throw
        int x = b.Position.X;

        Run(b, 70, now); // long enough to land, too short to start walking
        Assert.Equal(x, b.Position.X);
        Assert.Equal(Floor(b), b.Position.Y);
    }

    [Fact]
    public void Lands_like_a_cat_no_bounce_then_a_crouch_then_sits()
    {
        var b = Brain(new Point(800, 0));
        bool touched = false, crouched = false;
        Run(b, 200, Start, each: x =>
        {
            if (touched) Assert.Equal(Floor(x), x.Position.Y); // never goes back up
            if (x.Position.Y == Floor(x)) touched = true;
            crouched |= x.State == CompanionState.Land;
        });
        Assert.True(touched);
        Assert.True(crouched);
        Assert.NotEqual(CompanionState.Land, b.State);
    }

    [Fact]
    public void A_gentle_drop_just_lands()
    {
        var b = Brain(new Point(800, 0));
        Run(b, 200, Start); // settle on the floor first
        b.BeginDrag(new Point(b.Position.X + 5, b.Position.Y + 5), Start);
        b.DragTo(new Point(b.Position.X + 5, b.Position.Y - 3), Start.AddSeconds(1)); // lift a few pixels
        b.EndDrag(Start.AddSeconds(2));
        bool crouched = false;
        Run(b, 20, Start, each: x => crouched |= x.State == CompanionState.Land);
        Assert.False(crouched);
    }

    [Fact]
    public void Sideways_speed_turns_into_a_skid_that_stops()
    {
        var b = Brain(new Point(300, 100));
        var now = Run(b, 100, Start);
        now = Throw(b, now, dx: 20, dy: 0);
        int landedX = int.MinValue, stoppedX = int.MinValue;
        Run(b, 120, now, each: x =>
        {
            if (x.State == CompanionState.Land && landedX == int.MinValue) landedX = x.Position.X;
            if (landedX != int.MinValue && x.State != CompanionState.Land && stoppedX == int.MinValue) stoppedX = x.Position.X;
        });
        Assert.NotEqual(int.MinValue, landedX);
        Assert.True(stoppedX > landedX, $"skid from {landedX} to {stoppedX}");
    }

    [Fact]
    public void Walls_and_ceiling_keep_it_on_screen()
    {
        var b = Brain(new Point(100, 300));
        var now = Run(b, 100, Start);
        now = Throw(b, now, dx: -60, dy: -60);
        Run(b, 400, now, each: x =>
        {
            Assert.InRange(x.Position.X, WorkArea.Left, WorkArea.Right - x.Size.Width);
            Assert.InRange(x.Position.Y, WorkArea.Top, WorkArea.Bottom - x.Size.Height);
        });
        Assert.Equal(Floor(b), b.Position.Y);
    }

    [Fact]
    public void Throws_are_capped()
    {
        var b = Brain(new Point(900, 500));
        var now = Run(b, 100, Start);
        var p = new Point(b.Position.X + 10, b.Position.Y + 10);
        b.BeginDrag(p, now);
        b.DragTo(new Point(p.X + 200, p.Y), now.AddMilliseconds(1)); // 200 px in 1 ms: absurdly fast
        b.EndDrag(now.AddMilliseconds(1));
        int x0 = b.Position.X;
        Run(b, 1, now);
        int moved = b.Position.X - x0;
        Assert.InRange(moved, 1, (int)(Physics.MaxThrowWidthsPerTick * b.Size.Width) + 1);
    }

    [Fact]
    public void Lands_on_a_platform_and_falls_when_it_disappears()
    {
        var b = Brain(new Point(500, 100));
        var shelf = new Rectangle(250, 600, 700, 30); // wide: it won't walk off in the time given
        var now = Run(b, 150, Start, [shelf]);
        Assert.Equal(shelf.Top - b.Size.Height, b.Position.Y);

        now = Run(b, 100, now, []); // the window closed
        Assert.Equal(Floor(b), b.Position.Y);
    }

    [Fact]
    public void Walking_off_the_edge_of_a_platform_falls_to_the_floor()
    {
        var b = Brain(new Point(420, 100));
        var shelf = new Rectangle(400, 600, 160, 30); // narrow: any walk soon leaves it
        var now = Run(b, 150, Start, [shelf]);
        Assert.Equal(shelf.Top - b.Size.Height, b.Position.Y);

        Run(b, 20 * 60 * 5, now, [shelf]);
        Assert.Equal(Floor(b), b.Position.Y);
    }
}
