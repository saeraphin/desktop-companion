using System.Drawing.Drawing2D;
using Companion.Core.Behaviour;
using Companion.Core.Creatures;

namespace Companion.App;

/// <summary>
/// The window the companion lives in. It owns no behaviour: it feeds input and world state to
/// <see cref="CompanionBrain"/>, then moves itself and draws whatever the brain says.
/// </summary>
internal sealed class CompanionForm : Form
{
    private const int DragThreshold = 4;
    private const int QuitHotkeyId = 1;

    /// <summary>Global shortcut that closes the companion from anywhere: Ctrl+Alt+Shift+Q.</summary>
    public const string QuitHotkeyText = "Ctrl+Alt+Shift+Q";

    private readonly CompanionBrain brain;
    private readonly SpriteRenderer renderer;
    private readonly SpeechBalloon balloon = new();
    private readonly System.Windows.Forms.Timer timer = new();
    private readonly NotifyIcon tray = new();
    private readonly Icon trayIcon;

    private ToolStripMenuItem napItem = null!;
    private bool mouseDown;
    private bool dragging;
    private Point downPos;
    private int tickCount;

    public CompanionForm(CreatureDefinition creature)
    {
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        TopMost = true;
        StartPosition = FormStartPosition.Manual;
        BackColor = Color.Magenta;
        TransparencyKey = Color.Magenta;
        DoubleBuffered = true;
        Text = creature.Name;

        int scale = Math.Max(3, (int)Math.Round(4 * DeviceDpi / 96f));
        Rectangle wa = Screen.PrimaryScreen?.WorkingArea ?? new Rectangle(0, 0, 1280, 720);
        int width = creature.Canvas.Width * scale;
        brain = new CompanionBrain(creature, scale, new Point(wa.Right - width - 160, wa.Top + 20), DateTime.Now);
        brain.Spoke += speech => { if (Visible) balloon.Say(speech.Text, Bounds, speech.Duration); };

        renderer = new SpriteRenderer(creature);
        ClientSize = brain.Size;
        Location = brain.Position;

        ContextMenuStrip = BuildMenu();
        trayIcon = BuildTrayIcon(creature);
        BuildTray(creature);

        MouseDown += OnMouseDown;
        MouseMove += OnMouseMove;
        MouseUp += OnMouseUp;
        MouseDoubleClick += (_, e) => { if (e.Button == MouseButtons.Left) brain.TellJoke(); };

        timer.Interval = 1000 / CompanionBrain.TicksPerSecond;
        timer.Tick += OnTick;
        timer.Start();
    }

    protected override bool ShowWithoutActivation => true;

    protected override CreateParams CreateParams
    {
        get
        {
            CreateParams cp = base.CreateParams;
            cp.ExStyle |= Native.WS_EX_TOOLWINDOW; // keep out of Alt+Tab
            return cp;
        }
    }

    // ------------------------------------------------------------------ global hotkey

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        // If another app already owns the combination, registration fails and we simply go without it.
        Native.RegisterHotKey(Handle, QuitHotkeyId,
            Native.MOD_CONTROL | Native.MOD_ALT | Native.MOD_SHIFT | Native.MOD_NOREPEAT, (uint)Keys.Q);
    }

    protected override void OnHandleDestroyed(EventArgs e)
    {
        Native.UnregisterHotKey(Handle, QuitHotkeyId);
        base.OnHandleDestroyed(e);
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == Native.WM_HOTKEY && m.WParam == QuitHotkeyId)
        {
            Quit();
            return;
        }
        base.WndProc(ref m);
    }

    // ------------------------------------------------------------------ loop

    private void OnTick(object? sender, EventArgs e)
    {
        if (!Visible) return;
        tickCount++;

        Point centre = new(Left + Width / 2, Top + Height / 2);
        var world = new World(Screen.FromPoint(centre).WorkingArea, Cursor.Position, DateTime.Now);
        brain.Tick(world);

        if (Location != brain.Position) Location = brain.Position;
        Invalidate();
        if (balloon.Visible) balloon.Follow(Bounds);
        if (tickCount % (CompanionBrain.TicksPerSecond * 2) == 0) Native.KeepOnTop(this);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.None;
        g.Clear(Color.Magenta);

        var creature = brain.Creature;
        var frame = brain.Frame;
        int originX = (creature.Canvas.Width - frame.Width) / 2;
        int originY = creature.Canvas.Height - frame.Height;
        renderer.Draw(g, frame, originX, originY, brain.Scale, brain.FacingLeft);

        foreach (Particle p in brain.Particles)
        {
            if (creature.Particles.TryGetValue(p.Kind, out var sprite))
                renderer.Draw(g, sprite, (int)p.X, (int)p.Y, brain.Scale, flip: false);
        }
    }

    // ------------------------------------------------------------------ mouse

    private void OnMouseDown(object? sender, MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left) return;
        mouseDown = true;
        dragging = false;
        downPos = Cursor.Position;
    }

    private void OnMouseMove(object? sender, MouseEventArgs e)
    {
        if (!mouseDown) return;
        Point c = Cursor.Position;
        if (!dragging && (Math.Abs(c.X - downPos.X) > DragThreshold || Math.Abs(c.Y - downPos.Y) > DragThreshold))
        {
            dragging = true;
            brain.BeginDrag(downPos);
        }
        if (dragging)
        {
            brain.DragTo(c);
            Location = brain.Position;
        }
    }

    private void OnMouseUp(object? sender, MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left || !mouseDown) return;
        mouseDown = false;
        if (dragging) brain.EndDrag(DateTime.Now);
        else brain.Pet(DateTime.Now);
        dragging = false;
    }

    // ------------------------------------------------------------------ menus & tray

    private ContextMenuStrip BuildMenu()
    {
        string name = brain.Creature.Name;
        var menu = new ContextMenuStrip { Renderer = new ToolStripSystemRenderer() };
        menu.Items.Add($"Pet {name}", null, (_, _) => brain.Pet(DateTime.Now));
        menu.Items.Add("Give a treat", null, (_, _) => brain.Feed(DateTime.Now));
        menu.Items.Add("Tell me a joke", null, (_, _) => brain.TellJoke());
        menu.Items.Add("Say something", null, (_, _) => brain.SaySomething());
        napItem = new ToolStripMenuItem("Nap time", null, (_, _) => brain.ToggleNap(DateTime.Now));
        menu.Items.Add(napItem);
        menu.Items.Add(new ToolStripSeparator());

        var chase = new ToolStripMenuItem("Follow my mouse") { CheckOnClick = true };
        chase.CheckedChanged += (_, _) => brain.SetChase(chase.Checked, DateTime.Now);
        menu.Items.Add(chase);

        var reminders = new ToolStripMenuItem("Hourly stretch reminders") { CheckOnClick = true, Checked = brain.RemindersEnabled };
        reminders.CheckedChanged += (_, _) => brain.SetReminders(reminders.Checked, DateTime.Now);
        menu.Items.Add(reminders);

        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Hide (the tray icon brings me back)", null, (_, _) => ToggleHidden());
        menu.Items.Add(new ToolStripMenuItem($"Goodbye, {name}", null, (_, _) => Quit())
        {
            ShortcutKeyDisplayString = QuitHotkeyText,
        });
        menu.Opening += (_, _) => napItem.Text = brain.State == CompanionState.Sleep ? "Wake up" : "Nap time";
        return menu;
    }

    private void BuildTray(CreatureDefinition creature)
    {
        var menu = new ContextMenuStrip();
        menu.Items.Add($"Show / hide {creature.Name}", null, (_, _) => ToggleHidden());
        menu.Items.Add("Exit", null, (_, _) => Quit());
        tray.Text = $"{creature.Name} the desktop companion";
        tray.Icon = trayIcon;
        tray.ContextMenuStrip = menu;
        tray.DoubleClick += (_, _) => ToggleHidden();
        tray.Visible = true;
    }

    private static Icon BuildTrayIcon(CreatureDefinition creature)
    {
        var sit = creature.GetAnimation(AnimationNames.Sit).Frames[0];
        using var bmp = new Bitmap(32, 32);
        using (Graphics g = Graphics.FromImage(bmp))
        using (var r = new SpriteRenderer(creature))
        {
            g.Clear(Color.Transparent);
            int scale = Math.Max(1, 32 / Math.Max(sit.Width, sit.Height));
            r.Draw(g, sit, 0, 0, scale, flip: false);
        }
        IntPtr handle = bmp.GetHicon();
        // Clone so the Icon owns its own handle; the GDI handle from GetHicon is then released.
        using Icon temp = Icon.FromHandle(handle);
        Icon owned = (Icon)temp.Clone();
        DestroyIcon(handle);
        return owned;
    }

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern bool DestroyIcon(IntPtr handle);

    private void ToggleHidden()
    {
        if (Visible)
        {
            balloon.Hide();
            Hide();
            return;
        }
        Rectangle wa = Screen.PrimaryScreen?.WorkingArea ?? Screen.FromControl(this).WorkingArea;
        Show(); // show first so the "I'm back" balloon isn't dropped
        brain.DropIn(wa);
        Location = brain.Position;
        Native.KeepOnTop(this);
    }

    private bool quitting;

    private void Quit()
    {
        if (quitting) return;
        quitting = true;
        if (!Visible) { tray.Visible = false; Application.Exit(); return; }
        brain.SayGoodbye();
        var t = new System.Windows.Forms.Timer { Interval = 1300 };
        t.Tick += (_, _) =>
        {
            t.Stop();
            t.Dispose();
            tray.Visible = false;
            Application.Exit();
        };
        t.Start();
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        tray.Visible = false;
        base.OnFormClosing(e);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            timer.Dispose();
            tray.Dispose();
            trayIcon.Dispose();
            balloon.Dispose();
            renderer.Dispose();
        }
        base.Dispose(disposing);
    }
}
