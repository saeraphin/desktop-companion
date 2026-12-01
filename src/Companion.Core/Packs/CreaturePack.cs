using Companion.Core.Creatures;

namespace Companion.Core.Packs;

/// <summary>A loaded creature pack: one creature with one or more variants (coats).</summary>
public sealed class CreaturePack
{
    public CreaturePack(string id, string title, string directory, IReadOnlyList<CreatureDefinition> variants, string defaultVariantId)
    {
        if (variants.Count == 0) throw new ArgumentException("A pack needs at least one variant.", nameof(variants));
        Id = id;
        Title = title;
        Directory = directory;
        Variants = variants;
        DefaultVariant = variants.FirstOrDefault(v => v.VariantId == defaultVariantId) ?? variants[0];
    }

    public string Id { get; }
    public string Title { get; }
    public string Directory { get; }
    public IReadOnlyList<CreatureDefinition> Variants { get; }
    public CreatureDefinition DefaultVariant { get; }

    public CreatureDefinition? Variant(string? id) =>
        id is null ? null : Variants.FirstOrDefault(v => string.Equals(v.VariantId, id, StringComparison.OrdinalIgnoreCase));
}
