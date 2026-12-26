using MouseOdometer.Core;

namespace MouseOdometer.App;

internal static class Program
{
    [STAThread]
    private static int Main()
    {
        // Only one copy per signed-in user; a second launch just exits.
        using var mutex = new Mutex(initiallyOwned: true, @"Local\MouseOdometer-6c1f6e0a-3b7e-4a0c-9b8f-2d5f9e1c7a41", out var isFirst);
        if (!isFirst)
        {
            MessageBox.Show("Mouse Odometer is already running. Look for its icon in the system tray.",
                "Mouse Odometer", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return 0;
        }

        ApplicationConfiguration.Initialize(); // per-monitor DPI awareness, so the hook sees real pixels
        try
        {
            using var context = new TrayContext(
                new JsonOdometerStore(JsonOdometerStore.DefaultPath),
                new JsonHeatmapStore(JsonHeatmapStore.DefaultPath));
            Application.Run(context);
            return 0;
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Mouse Odometer couldn't start:\n{ex.Message}", "Mouse Odometer",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
            return 1;
        }
    }
}
