using System.Drawing;

namespace Companion.Core.Sprites;

/// <summary>
/// One frame of a sprite sheet. Core only knows where the pixels are; the platform layer loads the image.
/// </summary>
/// <param name="ImagePath">Absolute path of the sheet image.</param>
/// <param name="Source">Rectangle of the frame inside the sheet.</param>
/// <param name="Offset">Where the (possibly trimmed) source rectangle sits inside the untrimmed frame.</param>
/// <param name="FrameSize">Untrimmed frame size. Frames are placed on the canvas by this size.</param>
/// <param name="DurationMs">How long the frame is shown.</param>
public sealed record SpriteFrame(string ImagePath, Rectangle Source, Point Offset, Size FrameSize, int DurationMs);
