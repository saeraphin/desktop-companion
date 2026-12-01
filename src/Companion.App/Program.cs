using Companion.Core.Packs;
using Companion.Core.Settings;

namespace Companion.App;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        using var mutex = new Mutex(initiallyOwned: true, @"Local\DesktopCompanion", out bool firstInstance);
        if (!firstInstance)
        {
            MessageBox.Show("Your companion is already on your desktop!", "Desktop Companion");
            return;
        }

        ApplicationConfiguration.Initialize();

        var paths = AppPaths.Default();
        var catalog = PackCatalog.Scan([paths.BuiltInCreatures, paths.UserCreatures]);
        var store = new SettingsStore(paths.SettingsFile);
        AppSettings settings = store.Load();

        // The saved creature if it's still installed, otherwise the first pack found.
        var creature = catalog.Choose(settings.Creature, settings.Variant);
        if (creature is null)
        {
            string nl = Environment.NewLine;
            string details = string.Join(nl, catalog.Errors);
            MessageBox.Show(
                "No creature packs found, so there's nobody to put on your desktop." + nl + nl +
                "Add a pack folder (with a creature.json) to one of:" + nl +
                string.Join(nl, catalog.SearchedFolders) + nl + nl +
                "See docs/creature-packs.md for the format." +
                (details.Length > 0 ? nl + nl + "Packs that failed to load:" + nl + details : ""),
                "Desktop Companion", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        Application.Run(new CompanionForm(catalog, store, settings, creature, paths));
    }
}

/// <summary>Where the app reads packs and keeps its files.</summary>
internal sealed record AppPaths(string BuiltInCreatures, string DataFolder)
{
    /// <summary>Packs shipped next to the .exe, plus %APPDATA%\DesktopCompanion for settings and extra packs.</summary>
    public static AppPaths Default() => new(
        Path.Combine(AppContext.BaseDirectory, "creatures"),
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "DesktopCompanion"));

    public string UserCreatures => Path.Combine(DataFolder, "creatures");
    public string SettingsFile => Path.Combine(DataFolder, "settings.json");
    public string PackErrorLog => Path.Combine(DataFolder, "pack-errors.log");
}
