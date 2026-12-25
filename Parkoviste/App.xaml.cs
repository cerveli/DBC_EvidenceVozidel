using System.Globalization;
using System.Windows;
using DataEntity;

namespace Parkoviste;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("cs-CZ");
        bool ukazka = e.Args.Contains("--ukazka");
        try
        {
            Globals.Spustit(new ParkovisteContext(ukazka ? ParkovisteContext.UkazkovaDb : ParkovisteContext.ProvozniDb));
            MainWindow = new HlavniView();
            MainWindow.Show();
        }
        catch (Exception ex)
        {
            Globals.Upozorni("Aplikaci se nepodařilo spustit. Zkontrolujte SQL Server Express LocalDB.\n\n"
                + Globals.PopisChyby(ex));
            Shutdown(1);
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        Globals.context?.Dispose();
        base.OnExit(e);
    }
}
