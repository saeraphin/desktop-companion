using Companion.Core.Creatures;
using Companion.Core.Packs;

namespace Companion.Core.Tests;

internal static class TestPacks
{
    /// <summary>Folder holding the test-only packs (copied from TestData/creatures).</summary>
    public static string Root => Path.Combine(AppContext.BaseDirectory, "TestData", "creatures");

    public static CreaturePack TestcatPack() => CreaturePackLoader.Load(Path.Combine(Root, "testcat"));

    /// <summary>A complete but placeholder creature: every animation, effect and line key.</summary>
    public static CreatureDefinition Testcat() => TestcatPack().DefaultVariant;
}
