using Companion.Core.Creatures;
using Companion.Core.Packs;

namespace Companion.Core.Tests;

internal static class TestPacks
{
    public static string BuiltInRoot => Path.Combine(AppContext.BaseDirectory, "creatures");

    public static CreaturePack BiscuitPack() => CreaturePackLoader.Load(Path.Combine(BuiltInRoot, "biscuit"));

    public static CreatureDefinition Biscuit() => BiscuitPack().DefaultVariant;
}
