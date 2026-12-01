using System.Drawing;
using System.Text.Json;
using Companion.Core.Sprites;

namespace Companion.Core.Packs;

/// <summary>
/// Reads a sprite sheet exported by Aseprite (File &gt; Export Sprite Sheet, JSON data, either
/// "Hash" or "Array" frames, with "Tags" enabled). Each frame tag becomes an animation.
/// Other tools that write the same format (e.g. TexturePacker's Aseprite preset, LibreSprite) work too.
/// </summary>
public sealed class AsepriteSheet
{
    private AsepriteSheet(string imagePath, IReadOnlyList<SpriteFrame> frames, IReadOnlyDictionary<string, Animation> tags)
    {
        ImagePath = imagePath;
        Frames = frames;
        Tags = tags;
    }

    /// <summary>Absolute path of the sheet image (meta.image, relative to the JSON file).</summary>
    public string ImagePath { get; }

    public IReadOnlyList<SpriteFrame> Frames { get; }

    /// <summary>Animations by tag name.</summary>
    public IReadOnlyDictionary<string, Animation> Tags { get; }

    public static AsepriteSheet Load(string jsonPath)
    {
        if (!File.Exists(jsonPath)) throw new PackLoadException($"Sprite sheet data not found: {jsonPath}");
        try
        {
            return Parse(File.ReadAllText(jsonPath), Path.GetDirectoryName(Path.GetFullPath(jsonPath))!, jsonPath);
        }
        catch (Exception e) when (e is JsonException or KeyNotFoundException or InvalidOperationException or FormatException)
        {
            throw new PackLoadException($"{jsonPath}: not valid Aseprite sheet JSON ({e.Message})", e);
        }
    }

    /// <param name="json">The sheet JSON.</param>
    /// <param name="baseDirectory">Directory that meta.image is relative to.</param>
    /// <param name="sourceName">Used in error messages.</param>
    public static AsepriteSheet Parse(string json, string baseDirectory, string sourceName = "sheet")
    {
        using JsonDocument doc = JsonDocument.Parse(json, new JsonDocumentOptions { AllowTrailingCommas = true, CommentHandling = JsonCommentHandling.Skip });
        JsonElement root = doc.RootElement;
        JsonElement meta = root.GetProperty("meta");

        string image = meta.GetProperty("image").GetString()
            ?? throw new PackLoadException($"{sourceName}: meta.image is empty.");
        string imagePath = Path.GetFullPath(Path.Combine(baseDirectory, image));

        JsonElement framesElement = root.GetProperty("frames");
        IEnumerable<JsonElement> frameElements = framesElement.ValueKind switch
        {
            JsonValueKind.Array => framesElement.EnumerateArray().ToList(),
            // "Hash" export: an object keyed by frame name, in frame order.
            JsonValueKind.Object => framesElement.EnumerateObject().Select(p => p.Value).ToList(),
            _ => throw new PackLoadException($"{sourceName}: 'frames' must be an array or an object."),
        };

        var frames = new List<SpriteFrame>();
        foreach (JsonElement f in frameElements)
        {
            if (f.TryGetProperty("rotated", out var rotated) && rotated.ValueKind == JsonValueKind.True)
                throw new PackLoadException($"{sourceName}: rotated frames aren't supported; export without rotation.");

            Rectangle source = ReadRect(f.GetProperty("frame"));
            Point offset = Point.Empty;
            Size frameSize = source.Size;
            if (f.TryGetProperty("spriteSourceSize", out var sss)) offset = ReadRect(sss).Location;
            if (f.TryGetProperty("sourceSize", out var ss)) frameSize = new Size(ss.GetProperty("w").GetInt32(), ss.GetProperty("h").GetInt32());
            int duration = f.TryGetProperty("duration", out var d) ? d.GetInt32() : 100;
            frames.Add(new SpriteFrame(imagePath, source, offset, frameSize, duration));
        }
        if (frames.Count == 0) throw new PackLoadException($"{sourceName}: the sheet has no frames.");

        var tags = new Dictionary<string, Animation>(StringComparer.Ordinal);
        if (meta.TryGetProperty("frameTags", out var frameTags))
        {
            foreach (JsonElement tag in frameTags.EnumerateArray())
            {
                string name = tag.GetProperty("name").GetString() ?? "";
                int from = tag.GetProperty("from").GetInt32();
                int to = tag.GetProperty("to").GetInt32();
                if (name.Length == 0 || from < 0 || to >= frames.Count || from > to)
                    throw new PackLoadException($"{sourceName}: tag '{name}' has an invalid frame range {from}-{to}.");
                string direction = tag.TryGetProperty("direction", out var dir) ? dir.GetString() ?? "forward" : "forward";
                tags[name] = new Animation(frames.GetRange(from, to - from + 1), ParseDirection(direction));
            }
        }

        return new AsepriteSheet(imagePath, frames, tags);
    }

    private static Rectangle ReadRect(JsonElement e) =>
        new(e.GetProperty("x").GetInt32(), e.GetProperty("y").GetInt32(), e.GetProperty("w").GetInt32(), e.GetProperty("h").GetInt32());

    private static PlaybackDirection ParseDirection(string direction) => direction.ToLowerInvariant() switch
    {
        "reverse" => PlaybackDirection.Reverse,
        "pingpong" => PlaybackDirection.PingPong,
        "pingpong_reverse" => PlaybackDirection.PingPongReverse,
        _ => PlaybackDirection.Forward,
    };
}
