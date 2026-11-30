namespace Odak;

static class Program
{
    [STAThread]
    static void Main()
    {
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);

        // tek örnek: zaten açıksa onu öne getir
        using var mutex = new Mutex(true, "Odak25_5_SingleInstance", out bool isNew);
        if (!isNew)
        {
            MessageBox.Show("Odak zaten açık.", "Odak", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        Application.ThreadException += (_, e) => ShowError(e.Exception);
        AppDomain.CurrentDomain.UnhandledException += (_, e) => ShowError(e.ExceptionObject as Exception);

        Application.Run(new MainForm());
    }

    static void ShowError(Exception? ex)
    {
        try
        {
            File.AppendAllText(Path.Combine(AppState.Folder, "error.log"),
                $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {ex}\n\n");
        }
        catch { }
    }
}
