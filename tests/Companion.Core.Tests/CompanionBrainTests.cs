using System.Drawing;
using Companion.Core.Behaviour;

namespace Companion.Core.Tests;

public class CompanionBrainTests
{
    private static readonly Rectangle WorkArea = new(0, 0, 1920, 1040);
    private static readonly DateTime Start = new(2026, 12, 1, 10, 0, 0);

    private static CompanionBrain NewBrain(Point? start = null, int seed = 42) =>
        new(TestPacks.Testcat(), scale: 4, start ?? new Point(800, 100), Start, new Random(seed));

    private static World At(DateTime now, Point? cursor = null) => new(WorkArea, cursor ?? new Point(0, 0), now);

    private static int Ground(CompanionBrain b) => WorkArea.Bottom - b.Size.Height;

    private static DateTime Run(CompanionBrain brain, int ticks, DateTime now)
    {
        for (int i = 0; i < ticks; i++)
        {
            now = now.AddMilliseconds(1000.0 / CompanionBrain.TicksPerSecond);
            brain.Tick(At(now));
        }
        return now;
    }

    [Fact]
    public void Falls_onto_the_taskbar_and_greets_once()
    {
        var brain = NewBrain();
        var said = new List<Speech>();
        brain.Spoke += said.Add;

        Run(brain, 200, Start);

        Assert.Equal(Ground(brain), brain.Position.Y);
        Assert.NotEqual(CompanionState.Fall, brain.State);
        Assert.Contains(said, s => s.Text.Contains("Good morning", StringComparison.Ordinal));
    }

    [Fact]
    public void Petting_makes_it_happy_and_talk()
    {
        var brain = NewBrain();
        var now = Run(brain, 200, Start);
        Speech? said = null;
        brain.Spoke += s => said = s;

        brain.Pet(now);

        Assert.Equal(CompanionState.Happy, brain.State);
        Assert.NotNull(said);
    }

    [Fact]
    public void Never_walks_off_screen()
    {
        var brain = NewBrain();
        var now = Start;
        for (int i = 0; i < 20_000; i++)
        {
            now = Run(brain, 1, now);
            Assert.InRange(brain.Position.X, WorkArea.Left, WorkArea.Right - brain.Size.Width);
        }
    }

    [Fact]
    public void Dropping_after_a_drag_makes_it_fall_back_down()
    {
        var brain = NewBrain();
        var now = Run(brain, 200, Start);

        brain.BeginDrag(new Point(brain.Position.X + 10, brain.Position.Y + 10), now);
        brain.DragTo(new Point(400, 300), now.AddSeconds(1));
        Assert.Equal(CompanionState.Drag, brain.State);
        Assert.Equal(new Point(390, 290), brain.Position);

        brain.EndDrag(now.AddSeconds(2)); // held still before letting go: a plain drop
        Assert.Equal(CompanionState.Fall, brain.State);

        Run(brain, 200, now);
        Assert.Equal(Ground(brain), brain.Position.Y);
    }

    [Fact]
    public void Falls_asleep_when_left_alone()
    {
        var brain = NewBrain();
        var now = Start;
        bool slept = false;
        for (int i = 0; i < CompanionBrain.TicksPerSecond * 60 * 15 && !slept; i++)
        {
            now = Run(brain, 1, now);
            slept = brain.State == CompanionState.Sleep;
        }
        Assert.True(slept);
    }

    [Fact]
    public void Chasing_walks_towards_the_cursor()
    {
        var brain = NewBrain(new Point(100, 100));
        var now = Run(brain, 200, Start);
        brain.SetChase(true, now);

        var cursor = new Point(1500, 900);
        for (int i = 0; i < 2000; i++)
        {
            now = now.AddMilliseconds(50);
            brain.Tick(At(now, cursor));
        }

        int centre = brain.Position.X + brain.Size.Width / 2;
        Assert.InRange(centre, cursor.X - brain.Size.Width, cursor.X + brain.Size.Width);
    }
}
