using System.ComponentModel;
using System.Windows;

namespace Parkoviste;

public static class Dialogy
{
    public static OknoUprav Vytvor(EditorVM vm)
    {
        OknoUprav okno = vm switch
        {
            PrijezdVM => new PrijezdView(),
            OdjezdVM => new OdjezdView(),
            NastaveniVM => new NastaveniView(),
            _ => throw new ArgumentException("Neznámý formulář.")
        };
        okno.DataContext = vm;
        vm.Zavrit += okno.Close;
        return okno;
    }

    public static void Zobraz(EditorVM vm)
    {
        var dialog = Vytvor(vm);
        dialog.Owner = Application.Current.MainWindow;
        dialog.ShowDialog();
    }
}

public class OknoUprav : Window
{
    protected override void OnClosing(CancelEventArgs e)
    {
        if (DataContext is EditorVM vm && !Globals.PovolitZavreni(vm)) e.Cancel = true;
        base.OnClosing(e);
    }
}
