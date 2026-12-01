using Companion.Core.Packs;
using Companion.Core.Settings;

namespace Companion.App;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        var paths = AppPaths.Default();
        var store = new SettingsStore(paths.SettingsFile);
        AppSettings settings = store.Load();
        var text = UiStrings.Load(settings.Language);

        using var mutex = new Mutex(initiallyOwned: true, @"Local\DesktopCompanion", out bool firstInstance);
        if (!firstInstance)
        {
            MessageBox.Show(text.Get("startup.alreadyRunning"), "Desktop Companion");
            return;
        }

        ApplicationConfiguration.Initialize();

        var catalog = PackCatalog.Scan([paths.BuiltInCreatures, paths.UserCreatures]);

        // The saved creature if it's still installed, otherwise the first pack found.
        var creature = catalog.Choose(settings.Creature, settings.Variant);
        if (creature is null)
        {
            string nl = Environment.NewLine;
            string details = string.Join(nl, catalog.Errors);
            MessageBox.Show(
                text.Get("startup.noPacks") + nl + nl +
                text.Get("startup.noPacksWhere") + nl +
                string.Join(nl, catalog.SearchedFolders) + nl + nl +
                text.Get("startup.noPacksDocs") +
                (details.Length > 0 ? nl + nl + text.Get("startup.noPacksFailed") + nl + details : ""),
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
