using Companion.Core.Packs;
using Companion.Core.Settings;

namespace Companion.App;

internal static class Program
{
    /// <summary>Used when no creature is saved in settings or the saved one is gone.</summary>
    public const string DefaultPackId = "biscuit";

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

        var creature = catalog.Choose(settings.Creature, settings.Variant, DefaultPackId);
        if (creature is null)
        {
            string details = string.Join(Environment.NewLine, catalog.Errors);
            MessageBox.Show(
                "No creature packs could be loaded. Looked in:" + Environment.NewLine +
                string.Join(Environment.NewLine, catalog.SearchedFolders) +
                (details.Length > 0 ? Environment.NewLine + Environment.NewLine + details : ""),
                "Desktop Companion", MessageBoxButtons.OK, MessageBoxIcon.Error);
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
