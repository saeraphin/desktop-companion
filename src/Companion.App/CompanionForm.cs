using Companion.Core.Behaviour;
using Companion.Core.Creatures;
using Companion.Core.Packs;
using Companion.Core.Settings;

namespace Companion.App;

/// <summary>
/// The window the companion lives in. It owns no behaviour: it feeds input and world state to
/// <see cref="CompanionBrain"/>, then draws whatever the brain says into a per-pixel-alpha layered window.
/// </summary>
internal sealed class CompanionForm : Form
{
    private const int DragThreshold = 4;
    private const int QuitHotkeyId = 1;

    /// <summary>Global shortcut that closes the companion from anywhere: Ctrl+Alt+Shift+Q.</summary>
    public const string QuitHotkeyText = "Ctrl+Alt+Shift+Q";

    private readonly PackCatalog catalog;
    private readonly SettingsStore settingsStore;
    private readonly AppSettings settings;
    private readonly AppPaths paths;
    private readonly CompanionRenderer renderer = new();
    private readonly SpeechBalloon balloon = new();
    private readonly System.Windows.Forms.Timer timer = new();
    private readonly NotifyIcon tray = new();

    private CompanionBrain brain;
    private Icon? trayIcon;
    private ToolStripMenuItem napItem = null!;
    private bool mouseDown;
    private bool dragging;
    private bool quitting;
    private Point downPos;
    private int tickCount;

    public CompanionForm(PackCatalog catalog, SettingsStore settingsStore, AppSettings settings, CreatureDefinition creature, AppPaths paths)
    {
        this.catalog = catalog;
        this.settingsStore = settingsStore;
        this.settings = settings;
        this.paths = paths;

        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        TopMost = true;
        StartPosition = FormStartPosition.Manual;

        Rectangle wa = Screen.PrimaryScreen?.WorkingArea ?? new Rectangle(0, 0, 1280, 720);
        int scale = ScaleFor(creature);
        brain = CreateBrain(creature, new Point(wa.Right - creature.Canvas.Width * scale - 160, wa.Top + 20), greet: true);
        Location = brain.Position;
        ClientSize = brain.Size;

        tray.Visible = true;
        ApplyCreatureToUi();

        MouseDown += OnMouseDown;
        MouseMove += OnMouseMove;
        MouseUp += OnMouseUp;
        MouseDoubleClick += (_, e) => { if (e.Button == MouseButtons.Left) brain.TellJoke(); };

        timer.Interval = CompanionBrain.MsPerTick;
        timer.Tick += OnTick;
        timer.Start();
    }

    protected override bool ShowWithoutActivation => true;

    protected override CreateParams CreateParams
    {
        get
        {
            CreateParams cp = base.CreateParams;
            // Layered: we supply every pixel with alpha via UpdateLayeredWindow. Tool window: not in Alt+Tab.
            cp.ExStyle |= Native.WS_EX_LAYERED | Native.WS_EX_TOOLWINDOW;
            return cp;
        }
    }

    // ------------------------------------------------------------------ creature

    /// <summary>Size menu choices: label and zoom factor.</summary>
    private static readonly (string Label, double Zoom)[] SizeChoices =
    [
        ("Small", 1.0),
        ("Medium", 1.5),
        ("Large", 2.0),
        ("Extra large", 3.0),
    ];

    private int ScaleFor(CreatureDefinition creature) => settings.ScaleFor(creature.BaseScale, DeviceDpi / 96.0);

    private CompanionBrain CreateBrain(CreatureDefinition creature, Point position, bool greet)
    {
        var b = new CompanionBrain(creature, ScaleFor(creature), position, DateTime.Now, greet: greet);
        b.SetActivity(settings.Activity);
        b.Spoke += OnSpoke;
        return b;
    }

    private void OnSpoke(Speech speech)
    {
        if (Visible) balloon.Say(speech.Text, brain.Bounds, speech.Duration);
    }

    private void SwitchTo(CreatureDefinition creature)
    {
        if (ReferenceEquals(creature, brain.Creature)) return;
        settings.Creature = creature.PackId;
        settings.Variant = creature.VariantId;
        SaveSettings();
        Rebuild(creature);
    }

    private void SetZoom(double zoom)
    {
        if (settings.Zoom == zoom) return;
        settings.Zoom = zoom;
        SaveSettings();
        Rebuild(brain.Creature);
    }

    /// <summary>Starts a fresh brain for <paramref name="creature"/> at the current spot, keeping the toggles.</summary>
    private void Rebuild(CreatureDefinition creature)
    {
        Rectangle old = brain.Bounds;
        bool chase = brain.ChaseCursor;
        bool reminders = brain.RemindersEnabled;
        brain.Spoke -= OnSpoke;

        int scale = ScaleFor(creature);
        var size = new Size(creature.Canvas.Width * scale, creature.Canvas.Height * scale);
        // Keep the feet where they were and the body centred on the same spot.
        var position = new Point(old.Left + old.Width / 2 - size.Width / 2, old.Bottom - size.Height);
        brain = CreateBrain(creature, position, greet: false);
        brain.SetReminders(reminders, DateTime.Now);
        if (chase) brain.SetChase(true, DateTime.Now);

        balloon.Hide();
        ApplyCreatureToUi();
        PushFrame();
    }

    /// <summary>Rebuilds everything that shows the creature's name or picture.</summary>
    private void ApplyCreatureToUi()
    {
        Text = brain.Creature.Name;

        ContextMenuStrip? oldMenu = ContextMenuStrip;
        ContextMenuStrip = BuildMenu();
        oldMenu?.Dispose();

        ContextMenuStrip? oldTrayMenu = tray.ContextMenuStrip;
        tray.ContextMenuStrip = BuildTrayMenu();
        oldTrayMenu?.Dispose();

        Icon? oldIcon = trayIcon;
        trayIcon = BuildTrayIcon(brain.Creature);
        tray.Icon = trayIcon;
        tray.Text = Truncate($"{brain.Creature.Name} the desktop companion", 63);
        oldIcon?.Dispose();
    }

    private void SaveSettings()
    {
        try
        {
            settingsStore.Save(settings);
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    // ------------------------------------------------------------------ global hotkey & startup

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        // If another app already owns the combination, registration fails and we simply go without it.
        Native.RegisterHotKey(Handle, QuitHotkeyId,
            Native.MOD_CONTROL | Native.MOD_ALT | Native.MOD_SHIFT | Native.MOD_NOREPEAT, (uint)Keys.Q);
        PushFrame();
    }

    protected override void OnHandleDestroyed(EventArgs e)
    {
        Native.UnregisterHotKey(Handle, QuitHotkeyId);
        base.OnHandleDestroyed(e);
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        PushFrame();
        ReportPackErrors();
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

    private void ReportPackErrors()
    {
        if (catalog.Errors.Count == 0) return;
        try
        {
            Directory.CreateDirectory(paths.DataFolder);
            File.WriteAllLines(paths.PackErrorLog, catalog.Errors);
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }

        string count = catalog.Errors.Count == 1 ? "1 creature pack" : $"{catalog.Errors.Count} creature packs";
        tray.ShowBalloonTip(8000, "Desktop Companion", $"{count} couldn't be loaded. Details: {paths.PackErrorLog}", ToolTipIcon.Warning);
    }

    // ------------------------------------------------------------------ loop & drawing

    private void OnTick(object? sender, EventArgs e)
    {
        if (!Visible) return;
        tickCount++;

        Rectangle bounds = brain.Bounds;
        Point centre = new(bounds.Left + bounds.Width / 2, bounds.Top + bounds.Height / 2);
        var world = new World(Screen.FromPoint(centre).WorkingArea, Cursor.Position, DateTime.Now);
        brain.Tick(world);

        PushFrame();
        if (balloon.Visible) balloon.Follow(brain.Bounds);
        if (tickCount % (CompanionBrain.TicksPerSecond * 2) == 0) Native.KeepOnTop(this);
    }

    /// <summary>Renders the current frame and moves the window to the brain's position in one call.</summary>
    private void PushFrame()
    {
        if (!IsHandleCreated) return;
        Native.UpdateLayered(this, renderer.Render(brain), brain.Position);
    }

    // Layered windows are drawn by UpdateLayeredWindow, never by WM_PAINT.
    protected override void OnPaint(PaintEventArgs e) { }

    protected override void OnPaintBackground(PaintEventArgs e) { }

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
            PushFrame();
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

        var chase = new ToolStripMenuItem("Follow my mouse") { CheckOnClick = true, Checked = brain.ChaseCursor };
        chase.CheckedChanged += (_, _) => brain.SetChase(chase.Checked, DateTime.Now);
        menu.Items.Add(chase);

        var reminders = new ToolStripMenuItem("Hourly stretch reminders") { CheckOnClick = true, Checked = brain.RemindersEnabled };
        reminders.CheckedChanged += (_, _) => brain.SetReminders(reminders.Checked, DateTime.Now);
        menu.Items.Add(reminders);

        menu.Items.Add(BuildCreatureMenu());
        menu.Items.Add(BuildSizeMenu());
        menu.Items.Add(BuildActivityMenu());
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Hide (the tray icon brings me back)", null, (_, _) => ToggleHidden());
        menu.Items.Add(new ToolStripMenuItem($"Goodbye, {name}", null, (_, _) => Quit())
        {
            ShortcutKeyDisplayString = QuitHotkeyText,
        });
        menu.Opening += (_, _) => napItem.Text = brain.State == CompanionState.Sleep ? "Wake up" : "Nap time";
        return menu;
    }

    /// <summary>"Creature" submenu: every pack, with a sub-submenu of coats when a pack has several.</summary>
    private ToolStripMenuItem BuildCreatureMenu()
    {
        var root = new ToolStripMenuItem("Creature");
        foreach (CreaturePack pack in catalog.Packs)
        {
            if (pack.Variants.Count == 1)
            {
                root.DropDownItems.Add(CreatureItem(pack.Title, pack.Variants[0]));
                continue;
            }
            var packItem = new ToolStripMenuItem(pack.Title) { Checked = pack.Variants.Contains(brain.Creature) };
            foreach (CreatureDefinition variant in pack.Variants)
                packItem.DropDownItems.Add(CreatureItem(variant.VariantName, variant));
            root.DropDownItems.Add(packItem);
        }

        root.DropDownItems.Add(new ToolStripSeparator());
        root.DropDownItems.Add("Credits...", null, (_, _) => ShowCredits());
        root.DropDownItems.Add("Open my creatures folder", null, (_, _) => OpenUserCreaturesFolder());
        return root;
    }

    private ToolStripMenuItem BuildSizeMenu()
    {
        var root = new ToolStripMenuItem("Size");
        foreach (var (label, zoom) in SizeChoices)
        {
            root.DropDownItems.Add(new ToolStripMenuItem($"{label} ({zoom:0.#}x)", null, (_, _) => SetZoom(zoom))
            {
                Checked = Math.Abs(settings.EffectiveZoom - zoom) < 0.01,
            });
        }
        return root;
    }

    private ToolStripMenuItem BuildActivityMenu()
    {
        var root = new ToolStripMenuItem("Activity");
        foreach (ActivityLevel level in Enum.GetValues<ActivityLevel>())
        {
            var item = new ToolStripMenuItem(level.ToString()) { Checked = settings.Activity == level, Tag = level };
            item.Click += (_, _) =>
            {
                SetActivity(level);
                foreach (ToolStripMenuItem i in root.DropDownItems.OfType<ToolStripMenuItem>())
                    i.Checked = i.Tag is ActivityLevel l && l == level;
            };
            root.DropDownItems.Add(item);
        }
        return root;
    }

    private void SetActivity(ActivityLevel level)
    {
        settings.Activity = level;
        SaveSettings();
        brain.SetActivity(level);
    }

    private ToolStripMenuItem CreatureItem(string text, CreatureDefinition creature) =>
        new(text, null, (_, _) => SwitchTo(creature)) { Checked = ReferenceEquals(creature, brain.Creature) };

    private void ShowCredits()
    {
        var c = brain.Creature;
        string credits = string.IsNullOrWhiteSpace(c.Credits) ? "No credits listed in this pack." : c.Credits;
        MessageBox.Show($"{c.Title}: {c.VariantName}{Environment.NewLine}{Environment.NewLine}{credits}", "Credits");
    }

    private void OpenUserCreaturesFolder()
    {
        try
        {
            Directory.CreateDirectory(paths.UserCreatures);
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(paths.UserCreatures) { UseShellExecute = true });
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.ComponentModel.Win32Exception)
        {
            MessageBox.Show(ex.Message, "Desktop Companion");
        }
    }

    private ContextMenuStrip BuildTrayMenu()
    {
        var menu = new ContextMenuStrip();
        menu.Items.Add($"Show / hide {brain.Creature.Name}", null, (_, _) => ToggleHidden());
        menu.Items.Add("Exit", null, (_, _) => Quit());
        tray.DoubleClick -= OnTrayDoubleClick;
        tray.DoubleClick += OnTrayDoubleClick;
        return menu;
    }

    private void OnTrayDoubleClick(object? sender, EventArgs e) => ToggleHidden();

    private Icon BuildTrayIcon(CreatureDefinition creature)
    {
        using Bitmap bmp = renderer.RenderIcon(creature, 32);
        IntPtr handle = bmp.GetHicon();
        // Clone so the Icon owns its own handle; the handle from GetHicon is then released.
        using Icon temp = Icon.FromHandle(handle);
        Icon owned = (Icon)temp.Clone();
        Native.DestroyIcon(handle);
        return owned;
    }

    private static string Truncate(string s, int max) => s.Length <= max ? s : s[..max];

    private void ToggleHidden()
    {
        if (Visible)
        {
            balloon.Hide();
            Hide();
            return;
        }
        Rectangle wa = Screen.PrimaryScreen?.WorkingArea ?? Screen.FromRectangle(brain.Bounds).WorkingArea;
        Show(); // show first so the "I'm back" balloon isn't dropped
        brain.DropIn(wa);
        PushFrame();
        Native.KeepOnTop(this);
    }

    private void Quit()
    {
        if (quitting) return;
        quitting = true;
        if (!Visible)
        {
            tray.Visible = false;
            Application.Exit();
            return;
        }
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
            trayIcon?.Dispose();
            balloon.Dispose();
            renderer.Dispose();
        }
        base.Dispose(disposing);
    }
}
