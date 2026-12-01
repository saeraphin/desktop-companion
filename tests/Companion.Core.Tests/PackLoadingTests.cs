using System.Text.Json.Nodes;
using Companion.Core.Creatures;
using Companion.Core.Packs;
using Companion.Core.Settings;

namespace Companion.Core.Tests;

public sealed class PackLoadingTests : IDisposable
{
    private readonly string temp = Path.Combine(Path.GetTempPath(), "companion-tests-" + Guid.NewGuid().ToString("N"));

    public PackLoadingTests() => Directory.CreateDirectory(temp);

    public void Dispose()
    {
        try { Directory.Delete(temp, recursive: true); } catch (IOException) { }
    }

    private const string ArraySheet = """
        {
          "frames": [
            { "frame": { "x": 0,  "y": 0, "w": 8, "h": 8 }, "sourceSize": { "w": 8, "h": 8 }, "spriteSourceSize": { "x": 0, "y": 0, "w": 8, "h": 8 }, "duration": 100 },
            { "frame": { "x": 8,  "y": 0, "w": 8, "h": 8 }, "sourceSize": { "w": 8, "h": 8 }, "spriteSourceSize": { "x": 0, "y": 0, "w": 8, "h": 8 }, "duration": 100 },
            { "frame": { "x": 16, "y": 0, "w": 8, "h": 8 }, "sourceSize": { "w": 8, "h": 8 }, "spriteSourceSize": { "x": 0, "y": 0, "w": 8, "h": 8 }, "duration": 100 }
          ],
          "meta": {
            "image": "sheet.png",
            "frameTags": [
              { "name": "walk-left", "from": 0, "to": 1, "direction": "forward" },
              { "name": "front", "from": 2, "to": 2, "direction": "forward" }
            ]
          }
        }
        """;

    [Fact]
    public void Parses_array_and_hash_frame_exports()
    {
        var array = AsepriteSheet.Parse(ArraySheet, temp);
        // Same sheet in Aseprite's "Hash" layout: frames as an object keyed by frame name.
        var node = JsonNode.Parse(ArraySheet)!;
        var frameArray = node["frames"]!.AsArray();
        var frameObject = new JsonObject();
        for (int i = 0; i < frameArray.Count; i++) frameObject[$"sheet {i}.aseprite"] = frameArray[i]!.DeepClone();
        node["frames"] = frameObject;
        string hash = node.ToJsonString();
        var hashed = AsepriteSheet.Parse(hash, temp);

        Assert.Equal(3, array.Frames.Count);
        Assert.Equal(array.Frames.Select(f => f.Source), hashed.Frames.Select(f => f.Source));
        Assert.Equal(Path.Combine(temp, "sheet.png"), array.ImagePath);
        Assert.Equal(2, array.Tags["walk-left"].Frames.Count);
    }

    [Fact]
    public void Maps_behaviours_to_tags_and_single_frames()
    {
        var sheet = AsepriteSheet.Parse(ArraySheet, temp);
        var anims = CreaturePackLoader.BuildAnimations(sheet, new Dictionary<string, string> { ["sit"] = "walk-left:1" }, "test");
        Assert.Single(anims["sit"].Frames);
        Assert.Equal(8, anims["sit"].Frames[0].Source.X);
        Assert.Throws<PackLoadException>(() =>
            CreaturePackLoader.BuildAnimations(sheet, new Dictionary<string, string> { ["sit"] = "nope" }, "test"));
    }

    [Fact]
    public void Directional_animations_and_mirroring()
    {
        var sheet = AsepriteSheet.Parse(ArraySheet, temp);
        var anims = CreaturePackLoader.BuildAnimations(sheet, new Dictionary<string, string> { ["sit"] = "front" }, "test");
        var creature = TestPacks.Testcat();
        var custom = new CreatureDefinition
        {
            PackId = "t", VariantId = "v", Name = "T", Title = "T", VariantName = "V",
            Canvas = new System.Drawing.Size(8, 8), Animations = anims, Particles = creature.Particles,
            Effects = creature.Effects, Lines = creature.Lines,
        };

        var (left, flipLeft) = custom.Resolve("walk", facingLeft: true);
        var (right, flipRight) = custom.Resolve("walk", facingLeft: false);
        Assert.Same(anims["walk-left"], left);
        Assert.False(flipLeft);
        Assert.Same(anims["walk-left"], right); // only a left walk exists, so it's mirrored
        Assert.True(flipRight);

        var (happy, _) = custom.Resolve("happy", facingLeft: false); // falls back to sit
        Assert.Same(anims["sit"], happy);
    }

    [Fact]
    public void Catalog_skips_broken_packs_and_later_folders_override()
    {
        string user = Path.Combine(temp, "user");
        string broken = Path.Combine(user, "broken");
        Directory.CreateDirectory(broken);
        File.WriteAllText(Path.Combine(broken, "creature.json"), "{ \"id\": \"broken\" }");

        var catalog = PackCatalog.Scan([TestPacks.Root, user, Path.Combine(temp, "missing")]);

        Assert.Contains(catalog.Packs, p => p.Id == "testcat");
        Assert.DoesNotContain(catalog.Packs, p => p.Id == "broken");
        Assert.Single(catalog.Errors);
        Assert.Equal("testcat", catalog.Choose("nope", null)!.PackId);
    }

    [Theory]
    [InlineData(2, 1.0, 2.0, 4)]     // pack scale 2, 100% display, Large
    [InlineData(2, 1.5, 1.5, 5)]     // 150% display, Medium: 4.5 rounds up to 5
    [InlineData(4, 1.0, 0.1, 2)]     // zoom below the minimum is clamped to 0.5
    [InlineData(1, 1.0, double.NaN, 2)] // broken value falls back to the default (2x)
    public void Scale_combines_pack_display_and_zoom(int packScale, double dpiScale, double zoom, int expected)
    {
        var settings = new AppSettings { Zoom = zoom };
        Assert.Equal(expected, settings.ScaleFor(packScale, dpiScale));
    }

    [Fact]
    public void Settings_round_trip_and_survive_a_broken_file()
    {
        var store = new SettingsStore(Path.Combine(temp, "sub", "settings.json"));
        Assert.Null(store.Load().Creature);

        store.Save(new AppSettings { Creature = "testcat", Variant = "plain", Zoom = 1.5, Activity = Companion.Core.Behaviour.ActivityLevel.Playful });
        var loaded = store.Load();
        Assert.Equal("testcat", loaded.Creature);
        Assert.Equal("plain", loaded.Variant);
        Assert.Equal(1.5, loaded.Zoom);
        Assert.Equal(Companion.Core.Behaviour.ActivityLevel.Playful, loaded.Activity);
        Assert.Contains("\"Playful\"", File.ReadAllText(store.Path), StringComparison.Ordinal); // readable in the file

        File.WriteAllText(store.Path, "{ not json");
        Assert.Null(store.Load().Creature);
    }
}
