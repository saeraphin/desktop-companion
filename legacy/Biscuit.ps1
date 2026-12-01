# Biscuit - a retro desktop cat for Windows 11
# Runs on the PowerShell and .NET that ship with Windows. Nothing to install.
# Start it with "Start Biscuit.bat" (or right-click this file > Run with PowerShell).

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Windows.Forms
Add-Type -AssemblyName System.Drawing

$source = @'
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace BiscuitCat
{
    static class Native
    {
        [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
        [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr hWnd, IntPtr after, int x, int y, int cx, int cy, uint flags);
        static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);
        public static void KeepOnTop(Form f)
        {
            // SWP_NOSIZE | SWP_NOMOVE | SWP_NOACTIVATE
            if (f.Visible && f.IsHandleCreated) SetWindowPos(f.Handle, HWND_TOPMOST, 0, 0, 0, 0, 0x0001 | 0x0002 | 0x0010);
        }
    }

    static class Art
    {
        public static readonly string[] Sit = {
            "..K.......K.....",
            ".KPK.....KPK....",
            ".KOOKKKKKOOK....",
            ".KOOoOoOoOOK....",
            "KOOEKOOOEKOOK...",
            "KOOEKOOOEKOOK...",
            "KOWOOOPOOOWOK...",
            ".KWWWKWKWWWK....",
            "..KKWWWWWKK.....",
            "..KOWWWWWOK.....",
            ".KOOWWWWWOOK..K.",
            ".KoOWWWWWOoK.KOK",
            ".KOOOWWWOOOK.KOK",
            ".KoOKOOOKOoKKOK.",
            ".KWWKWWWKWWKOK..",
            "..KKKKKKKKKKK..."
        };
        public static readonly string[] Blink = {
            "..K.......K.....",
            ".KPK.....KPK....",
            ".KOOKKKKKOOK....",
            ".KOOoOoOoOOK....",
            "KOOOOOOOOOOOK...",
            "KOOKKOOOKKOOK...",
            "KOWOOOPOOOWOK...",
            ".KWWWKWKWWWK....",
            "..KKWWWWWKK.....",
            "..KOWWWWWOK.....",
            ".KOOWWWWWOOK..K.",
            ".KoOWWWWWOoK.KOK",
            ".KOOOWWWOOOK.KOK",
            ".KoOKOOOKOoKKOK.",
            ".KWWKWWWKWWKOK..",
            "..KKKKKKKKKKK..."
        };
        public static readonly string[] Happy = {
            "..K.......K.....",
            ".KPK.....KPK....",
            ".KOOKKKKKOOK....",
            ".KOOoOoOoOOK....",
            "KOOKKOOOKKOOK...",
            "KOKOOKOKOOKOK...",
            "KOWOOOPOOOWOK...",
            ".KWWWKWKWWWK....",
            "..KKWWWWWKK.....",
            "..KOWWWWWOK.....",
            ".KOOWWWWWOOK..K.",
            ".KoOWWWWWOoK.KOK",
            ".KOOOWWWOOOK.KOK",
            ".KoOKOOOKOoKKOK.",
            ".KWWKWWWKWWKOK..",
            "..KKKKKKKKKKK..."
        };
        public static readonly string[] Walk1 = {
            "....................",
            "..............K...K.",
            ".KK..........KPK.KPK",
            "KOK..........KOOOOOK",
            "KOK..........KOOEKOK",
            "KOK..........KOOOWWP",
            ".KOK.KKKKKKKKKOOWWWK",
            "..KOOOoOOoOOoOKWWWK.",
            "...KOOoOOoOOoOOOKK..",
            "...KOOOOOOOOOOOWK...",
            "...KOOOOOOOOOOWWK...",
            "...KOOKKKKKKKOWWK...",
            "...KOK......KOK.....",
            "...KOK.......KOK....",
            "..KWK.......KWWK....",
            "..KK.........KK....."
        };
        public static readonly string[] Walk2 = {
            "....................",
            "..............K...K.",
            ".KK..........KPK.KPK",
            "KOK..........KOOOOOK",
            "KOK..........KOOEKOK",
            "KOK..........KOOOWWP",
            ".KOK.KKKKKKKKKOOWWWK",
            "..KOOOoOOoOOoOKWWWK.",
            "...KOOoOOoOOoOOOKK..",
            "...KOOOOOOOOOOOWK...",
            "...KOOOOOOOOOOWWK...",
            "...KOOKKKKKKKOWWK...",
            "....KOK....KOK......",
            ".....KOK...KOK......",
            ".....KWWK..KWK......",
            "......KK....KK......"
        };
        public static readonly string[] Sleep = {
            "....................",
            "....................",
            "....................",
            "....................",
            "....................",
            "....................",
            "......KKKKKKKK......",
            "....KKOOoOOoOOKK.K.K",
            "...KOOoOOoOOoOOKPKPK",
            "..KOOOOOOOOOOOOKOOOK",
            "..KOoOOOOOOOOOKOOOOK",
            ".KOOOOOOOOOOOOKKKOOK",
            ".KOOOOOOOOOOOKOWWWK.",
            ".KKKOOOOOOOOOKWWWK..",
            "..KOKKKKKKKKKKKKK...",
            "...KK..............."
        };
        public static readonly string[] Heart = {
            "RR.RR",
            "RRRRR",
            ".RRR.",
            "..R.."
        };
        public static readonly string[] Zed = {
            "KKKK",
            "..K.",
            ".K..",
            "KKKK"
        };
        public static readonly Dictionary<char, Color> Palette = new Dictionary<char, Color> {
            { 'K', Color.FromArgb(16, 16, 16) },
            { 'O', Color.FromArgb(240, 150, 50) },
            { 'o', Color.FromArgb(196, 100, 24) },
            { 'W', Color.FromArgb(255, 255, 255) },
            { 'P', Color.FromArgb(255, 140, 170) },
            { 'E', Color.FromArgb(80, 200, 90) },
            { 'R', Color.FromArgb(225, 40, 70) }
        };
    }

    static class Lines
    {
        public static readonly string[] Pet = {
            "Purrrrrr...",
            "Mrrp!",
            "*headbutts your cursor*",
            "More chin scratches, please.",
            "Okay, that's enough. ...Fine, five more minutes.",
            "You have excellent petting technique."
        };
        public static readonly string[] Woken = {
            "Mrrow? I was dreaming about mice.",
            "Five more minutes...",
            "*yawns* What year is it? 1995?",
            "I wasn't asleep. I was resting my eyes."
        };
        public static readonly string[] Food = {
            "Nom nom nom!",
            "Is this... salmon? You're my favourite human.",
            "Crunch crunch. Acceptable.",
            "Thank you! I'll allow you to keep using the computer."
        };
        public static readonly string[] Drag = { "Wheee!", "Hey! Put me down!", "Mrrrow!", "I can see my house from here!" };
        public static readonly string[] Land = { "Landed on my feet. As always.", "Ta-da!", "Nailed it." };
        public static readonly string[] Jokes = {
            "Why did the cat sit on the computer? To keep an eye on the mouse!",
            "What's a cat's favourite colour? Purr-ple.",
            "How many cats does it take to change a light bulb? None. Cats don't do things on command.",
            "What do you call a pile of kittens? A meowntain.",
            "Why are cats good at video games? They have nine lives.",
            "What's a cat's favourite button on the remote? Paws.",
            "What do cats eat for breakfast? Mice Krispies.",
            "Why don't cats play poker in the jungle? Too many cheetahs."
        };
        public static readonly string[] Chat = {
            "It looks like you're working hard. Would you like a cat nap instead?",
            "Fun fact: cats sleep 12 to 16 hours a day. I'm behind schedule.",
            "Did you save your work? Ctrl+S is cheaper than tears.",
            "Tip: Win+V opens your clipboard history.",
            "Tip: Win+Shift+S takes a screenshot of part of the screen.",
            "Tip: Win+D shows the desktop. Then you can admire me properly.",
            "Tip: Ctrl+Shift+T brings back the browser tab you just closed.",
            "Tip: Win+L locks your PC when you walk away. I'll guard it.",
            "Remember 56k modems? I still hear them in my dreams.",
            "I'm not lazy. I'm in energy-saving mode.",
            "Is that your cursor? It looks very... chaseable.",
            "I knocked a pixel off your desktop. It was in my way.",
            "Look at something far away for 20 seconds. Your eyes will thank you.",
            "Have you tried turning it off and on again?",
            "Meow. That's all. Carry on."
        };
        public static readonly string[] Reminders = {
            "It's been an hour! Stand up and stretch, like me.",
            "Water break! Drink a glass, I'll guard the keyboard.",
            "Rest your eyes: look out of the window for a little while.",
            "Roll your shoulders. Wiggle your toes. Cats know best."
        };
    }

    public class Balloon : Form
    {
        string text = "";
        readonly Font font;
        readonly System.Windows.Forms.Timer life;
        readonly SolidBrush cream = new SolidBrush(Color.FromArgb(255, 255, 225));
        readonly Pen creamPen = new Pen(Color.FromArgb(255, 255, 225));
        int pad = 8, tail = 14, tailX = 20;

        public Balloon()
        {
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            BackColor = Color.Magenta;
            TransparencyKey = Color.Magenta;
            DoubleBuffered = true;
            font = new Font("Microsoft Sans Serif", 9f);
            life = new System.Windows.Forms.Timer();
            life.Tick += (o, e) => { life.Stop(); Hide(); };
            Click += (o, e) => Hide();
        }

        protected override bool ShowWithoutActivation { get { return true; } }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= 0x80 | 0x08 | 0x08000000; // TOOLWINDOW | TOPMOST | NOACTIVATE
                return cp;
            }
        }

        public void Say(string t, Rectangle cat, int ms)
        {
            text = t;
            Size sz;
            using (Graphics g = CreateGraphics())
            {
                float k = g.DpiX / 96f;
                pad = (int)(8 * k);
                tail = (int)(14 * k);
                g.TextRenderingHint = TextRenderingHint.SingleBitPerPixelGridFit;
                SizeF f = g.MeasureString(text, font, (int)(230 * k));
                sz = new Size((int)Math.Ceiling(f.Width) + 2, (int)Math.Ceiling(f.Height));
            }
            ClientSize = new Size(sz.Width + 2 * pad + 1, sz.Height + 2 * pad + tail + 1);
            Follow(cat);
            Invalidate();
            if (!Visible) Show();
            Native.KeepOnTop(this);
            life.Stop();
            life.Interval = Math.Max(1000, ms);
            life.Start();
        }

        public void Follow(Rectangle cat)
        {
            Rectangle wa = Screen.FromRectangle(cat).WorkingArea;
            int cx = cat.Left + cat.Width / 2;
            int x = cx - Width / 2;
            if (x < wa.Left + 2) x = wa.Left + 2;
            if (x > wa.Right - Width - 2) x = wa.Right - Width - 2;
            int y = cat.Top + cat.Height / 3 - Height;
            if (y < wa.Top) y = wa.Top;
            int nt = cx - x;
            int min = pad + tail, max = Width - pad - tail / 2;
            if (nt < min) nt = min;
            if (nt > max) nt = max;
            if (x != Left || y != Top) Location = new Point(x, y);
            if (nt != tailX) { tailX = nt; Invalidate(); }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.None;
            g.Clear(Color.Magenta);
            int bw = ClientSize.Width - 1;
            int bh = ClientSize.Height - tail - 1;
            g.FillRectangle(cream, 0, 0, bw, bh);
            g.DrawRectangle(Pens.Black, 0, 0, bw, bh);
            Point a = new Point(tailX - tail / 2, bh);
            Point b = new Point(tailX + tail / 4, bh);
            Point c = new Point(tailX, bh + tail);
            g.FillPolygon(cream, new Point[] { a, b, c });
            g.DrawLine(Pens.Black, a, c);
            g.DrawLine(Pens.Black, b, c);
            g.DrawLine(creamPen, a.X + 1, bh, b.X - 1, bh);
            g.TextRenderingHint = TextRenderingHint.SingleBitPerPixelGridFit;
            g.DrawString(text, font, Brushes.Black, new RectangleF(pad, pad, bw - 2 * pad + 2, bh - 2 * pad + 2));
        }
    }

    public class CatForm : Form
    {
        const int LW = 20, LH = 24, SPR_Y = 8;
        enum St { Sit, Walk, Sleep, Happy, Fall, Drag }

        class Particle { public char Kind; public float X, Y; public int Life; }

        readonly int s;
        readonly Dictionary<char, SolidBrush> brushes = new Dictionary<char, SolidBrush>();
        readonly Random rnd = new Random();
        readonly List<Particle> parts = new List<Particle>();
        readonly System.Windows.Forms.Timer timer;
        readonly Balloon bal;
        NotifyIcon tray;
        ContextMenuStrip menu;
        ToolStripMenuItem miNap, miChase, miRem;

        string[] frame = Art.Sit;
        bool faceLeft, chase, reminders = true, greeted, mouseDown, dragged;
        St st = St.Fall;
        int stTicks, stLen, animTick, blinkTicks;
        float vy;
        Point downPos, dragOff;
        DateTime lastInteract = DateTime.Now, lastFed = DateTime.Now, nextChat, nextRem;

        public CatForm(int scale)
        {
            s = scale;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            BackColor = Color.Magenta;
            TransparencyKey = Color.Magenta;
            DoubleBuffered = true;
            Text = "Biscuit";
            ClientSize = new Size(LW * s, LH * s);
            foreach (KeyValuePair<char, Color> kv in Art.Palette) brushes[kv.Key] = new SolidBrush(kv.Value);

            Rectangle wa = Screen.PrimaryScreen.WorkingArea;
            Location = new Point(wa.Right - Width - 160, wa.Top + 20);

            bal = new Balloon();
            BuildMenu();
            BuildTray();

            MouseDown += OnDown;
            MouseMove += OnMove;
            MouseUp += OnUp;
            MouseDoubleClick += OnDouble;
            FormClosing += (o, e) => { if (tray != null) tray.Visible = false; };

            nextChat = DateTime.Now.AddMinutes(rnd.Next(3, 7));
            nextRem = DateTime.Now.AddMinutes(60);

            timer = new System.Windows.Forms.Timer();
            timer.Interval = 50;
            timer.Tick += OnTick;
            timer.Start();
        }

        protected override bool ShowWithoutActivation { get { return true; } }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= 0x80; // WS_EX_TOOLWINDOW: keep out of Alt+Tab
                return cp;
            }
        }

        string Pick(string[] a) { return a[rnd.Next(a.Length)]; }

        void Say(string t, int ms) { if (Visible) bal.Say(t, Bounds, ms); }

        string Greeting()
        {
            int h = DateTime.Now.Hour;
            string hi = h < 5 ? "It's very late... shouldn't we both be asleep?"
                      : h < 12 ? "Good morning! I'm Biscuit."
                      : h < 18 ? "Good afternoon! I'm Biscuit."
                      : "Good evening! I'm Biscuit.";
            return hi + "\nClick to pet me, drag me around, double-click for a joke, right-click for more.";
        }

        // ---------- states ----------
        void GoSit() { st = St.Sit; stTicks = 0; stLen = rnd.Next(60, 220); }
        void StartWalk() { st = St.Walk; stTicks = 0; stLen = rnd.Next(40, 160); if (!chase) faceLeft = rnd.Next(2) == 0; }
        void GoSleep() { st = St.Sleep; stTicks = 0; bal.Hide(); }
        void GoHappy(int ticks) { st = St.Happy; stTicks = 0; stLen = ticks; }

        void Pet()
        {
            bool wasAsleep = st == St.Sleep;
            lastInteract = DateTime.Now;
            GoHappy(40);
            Say(wasAsleep ? Pick(Lines.Woken) : Pick(Lines.Pet), 3500);
        }

        void Feed()
        {
            lastInteract = DateTime.Now;
            lastFed = DateTime.Now;
            GoHappy(60);
            Say(Pick(Lines.Food), 4000);
        }

        void OnTick(object sender, EventArgs e)
        {
            if (!Visible) return;
            stTicks++;
            animTick++;
            Rectangle wa = Screen.FromPoint(new Point(Left + Width / 2, Top + Height / 2)).WorkingArea;
            int ground = wa.Bottom - Height;
            int speed = Math.Max(1, s / 2);

            switch (st)
            {
                case St.Drag:
                    frame = Art.Blink;
                    break;

                case St.Fall:
                    frame = Art.Walk2;
                    vy += 0.5f * s;
                    Top = Math.Min(ground, Top + (int)vy);
                    if (Top >= ground)
                    {
                        Top = ground;
                        vy = 0;
                        GoSit();
                        if (!greeted) { greeted = true; Say(Greeting(), 9000); }
                        else if (rnd.Next(3) == 0) Say(Pick(Lines.Land), 2500);
                    }
                    break;

                case St.Walk:
                {
                    Top = ground;
                    if (chase)
                    {
                        int target = Cursor.Position.X - Width / 2;
                        if (Math.Abs(target - Left) <= speed * 3) { GoSit(); break; }
                        faceLeft = target < Left;
                    }
                    int nx = Left + (faceLeft ? -speed : speed);
                    if (nx < wa.Left) { nx = wa.Left; faceLeft = false; }
                    if (nx > wa.Right - Width) { nx = wa.Right - Width; faceLeft = true; }
                    Left = nx;
                    frame = (animTick / 4) % 2 == 0 ? Art.Walk1 : Art.Walk2;
                    if (!chase && stTicks > stLen) GoSit();
                    break;
                }

                case St.Sit:
                    Top = ground;
                    if (blinkTicks > 0) { blinkTicks--; frame = Art.Blink; }
                    else { frame = Art.Sit; if (rnd.Next(70) == 0) blinkTicks = 3; }
                    if (chase)
                    {
                        if (Math.Abs(Cursor.Position.X - (Left + Width / 2)) > Width) StartWalk();
                    }
                    else if (stTicks > stLen)
                    {
                        double idle = (DateTime.Now - lastInteract).TotalMinutes;
                        if (idle > 3 && rnd.Next(2) == 0) GoSleep();
                        else if (rnd.Next(3) != 0) StartWalk();
                        else GoSit();
                    }
                    break;

                case St.Sleep:
                    Top = ground;
                    frame = Art.Sleep;
                    if (animTick % 30 == 0)
                        parts.Add(new Particle { Kind = 'z', X = faceLeft ? 3 : 13, Y = 11, Life = 40 });
                    break;

                case St.Happy:
                    Top = ground;
                    frame = Art.Happy;
                    if (animTick % 8 == 0)
                        parts.Add(new Particle { Kind = 'h', X = rnd.Next(3, 12), Y = 5, Life = 24 });
                    if (stTicks > stLen) GoSit();
                    break;
            }

            for (int i = parts.Count - 1; i >= 0; i--)
            {
                Particle p = parts[i];
                p.Life--;
                p.Y -= 0.25f;
                if (p.Kind == 'z') p.X += faceLeft ? -0.08f : 0.08f;
                if (p.Life <= 0 || p.Y < -4) parts.RemoveAt(i);
            }

            Invalidate();
            if (bal.Visible) bal.Follow(Bounds);

            DateTime now = DateTime.Now;
            if (st != St.Sleep && st != St.Drag && st != St.Fall && now > nextChat)
            {
                nextChat = now.AddMinutes(rnd.Next(4, 10));
                Say(Pick(Lines.Chat), 7000);
            }
            if (reminders && now > nextRem)
            {
                nextRem = now.AddMinutes(60);
                if (st == St.Sleep) GoSit();
                Say(Pick(Lines.Reminders), 10000);
            }
            if ((now - lastFed).TotalHours > 3 && st == St.Sit)
            {
                lastFed = now.AddHours(-2); // nag again in an hour
                Say("My bowl is empty... (right-click me and pick 'Give a treat')", 7000);
            }
            if (animTick % 40 == 0) Native.KeepOnTop(this);
        }

        // ---------- drawing ----------
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.None;
            g.Clear(Color.Magenta);
            DrawGrid(g, frame, (LW - frame[0].Length) / 2, SPR_Y, faceLeft);
            foreach (Particle p in parts)
                DrawGrid(g, p.Kind == 'h' ? Art.Heart : Art.Zed, (int)p.X, (int)p.Y, false);
        }

        void DrawGrid(Graphics g, string[] f, int ox, int oy, bool flip)
        {
            int w = f[0].Length;
            for (int r = 0; r < f.Length; r++)
            {
                string row = f[r];
                for (int c = 0; c < w; c++)
                {
                    char ch = row[flip ? w - 1 - c : c];
                    SolidBrush b;
                    if (brushes.TryGetValue(ch, out b))
                        g.FillRectangle(b, (ox + c) * s, (oy + r) * s, s, s);
                }
            }
        }

        // ---------- mouse ----------
        void OnDown(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            mouseDown = true;
            dragged = false;
            downPos = Cursor.Position;
            dragOff = new Point(Cursor.Position.X - Left, Cursor.Position.Y - Top);
        }

        void OnMove(object sender, MouseEventArgs e)
        {
            if (!mouseDown) return;
            Point c = Cursor.Position;
            if (!dragged && (Math.Abs(c.X - downPos.X) > 4 || Math.Abs(c.Y - downPos.Y) > 4))
            {
                dragged = true;
                st = St.Drag;
                parts.Clear();
                if (rnd.Next(2) == 0) Say(Pick(Lines.Drag), 2000);
            }
            if (dragged) Location = new Point(c.X - dragOff.X, c.Y - dragOff.Y);
        }

        void OnUp(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left || !mouseDown) return;
            mouseDown = false;
            lastInteract = DateTime.Now;
            if (dragged) { st = St.Fall; vy = 0; }
            else Pet();
        }

        void OnDouble(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left) Say(Pick(Lines.Jokes), 8000);
        }

        // ---------- menus ----------
        void BuildMenu()
        {
            menu = new ContextMenuStrip();
            menu.Renderer = new ToolStripSystemRenderer();
            menu.Items.Add("Pet Biscuit", null, (o, e) => Pet());
            menu.Items.Add("Give a treat", null, (o, e) => Feed());
            menu.Items.Add("Tell me a joke", null, (o, e) => Say(Pick(Lines.Jokes), 8000));
            menu.Items.Add("Say something", null, (o, e) => Say(Pick(Lines.Chat), 7000));
            miNap = new ToolStripMenuItem("Nap time", null, (o, e) =>
            {
                if (st == St.Sleep) { lastInteract = DateTime.Now; GoSit(); Say(Pick(Lines.Woken), 3000); }
                else GoSleep();
            });
            menu.Items.Add(miNap);
            menu.Items.Add(new ToolStripSeparator());
            miChase = new ToolStripMenuItem("Follow my mouse");
            miChase.CheckOnClick = true;
            miChase.CheckedChanged += (o, e) =>
            {
                chase = miChase.Checked;
                lastInteract = DateTime.Now;
                if (chase) { if (st == St.Sleep) GoSit(); Say("Ooh, a mouse! I'm on it.", 2500); }
            };
            menu.Items.Add(miChase);
            miRem = new ToolStripMenuItem("Hourly stretch reminders");
            miRem.CheckOnClick = true;
            miRem.Checked = true;
            miRem.CheckedChanged += (o, e) => { reminders = miRem.Checked; nextRem = DateTime.Now.AddMinutes(60); };
            menu.Items.Add(miRem);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("Hide (the tray icon brings me back)", null, (o, e) => ToggleHidden());
            menu.Items.Add("Goodbye, Biscuit", null, (o, e) => Quit());
            menu.Opening += (o, e) => { miNap.Text = st == St.Sleep ? "Wake up" : "Nap time"; };
            ContextMenuStrip = menu;
        }

        void BuildTray()
        {
            tray = new NotifyIcon();
            tray.Text = "Biscuit the desktop cat";
            tray.Icon = MakeIcon();
            ContextMenuStrip tm = new ContextMenuStrip();
            tm.Items.Add("Show / hide Biscuit", null, (o, e) => ToggleHidden());
            tm.Items.Add("Exit", null, (o, e) => Quit());
            tray.ContextMenuStrip = tm;
            tray.DoubleClick += (o, e) => ToggleHidden();
            tray.Visible = true;
        }

        Icon MakeIcon()
        {
            Bitmap bmp = new Bitmap(32, 32);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.Transparent);
                for (int r = 0; r < Art.Sit.Length; r++)
                    for (int c = 0; c < Art.Sit[r].Length; c++)
                    {
                        Color col;
                        if (Art.Palette.TryGetValue(Art.Sit[r][c], out col))
                            using (SolidBrush b = new SolidBrush(col)) g.FillRectangle(b, c * 2, r * 2, 2, 2);
                    }
            }
            return Icon.FromHandle(bmp.GetHicon());
        }

        void ToggleHidden()
        {
            if (Visible) { bal.Hide(); Hide(); }
            else
            {
                Rectangle wa = Screen.PrimaryScreen.WorkingArea;
                Location = new Point(Math.Max(wa.Left, Math.Min(Left, wa.Right - Width)), wa.Top + 20);
                st = St.Fall;
                vy = 0;
                Show();
                Native.KeepOnTop(this);
                Say("I'm back!", 2500);
            }
        }

        void Quit()
        {
            Say("See you later! *purr*", 1500);
            System.Windows.Forms.Timer t = new System.Windows.Forms.Timer();
            t.Interval = 1300;
            t.Tick += (o, e) =>
            {
                t.Stop();
                tray.Visible = false;
                tray.Dispose();
                Application.Exit();
            };
            t.Start();
        }
    }

    public static class App
    {
        public static void Run()
        {
            bool created;
            using (System.Threading.Mutex m = new System.Threading.Mutex(true, "Local\\BiscuitDesktopCat", out created))
            {
                if (!created)
                {
                    MessageBox.Show("Biscuit is already on your desktop!", "Biscuit");
                    return;
                }
                try { Native.SetProcessDPIAware(); } catch { }
                Application.EnableVisualStyles();
                float dpi;
                using (Graphics g = Graphics.FromHwnd(IntPtr.Zero)) dpi = g.DpiX;
                int scale = Math.Max(3, (int)Math.Round(4 * dpi / 96f));
                Application.Run(new CatForm(scale));
            }
        }
    }
}
'@

try {
    Add-Type -TypeDefinition $source -Language CSharp -ReferencedAssemblies System.Windows.Forms, System.Drawing
    [BiscuitCat.App]::Run()
}
catch {
    [System.Windows.Forms.MessageBox]::Show("Biscuit couldn't start:`n`n" + $_.Exception.Message, "Biscuit") | Out-Null
}
