using System.Text.Json;
using System.Text.RegularExpressions;
using Companion.Core.Creatures;
using Companion.Core.Localization;
using Companion.Core.Packs;

namespace Companion.Core.Tests;

public partial class LocalizationTests
{
    private static string Out(params string[] parts) => Path.Combine(new[] { AppContext.BaseDirectory }.Concat(parts).ToArray());

    [GeneratedRegex(@"\{[a-z]+\}")]
    private static partial Regex Placeholder();

    private static HashSet<string> Placeholders(string s) => Placeholder().Matches(s).Select(m => m.Value).ToHashSet();

    [Theory]
    [InlineData("de-CH", "de")]
    [InlineData("de", "de")]
    [InlineData("FR-ch", "fr")]
    [InlineData("pt-BR", "en")]
    [InlineData(null, "en")]
    [InlineData("", "en")]
    public void Picks_the_closest_language(string? requested, string expected)
    {
        Assert.Equal(expected, LanguageMatcher.Best(requested, ["en", "de", "fr"]));
    }

    [Fact]
    public void Prefers_a_regional_variant_over_english_when_the_base_is_missing()
    {
        Assert.Equal("de-CH", LanguageMatcher.Best("de-AT", ["en", "de-CH"]));
    }

    [Fact]
    public void Missing_keys_borrow_from_english()
    {
        var english = new LineSet(new Dictionary<string, string[]> { ["pet"] = ["Purr"], ["food"] = ["Nom"] });
        var german = new LineSet(new Dictionary<string, string[]> { ["pet"] = ["Schnurr"], ["food"] = [] });
        var lines = new LocalizedLines(new Dictionary<string, LineSet> { ["en"] = english, ["de"] = german });

        var de = lines.For("de-CH");
        Assert.Equal("Schnurr", de.Pick("pet", new Random(1)));
        Assert.Equal("Nom", de.Pick("food", new Random(1)));
        Assert.Equal("de", lines.Resolve("de-CH"));
        Assert.Equal("Purr", lines.For("ja").Pick("pet", new Random(1)));
    }

    [Theory]
    [InlineData(null, "lines")]
    [InlineData("lines", "lines")]
    [InlineData("lines.en.json", "lines")]
    [InlineData("speech.en.json", "speech")]
    public void Lines_prefix_from_manifest(string? spec, string expected)
    {
        Assert.Equal(expected, CreaturePackLoader.LinesPrefix(spec));
    }

    [Fact]
    public void Brain_speaks_the_chosen_language()
    {
        var creature = TestPacks.Testcat();
        var brain = new Behaviour.CompanionBrain(creature, 4, new System.Drawing.Point(0, 0), DateTime.Now, new Random(1));
        brain.SetLanguage("fr-CH");
        Assert.Equal(creature.Lines.Resolve("fr-CH"), brain.Language);
    }

    // ------------------------------------------------------------------ shipped files

    public static TheoryData<string> BuiltInPacks()
    {
        var data = new TheoryData<string>();
        string root = Out("creatures");
        if (Directory.Exists(root))
            foreach (string dir in Directory.EnumerateDirectories(root).Where(d => File.Exists(Path.Combine(d, "creature.json"))))
                data.Add(Path.GetFileName(dir));
        return data;
    }

    [Theory]
    [MemberData(nameof(BuiltInPacks))]
    public void Every_speech_translation_has_every_english_key_and_placeholder(string pack)
    {
        string dir = Out("creatures", pack);
        var english = Load(Path.Combine(dir, "lines.en.json"));
        foreach (string file in Directory.EnumerateFiles(dir, "lines.*.json"))
        {
            var other = Load(file);
            foreach (var (key, variants) in english)
            {
                Assert.True(other.TryGetValue(key, out var translated) && translated.Length > 0, $"{Path.GetFileName(file)} lacks '{key}'");
                var expected = variants.SelectMany(Placeholders).ToHashSet();
                var actual = translated!.SelectMany(Placeholders).ToHashSet();
                Assert.True(expected.SetEquals(actual), $"{Path.GetFileName(file)} '{key}': placeholders {string.Join(",", actual)} vs {string.Join(",", expected)}");
            }
        }

        static Dictionary<string, string[]> Load(string path) =>
            JsonSerializer.Deserialize<Dictionary<string, string[]>>(File.ReadAllText(path))!;
    }

    [Fact]
    public void Every_ui_translation_has_every_english_key_and_placeholder()
    {
        string dir = Out("UiStrings");
        var english = Load(Path.Combine(dir, "ui.en.json"));
        var files = Directory.EnumerateFiles(dir, "ui.*.json").ToList();
        Assert.True(files.Count >= 3, "expected at least en, de and fr");
        foreach (string file in files)
        {
            var other = Load(file);
            Assert.Empty(other.Keys.Except(english.Keys)); // no stale keys
            foreach (var (key, value) in english)
            {
                Assert.True(other.TryGetValue(key, out var translated) && translated.Length > 0, $"{Path.GetFileName(file)} lacks '{key}'");
                Assert.True(Placeholders(value).SetEquals(Placeholders(translated!)), $"{Path.GetFileName(file)} '{key}' placeholders differ");
            }
        }

        static Dictionary<string, string> Load(string path) =>
            JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(path))!;
    }

    [Fact]
    public void Ui_text_fills_placeholders_and_falls_back()
    {
        var text = UiText.Load(new Dictionary<string, string>
        {
            ["en"] = """{ "menu.pet": "Pet {name}", "only.en": "English only" }""",
            ["de"] = """{ "menu.pet": "{name} streicheln" }""",
        }, "de-CH");

        Assert.Equal("de", text.Language);
        Assert.Equal("Biscuit streicheln", text.Get("menu.pet", ("name", "Biscuit")));
        Assert.Equal("English only", text.Get("only.en"));
        Assert.Equal("no.such.key", text.Get("no.such.key"));
        Assert.Equal("Pet Biscuit", text.WithLanguage("en").Get("menu.pet", ("name", "Biscuit")));
    }
}
