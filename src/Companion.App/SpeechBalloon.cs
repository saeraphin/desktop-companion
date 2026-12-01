using System.Drawing.Drawing2D;
using System.Drawing.Text;

namespace Companion.App;

/// <summary>A cream-and-black, Windows 95 style speech balloon that points at the companion.</summary>
internal sealed class SpeechBalloon : Form
{
    private static readonly Color Cream = Color.FromArgb(255, 255, 225);

    private readonly Font font = new("Microsoft Sans Serif", 9f);
    private readonly SolidBrush creamBrush = new(Cream);
    private readonly Pen creamPen = new(Cream);
    private readonly System.Windows.Forms.Timer life = new();

    private string text = "";
    private int pad = 8;
    private int tail = 14;
    private int tailX = 20;

    public SpeechBalloon()
    {
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        TopMost = true;
        StartPosition = FormStartPosition.Manual;
        BackColor = Color.Magenta;
        TransparencyKey = Color.Magenta;
        DoubleBuffered = true;
        life.Tick += (_, _) => { life.Stop(); Hide(); };
        Click += (_, _) => Hide();
    }

    protected override bool ShowWithoutActivation => true;

    protected override CreateParams CreateParams
    {
        get
        {
            CreateParams cp = base.CreateParams;
            cp.ExStyle |= Native.WS_EX_TOOLWINDOW | Native.WS_EX_TOPMOST | Native.WS_EX_NOACTIVATE;
            return cp;
        }
    }

    public void Say(string message, Rectangle anchor, TimeSpan duration)
    {
        text = message;
        float k = DeviceDpi / 96f;
        pad = (int)(8 * k);
        tail = (int)(14 * k);

        Size textSize;
        using (Graphics g = CreateGraphics())
        {
            g.TextRenderingHint = TextRenderingHint.SingleBitPerPixelGridFit;
            SizeF measured = g.MeasureString(text, font, (int)(230 * k));
            textSize = new Size((int)Math.Ceiling(measured.Width) + 2, (int)Math.Ceiling(measured.Height));
        }

        ClientSize = new Size(textSize.Width + 2 * pad + 1, textSize.Height + 2 * pad + tail + 1);
        Follow(anchor);
        Invalidate();
        if (!Visible) Show();
        Native.KeepOnTop(this);

        life.Stop();
        life.Interval = Math.Max(1000, (int)duration.TotalMilliseconds);
        life.Start();
    }

    /// <summary>Keeps the balloon above <paramref name="anchor"/> and on screen.</summary>
    public void Follow(Rectangle anchor)
    {
        Rectangle wa = Screen.FromRectangle(anchor).WorkingArea;
        int cx = anchor.Left + anchor.Width / 2;
        int x = Math.Clamp(cx - Width / 2, wa.Left + 2, Math.Max(wa.Left + 2, wa.Right - Width - 2));
        int y = Math.Max(wa.Top, anchor.Top + anchor.Height / 3 - Height);
        int newTail = Math.Clamp(cx - x, pad + tail, Math.Max(pad + tail, Width - pad - tail / 2));

        if (x != Left || y != Top) Location = new Point(x, y);
        if (newTail != tailX)
        {
            tailX = newTail;
            Invalidate();
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.None;
        g.Clear(Color.Magenta);

        int bw = ClientSize.Width - 1;
        int bh = ClientSize.Height - tail - 1;
        g.FillRectangle(creamBrush, 0, 0, bw, bh);
        g.DrawRectangle(Pens.Black, 0, 0, bw, bh);

        Point a = new(tailX - tail / 2, bh);
        Point b = new(tailX + tail / 4, bh);
        Point c = new(tailX, bh + tail);
        g.FillPolygon(creamBrush, new[] { a, b, c });
        g.DrawLine(Pens.Black, a, c);
        g.DrawLine(Pens.Black, b, c);
        g.DrawLine(creamPen, a.X + 1, bh, b.X - 1, bh);

        g.TextRenderingHint = TextRenderingHint.SingleBitPerPixelGridFit;
        g.DrawString(text, font, Brushes.Black, new RectangleF(pad, pad, bw - 2 * pad + 2, bh - 2 * pad + 2));
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            life.Dispose();
            font.Dispose();
            creamBrush.Dispose();
            creamPen.Dispose();
        }
        base.Dispose(disposing);
    }
}
