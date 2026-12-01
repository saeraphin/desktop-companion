using Companion.Core.Creatures;

namespace Companion.Core.Packs;

/// <summary>
/// All creature packs found in a list of folders. Later folders win when two packs share an id,
/// so a pack in the user folder can override a built-in one.
/// </summary>
public sealed class PackCatalog
{
    private PackCatalog(IReadOnlyList<CreaturePack> packs, IReadOnlyList<string> errors, IReadOnlyList<string> searched)
    {
        Packs = packs;
        Errors = errors;
        SearchedFolders = searched;
    }

    public IReadOnlyList<CreaturePack> Packs { get; }

    /// <summary>One message per pack that failed to load. Broken packs are skipped, not fatal.</summary>
    public IReadOnlyList<string> Errors { get; }

    public IReadOnlyList<string> SearchedFolders { get; }

    /// <param name="roots">Folders that contain one sub-folder per pack. Missing folders are ignored.</param>
    public static PackCatalog Scan(IEnumerable<string> roots)
    {
        var byId = new Dictionary<string, CreaturePack>(StringComparer.OrdinalIgnoreCase);
        var order = new List<string>();
        var errors = new List<string>();
        var searched = new List<string>();

        foreach (string root in roots)
        {
            searched.Add(root);
            if (!Directory.Exists(root)) continue;
            foreach (string dir in Directory.EnumerateDirectories(root).Order(StringComparer.OrdinalIgnoreCase))
            {
                if (!File.Exists(Path.Combine(dir, CreaturePackLoader.ManifestFileName))) continue;
                try
                {
                    CreaturePack pack = CreaturePackLoader.Load(dir);
                    if (!byId.ContainsKey(pack.Id)) order.Add(pack.Id);
                    byId[pack.Id] = pack;
                }
                catch (PackLoadException e)
                {
                    errors.Add(e.Message);
                }
                catch (IOException e)
                {
                    errors.Add($"{dir}: {e.Message}");
                }
                catch (UnauthorizedAccessException e)
                {
                    errors.Add($"{dir}: {e.Message}");
                }
            }
        }

        return new PackCatalog(order.Select(id => byId[id]).ToList(), errors, searched);
    }

    public CreaturePack? Pack(string? id) =>
        id is null ? null : Packs.FirstOrDefault(p => string.Equals(p.Id, id, StringComparison.OrdinalIgnoreCase));

    /// <summary>The requested creature if it exists, else the preferred fallback pack, else the first pack.</summary>
    public CreatureDefinition? Choose(string? packId, string? variantId, string? fallbackPackId = null)
    {
        CreaturePack? pack = Pack(packId);
        if (pack is not null) return pack.Variant(variantId) ?? pack.DefaultVariant;
        return (Pack(fallbackPackId) ?? Packs.FirstOrDefault())?.DefaultVariant;
    }
}
