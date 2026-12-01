using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using Companion.Core.Behaviour;
using Companion.Core.Creatures;
using Companion.Core.Sprites;

namespace Companion.App;

/// <summary>Draws the brain's current frame and particles into a transparent bitmap for the layered window.</summary>
internal sealed class CompanionRenderer : IDisposable
{
    private readonly SheetCache sheets = new();
    private Bitmap? buffer;

    public Bitmap Render(CompanionBrain brain)
    {
        Size size = brain.Size;
        if (buffer is null || buffer.Size != size)
        {
            buffer?.Dispose();
            buffer = new Bitmap(size.Width, size.Height, PixelFormat.Format32bppArgb);
        }

        using Graphics g = Graphics.FromImage(buffer);
        Configure(g, brain.Creature.PixelArt);
        g.Clear(Color.Transparent);

        CreatureDefinition creature = brain.Creature;
        SpriteFrame frame = brain.Frame;
        int frameX = (creature.Canvas.Width - frame.FrameSize.Width) / 2;
        int frameY = creature.Canvas.Height - frame.FrameSize.Height;
        DrawFrame(g, frame, frameX, frameY, creature.Canvas.Width, brain.Scale, brain.Flip);

        foreach (Particle p in brain.Particles)
        {
            if (creature.Particles.TryGetValue(p.Kind, out Animation? anim))
                DrawFrame(g, anim.FrameAt(0), (int)p.X, (int)p.Y, creature.Canvas.Width, brain.Scale, flip: false);
        }
        return buffer;
    }

    /// <summary>A small square image of the creature's sitting frame, for the tray icon.</summary>
    public Bitmap RenderIcon(CreatureDefinition creature, int size)
    {
        SpriteFrame frame = creature.Resolve(AnimationNames.Sit, facingLeft: false).Animation.FrameAt(0);
        int scale = Math.Max(1, size / Math.Max(frame.FrameSize.Width, frame.FrameSize.Height));
        var bmp = new Bitmap(size, size, PixelFormat.Format32bppArgb);
        using Graphics g = Graphics.FromImage(bmp);
        Configure(g, creature.PixelArt);
        g.Clear(Color.Transparent);
        int artSize = size / scale;
        int x = (artSize - frame.FrameSize.Width) / 2;
        int y = (artSize - frame.FrameSize.Height) / 2;
        DrawFrame(g, frame, x, y, artSize, scale, flip: false);
        return bmp;
    }

    /// <summary>
    /// Draws <paramref name="frame"/> with its untrimmed top-left at (<paramref name="artX"/>, <paramref name="artY"/>)
    /// in art pixels. When flipped, the frame is mirrored across the centre of a canvas <paramref name="canvasWidth"/> wide.
    /// </summary>
    private void DrawFrame(Graphics g, SpriteFrame frame, int artX, int artY, int canvasWidth, int scale, bool flip)
    {
        Bitmap sheet = sheets.Get(frame.ImagePath);
        int x = artX + frame.Offset.X;
        int y = artY + frame.Offset.Y;
        int w = frame.Source.Width;
        int h = frame.Source.Height;
        if (flip) x = canvasWidth - x - w;

        var dest = new Rectangle(x * scale, y * scale, w * scale, h * scale);
        if (!flip)
        {
            g.DrawImage(sheet, dest, frame.Source, GraphicsUnit.Pixel);
            return;
        }

        GraphicsState state = g.Save();
        g.TranslateTransform(dest.Right, dest.Top);
        g.ScaleTransform(-1, 1);
        g.DrawImage(sheet, new Rectangle(0, 0, dest.Width, dest.Height), frame.Source, GraphicsUnit.Pixel);
        g.Restore(state);
    }

    private static void Configure(Graphics g, bool pixelArt)
    {
        g.CompositingMode = CompositingMode.SourceOver;
        if (pixelArt)
        {
            g.InterpolationMode = InterpolationMode.NearestNeighbor;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            g.SmoothingMode = SmoothingMode.None;
        }
        else
        {
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.SmoothingMode = SmoothingMode.AntiAlias;
        }
    }

    public void Dispose()
    {
        buffer?.Dispose();
        sheets.Dispose();
    }
}
