using System.Drawing;
using Companion.Core.Creatures;
using Companion.Core.Sprites;

namespace Companion.Core.Behaviour;

/// <summary>
/// The companion's behaviour, independent of any UI. The platform layer calls <see cref="Tick"/>
/// <see cref="TicksPerSecond"/> times per second, forwards user input, then reads
/// <see cref="Position"/>, <see cref="Frame"/>, <see cref="FacingLeft"/> and <see cref="Particles"/> to draw.
/// All positions are in screen pixels; <see cref="Scale"/> converts art pixels to screen pixels.
/// </summary>
public sealed class CompanionBrain
{
    public const int TicksPerSecond = 20;
    public const int MsPerTick = 1000 / TicksPerSecond;

    private static readonly TimeSpan ReminderInterval = TimeSpan.FromMinutes(60);
    private static readonly TimeSpan HungryAfter = TimeSpan.FromHours(3);

    private readonly Random random;
    private readonly List<Particle> particles = [];

    private int stateTicks;
    private int stateLength;
    private int animTick;
    private int blinkTicks;
    private float velocityY;
    private bool greeted;
    private Point dragOffset;
    private bool reminders = true;
    private ActivityProfile activity = ActivityProfile.For(ActivityLevel.Normal);
    private bool running;
    private double animMs;
    private Point lastCursor;
    private bool cursorSeen;
    private int cursorNearTicks;
    private DateTime nextCuriosity;
    private LineSet lines;

    private DateTime lastInteraction;
    private DateTime lastFed;
    private DateTime nextChat;
    private DateTime nextReminder;

    /// <param name="creature">The creature to animate.</param>
    /// <param name="scale">Art pixels to screen pixels.</param>
    /// <param name="start">Initial top-left position in screen pixels; the creature falls from there.</param>
    /// <param name="now">Current time, used to schedule chatter and reminders.</param>
    /// <param name="random">Randomness source; pass a seeded one for reproducible tests.</param>
    /// <param name="greet">Say hello on first landing (false when switching creatures).</param>
    public CompanionBrain(CreatureDefinition creature, int scale, Point start, DateTime now, Random? random = null, bool greet = true)
    {
        ArgumentNullException.ThrowIfNull(creature);
        ArgumentOutOfRangeException.ThrowIfLessThan(scale, 1);
        Creature = creature;
        Scale = scale;
        this.random = random ?? new Random();
        Size = new Size(creature.Canvas.Width * scale, creature.Canvas.Height * scale);
        Position = start;
        greeted = !greet;
        var (fall, flip) = creature.Resolve(AnimationNames.Fall, facingLeft: false);
        Frame = fall.FrameAt(0);
        Flip = flip;
        lines = creature.Lines.For(null);
        Language = creature.Lines.Resolve(null);
        lastInteraction = now;
        lastFed = now;
        nextChat = now.AddMinutes(this.random.Next(3, 7));
        nextReminder = now + ReminderInterval;
    }

    /// <summary>Raised when the companion wants to show a speech balloon.</summary>
    public event Action<Speech>? Spoke;

    public CreatureDefinition Creature { get; }
    public int Scale { get; }
    public Size Size { get; }
    public Point Position { get; private set; }
    public Rectangle Bounds => new(Position, Size);
    public CompanionState State { get; private set; } = CompanionState.Fall;
    /// <summary>The frame to draw now.</summary>
    public SpriteFrame Frame { get; private set; }

    /// <summary>Draw <see cref="Frame"/> mirrored horizontally.</summary>
    public bool Flip { get; private set; }

    public bool FacingLeft { get; private set; }
    public IReadOnlyList<Particle> Particles => particles;
    public bool ChaseCursor { get; private set; }

    public bool RemindersEnabled => reminders;

    public ActivityLevel Activity => activity.Level;

    /// <summary>True while running (a fast walk, or rushing over to the cursor).</summary>
    public bool Running => running;

    public void SetActivity(ActivityLevel level) => activity = ActivityProfile.For(level);

    /// <summary>The speech language in use (best match the creature has for the requested one).</summary>
    public string Language { get; private set; }

    /// <param name="language">A culture name such as "de-CH"; null means English.</param>
    public void SetLanguage(string? language)
    {
        lines = Creature.Lines.For(language);
        Language = Creature.Lines.Resolve(language);
    }

    private int WalkSpeed => Math.Max(1, (int)(Creature.WalkSpeed * Scale));

    private int Speed => running ? Math.Max(WalkSpeed + 1, (int)(WalkSpeed * activity.RunSpeed)) : WalkSpeed;

    // ------------------------------------------------------------------ simulation

    public void Tick(World world)
    {
        stateTicks++;
        animTick++;
        bool moving = State is CompanionState.Walk or CompanionState.Curious;
        animMs += CompanionBrain.MsPerTick * (moving && running ? activity.RunAnimationSpeed : 1.0);
        int ground = world.WorkArea.Bottom - Size.Height;
        bool cursorInteresting = WatchCursor(world);

        switch (State)
        {
            case CompanionState.Drag:
                Show(AnimationNames.Drag);
                break;
            case CompanionState.Fall:
                TickFall(world, ground);
                break;
            case CompanionState.Walk:
                if (!TryGetCurious(cursorInteresting, world.Now)) TickWalk(world, ground);
                break;
            case CompanionState.Sit:
                if (!TryGetCurious(cursorInteresting, world.Now)) TickSit(world, ground);
                break;
            case CompanionState.Curious:
                TickCurious(world, ground);
                break;
            case CompanionState.Sleep:
                SetY(ground);
                Show(AnimationNames.Sleep);
                if (animTick % 30 == 0) SpawnZzz();
                break;
            case CompanionState.Happy:
                SetY(ground);
                Show(AnimationNames.Happy);
                if (animTick % 8 == 0) SpawnHeart();
                if (stateTicks > stateLength) GoSit();
                break;
        }

        TickParticles();
        TickTimers(world.Now);
    }

    private void TickFall(World world, int ground)
    {
        Show(AnimationNames.Fall);
        velocityY += Creature.Gravity * Scale;
        int y = Math.Min(ground, Position.Y + (int)velocityY);
        SetY(y);
        if (y < ground) return;

        velocityY = 0;
        GoSit();
        if (!greeted)
        {
            greeted = true;
            Say(Greeting(world.Now) + "\n" + Line(LineKeys.Help), 9);
        }
        else if (random.Next(3) == 0)
        {
            Say(Line(LineKeys.Land), 2.5);
        }
    }

    private void TickWalk(World world, int ground)
    {
        SetY(ground);
        if (!ChaseCursor && random.NextDouble() < activity.TurnChance) FacingLeft = !FacingLeft;
        if (ChaseCursor)
        {
            int target = world.Cursor.X - Size.Width / 2;
            if (Math.Abs(target - Position.X) <= Speed * 3)
            {
                GoSit();
                return;
            }
            FacingLeft = target < Position.X;
        }

        int x = Position.X + (FacingLeft ? -Speed : Speed);
        if (x < world.WorkArea.Left) { x = world.WorkArea.Left; FacingLeft = false; }
        if (x > world.WorkArea.Right - Size.Width) { x = world.WorkArea.Right - Size.Width; FacingLeft = true; }
        Position = new Point(x, Position.Y);

        Show(running ? AnimationNames.Run : AnimationNames.Walk);
        if (!ChaseCursor && stateTicks > stateLength) GoSit();
    }

    private void TickCurious(World world, int ground)
    {
        SetY(ground);
        int target = world.Cursor.X - Size.Width / 2;
        if (Math.Abs(target - Position.X) <= Speed * 3)
        {
            // Reached it. Cats being cats, lose interest immediately.
            GoSit();
            if (random.NextDouble() < 0.4) Say(Line(LineKeys.Curious), 2.5);
            return;
        }
        FacingLeft = target < Position.X;
        int x = Math.Clamp(Position.X + (FacingLeft ? -Speed : Speed), world.WorkArea.Left, world.WorkArea.Right - Size.Width);
        Position = new Point(x, Position.Y);
        Show(AnimationNames.Run);
        if (stateTicks > stateLength) GoSit(); // got bored on the way
    }

    /// <summary>
    /// Tracks the cursor and reports whether it just did something a cat would notice:
    /// a quick movement nearby, or lingering close by for a couple of seconds.
    /// </summary>
    private bool WatchCursor(World world)
    {
        Point c = world.Cursor;
        int dx = c.X - lastCursor.X, dy = c.Y - lastCursor.Y;
        double moved = cursorSeen ? Math.Sqrt(dx * dx + dy * dy) : 0;
        lastCursor = c;
        cursorSeen = true;

        int centre = Position.X + Size.Width / 2;
        bool near = Math.Abs(c.X - centre) < Size.Width * 4 && c.Y > world.WorkArea.Bottom - Size.Height * 4;
        cursorNearTicks = near && moved < 2 ? cursorNearTicks + 1 : 0;

        // Turn the head towards a nearby cursor while sitting.
        if (near && State == CompanionState.Sit && !ChaseCursor) FacingLeft = c.X < centre;

        bool quick = moved > Size.Width / 2.0;
        return near && (quick || cursorNearTicks == TicksPerSecond * 2);
    }

    private bool TryGetCurious(bool cursorInteresting, DateTime now)
    {
        if (!cursorInteresting || ChaseCursor || now < nextCuriosity) return false;
        nextCuriosity = now + activity.CuriosityCooldown;
        if (random.NextDouble() >= activity.CuriosityChance) return false;
        SetState(CompanionState.Curious, random.Next(60, 100));
        running = true;
        return true;
    }

    private void TickSit(World world, int ground)
    {
        SetY(ground);
        if (blinkTicks > 0)
        {
            blinkTicks--;
            Show(AnimationNames.Blink);
        }
        else
        {
            Show(AnimationNames.Sit);
            if (random.Next(70) == 0) blinkTicks = 3;
        }

        if (ChaseCursor)
        {
            if (Math.Abs(world.Cursor.X - (Position.X + Size.Width / 2)) > Size.Width) StartWalk();
        }
        else if (stateTicks > stateLength)
        {
            bool idle = world.Now - lastInteraction > activity.IdleBeforeSleep;
            if (idle && random.NextDouble() < activity.SleepChance) GoSleep();
            else if (random.NextDouble() < activity.WalkChance) StartWalk();
            else GoSit();
        }
    }

    private void TickParticles()
    {
        for (int i = particles.Count - 1; i >= 0; i--)
        {
            Particle p = particles[i];
            p.Life--;
            p.Y -= 0.25f;
            if (p.Kind == ParticleKind.Zed) p.X += FacingLeft ? -0.08f : 0.08f;
            if (p.Life <= 0 || p.Y < -4) particles.RemoveAt(i);
        }
    }

    private void TickTimers(DateTime now)
    {
        bool busy = State is CompanionState.Sleep or CompanionState.Drag or CompanionState.Fall;
        if (!busy && now > nextChat)
        {
            nextChat = now.AddMinutes(random.Next(4, 10));
            Say(Line(LineKeys.Chat), 7);
        }

        if (reminders && now > nextReminder)
        {
            nextReminder = now + ReminderInterval;
            if (State == CompanionState.Sleep) GoSit();
            Say(Line(LineKeys.Reminders), 10);
        }

        if (now - lastFed > HungryAfter && State == CompanionState.Sit)
        {
            lastFed = now - HungryAfter + TimeSpan.FromHours(1); // nag again in an hour
            Say(Line(LineKeys.Hungry), 7);
        }
    }

    // ------------------------------------------------------------------ user actions

    public void Pet(DateTime now)
    {
        bool wasAsleep = State == CompanionState.Sleep;
        lastInteraction = now;
        GoHappy(40);
        Say(Line(wasAsleep ? LineKeys.Woken : LineKeys.Pet), 3.5);
    }

    public void Feed(DateTime now)
    {
        lastInteraction = now;
        lastFed = now;
        GoHappy(60);
        Say(Line(LineKeys.Food), 4);
    }

    public void TellJoke() => Say(Line(LineKeys.Jokes), 8);

    public void SaySomething() => Say(Line(LineKeys.Chat), 7);

    public void ToggleNap(DateTime now)
    {
        if (State == CompanionState.Sleep)
        {
            lastInteraction = now;
            GoSit();
            Say(Line(LineKeys.Woken), 3);
        }
        else
        {
            GoSleep();
        }
    }

    public void SetChase(bool chase, DateTime now)
    {
        ChaseCursor = chase;
        lastInteraction = now;
        if (!chase) return;
        if (State == CompanionState.Sleep) GoSit();
        Say(Line(LineKeys.Chase), 2.5);
    }

    public void SetReminders(bool enabled, DateTime now)
    {
        reminders = enabled;
        nextReminder = now + ReminderInterval;
    }

    /// <summary>Starts a drag. <paramref name="cursor"/> is where the mouse button went down.</summary>
    public void BeginDrag(Point cursor)
    {
        State = CompanionState.Drag;
        stateTicks = 0;
        running = false;
        dragOffset = new Point(cursor.X - Position.X, cursor.Y - Position.Y);
        particles.Clear();
        if (random.Next(2) == 0) Say(Line(LineKeys.Drag), 2);
    }

    public void DragTo(Point cursor)
    {
        if (State != CompanionState.Drag) return;
        Position = new Point(cursor.X - dragOffset.X, cursor.Y - dragOffset.Y);
    }

    public void EndDrag(DateTime now)
    {
        if (State != CompanionState.Drag) return;
        lastInteraction = now;
        State = CompanionState.Fall;
        stateTicks = 0;
        velocityY = 0;
    }

    /// <summary>Drops the companion in from the top of <paramref name="workArea"/>, e.g. when shown from the tray.</summary>
    public void DropIn(Rectangle workArea)
    {
        int x = Math.Clamp(Position.X, workArea.Left, workArea.Right - Size.Width);
        Position = new Point(x, workArea.Top + 20);
        State = CompanionState.Fall;
        stateTicks = 0;
        velocityY = 0;
        Say(Line(LineKeys.Back), 2.5);
    }

    public void SayGoodbye() => Say(Line(LineKeys.Goodbye), 1.5);

    // ------------------------------------------------------------------ helpers

    private void GoSit() => SetState(CompanionState.Sit, random.Next(activity.SitMinTicks, activity.SitMaxTicks));

    private void StartWalk()
    {
        SetState(CompanionState.Walk, random.Next(activity.WalkMinTicks, activity.WalkMaxTicks));
        if (ChaseCursor) return;
        FacingLeft = random.Next(2) == 0;
        running = random.NextDouble() < activity.RunChance;
    }

    private void GoSleep() => SetState(CompanionState.Sleep, 0);

    private void GoHappy(int ticks) => SetState(CompanionState.Happy, ticks);

    private void SetState(CompanionState state, int length)
    {
        running = false;
        State = state;
        stateTicks = 0;
        stateLength = length;
    }

    private void SetY(int y) => Position = new Point(Position.X, y);

    private void Show(string animation)
    {
        (Animation anim, bool flip) = Creature.Resolve(animation, FacingLeft);
        Frame = anim.FrameAt((long)animMs);
        Flip = flip;
    }

    private void SpawnHeart()
    {
        if (!Creature.Particles.ContainsKey(ParticleKind.Heart)) return;
        var e = Creature.Effects;
        int x = random.Next(Math.Min(e.HeartMinX, e.HeartMaxX), Math.Max(e.HeartMinX, e.HeartMaxX) + 1);
        if (FacingLeft) x = Creature.Canvas.Width - x - ParticleWidth(ParticleKind.Heart);
        particles.Add(new Particle { Kind = ParticleKind.Heart, X = x, Y = e.HeartY, Life = 24 });
    }

    private void SpawnZzz()
    {
        if (!Creature.Particles.ContainsKey(ParticleKind.Zed)) return;
        var e = Creature.Effects;
        int x = FacingLeft ? Creature.Canvas.Width - e.ZzzX - ParticleWidth(ParticleKind.Zed) : e.ZzzX;
        particles.Add(new Particle { Kind = ParticleKind.Zed, X = x, Y = e.ZzzY, Life = 40 });
    }

    private int ParticleWidth(ParticleKind kind) =>
        Creature.Particles.TryGetValue(kind, out var a) ? a.Frames[0].FrameSize.Width : 0;

    private string Line(string key) => lines.Pick(key, random).Replace("{name}", Creature.Name, StringComparison.Ordinal);

    private string Greeting(DateTime now) => now.Hour switch
    {
        < 5 => Line(LineKeys.GreetingNight),
        < 12 => Line(LineKeys.GreetingMorning),
        < 18 => Line(LineKeys.GreetingAfternoon),
        _ => Line(LineKeys.GreetingEvening),
    };

    private void Say(string text, double seconds) => Spoke?.Invoke(new Speech(text, TimeSpan.FromSeconds(seconds)));
}
