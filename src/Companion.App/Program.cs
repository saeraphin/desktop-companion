using Companion.Core.Creatures;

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
        Application.Run(new CompanionForm(Biscuit.Create()));
    }
}
