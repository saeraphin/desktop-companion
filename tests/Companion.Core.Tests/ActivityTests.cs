using System.Drawing;
using Companion.Core.Behaviour;

namespace Companion.Core.Tests;

public class ActivityTests
{
    private static readonly Rectangle WorkArea = new(0, 0, 1920, 1040);
    private static readonly DateTime Start = new(2026, 12, 1, 10, 0, 0);

    private static CompanionBrain Landed(ActivityLevel level, int seed, out DateTime now)
    {
        var brain = new CompanionBrain(TestPacks.Testcat(), 4, new Point(900, 900), Start, new Random(seed));
        brain.SetActivity(level);
        now = Start;
        for (int i = 0; i < 100; i++)
        {
            now = now.AddMilliseconds(CompanionBrain.MsPerTick);
            brain.Tick(new World(WorkArea, new Point(0, 0), now));
        }
        return brain;
    }

    private static int TicksMoving(ActivityLevel level)
    {
        var brain = Landed(level, seed: 7, out var now);
        int moving = 0;
        for (int i = 0; i < CompanionBrain.TicksPerSecond * 60 * 10; i++)
        {
            now = now.AddMilliseconds(CompanionBrain.MsPerTick);
            brain.Tick(new World(WorkArea, new Point(0, 0), now));
            if (brain.State == CompanionState.Walk) moving++;
        }
        return moving;
    }

    [Fact]
    public void Playful_moves_more_than_normal_and_normal_more_than_lazy()
    {
        int lazy = TicksMoving(ActivityLevel.Lazy);
        int normal = TicksMoving(ActivityLevel.Normal);
        int playful = TicksMoving(ActivityLevel.Playful);
        Assert.True(lazy < normal, $"lazy {lazy} vs normal {normal}");
        Assert.True(normal < playful, $"normal {normal} vs playful {playful}");
    }

    [Fact]
    public void Gets_curious_about_a_cursor_wiggling_nearby_and_runs_to_it()
    {
        var brain = Landed(ActivityLevel.Playful, seed: 3, out var now);
        bool curious = false, ran = false;
        int centre = brain.Position.X + brain.Size.Width / 2;
        for (int i = 0; i < CompanionBrain.TicksPerSecond * 120 && !curious; i++)
        {
            now = now.AddMilliseconds(CompanionBrain.MsPerTick);
            // Cursor darts back and forth just beside the cat, near the taskbar.
            int x = Math.Clamp(centre + (i % 2 == 0 ? 150 : 250), 0, WorkArea.Right);
            brain.Tick(new World(WorkArea, new Point(x, WorkArea.Bottom - 20), now));
            curious = brain.State == CompanionState.Curious;
            ran = ran || (curious && brain.Running);
        }
        Assert.True(curious);
        Assert.True(ran);
    }

    [Fact]
    public void Ignores_a_cursor_far_away()
    {
        var brain = Landed(ActivityLevel.Playful, seed: 3, out var now);
        for (int i = 0; i < CompanionBrain.TicksPerSecond * 120; i++)
        {
            now = now.AddMilliseconds(CompanionBrain.MsPerTick);
            var cursor = new Point(i % 2 == 0 ? 100 : 400, 100); // top of the screen
            brain.Tick(new World(WorkArea, cursor, now));
            Assert.NotEqual(CompanionState.Curious, brain.State);
        }
    }

    [Fact]
    public void Profiles_are_ordered_sensibly()
    {
        var lazy = ActivityProfile.For(ActivityLevel.Lazy);
        var normal = ActivityProfile.For(ActivityLevel.Normal);
        var playful = ActivityProfile.For(ActivityLevel.Playful);
        Assert.True(lazy.WalkChance < normal.WalkChance && normal.WalkChance < playful.WalkChance);
        Assert.True(lazy.CuriosityCooldown > normal.CuriosityCooldown && normal.CuriosityCooldown > playful.CuriosityCooldown);
        Assert.True(lazy.IdleBeforeSleep < normal.IdleBeforeSleep && normal.IdleBeforeSleep < playful.IdleBeforeSleep);
    }
}
