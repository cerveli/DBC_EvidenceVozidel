using System.ComponentModel;
using System.Windows.Input;

namespace Parkoviste;

public abstract class BaseVM
{
    protected BaseVM()
    {
        // Přepočítá povolené příkazy i po změně dat bez stisknutí klávesy.
        if (this is INotifyPropertyChanged zdroj)
            zdroj.PropertyChanged += (_, _) => CommandManager.InvalidateRequerySuggested();
    }

    protected static void Proved(Action akce)
    {
        try { akce(); }
        catch (Exception ex) { Globals.Upozorni(Globals.PopisChyby(ex)); }
    }
}

public abstract class EditorVM : BaseVM
{
    public abstract string Chyba { get; }
    public abstract bool Zmeneno { get; }
    public bool Ulozeno { get; private set; }
    public event Action? Zavrit;
    public RelayCommand UlozitCommand { get; }
    public RelayCommand ZrusitCommand { get; }

    protected EditorVM()
    {
        UlozitCommand = new RelayCommand(() =>
        {
            if (Uloz()) Zavrit?.Invoke();
        }, () => Zmeneno && Chyba.Length == 0);
        ZrusitCommand = new RelayCommand(() => Zavrit?.Invoke());
    }

    public bool Uloz()
    {
        if (Ulozeno) return true;
        if (Chyba.Length > 0) { Globals.Upozorni(Chyba); return false; }
        Ulozeno = Globals.UlozitData(PripravZmeny);
        return Ulozeno;
    }

    protected abstract void PripravZmeny();
}
