using DataEntity;
using Microsoft.EntityFrameworkCore;
using PropertyChanged;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Data;

namespace Parkoviste;

public record Obsazenost(int Id, string Kategorie, int Kapacita, int Obsazeno, decimal Sazba)
{
    public int Volno => Kapacita - Obsazeno;
}

public record Pobyt(int Id, string Spz, string Kategorie, DateTime Prijezd, DateTime? Odjezd, bool Zaplaceno)
{
    public string Uhrada => Zaplaceno ? "Zaplaceno" : "Nezaplaceno";
}

[AddINotifyPropertyChangedInterface]
public class HlavniVM : BaseVM
{
    public ObservableCollection<Obsazenost> Mista { get; } = new();
    public ObservableCollection<Pobyt> Pobyty { get; } = new();
    public ICollectionView Prehled { get; }
    public Pobyt? Vybrany { get; set; }
    public string Hledat { get; set; } = "";
    public bool Historie { get; set; }
    public string Souhrn { get; private set; } = "";
    public string Stav { get; private set; } = "";
    public string Rezim => Globals.Ukazka ? "Ukázková databáze" : "Provoz";
    public RelayCommand ObnovitCommand { get; }
    public RelayCommand PrijezdCommand { get; }
    public RelayCommand OdjezdCommand { get; }
    public RelayCommand NastaveniCommand { get; }

    public HlavniVM()
    {
        Prehled = CollectionViewSource.GetDefaultView(Pobyty);
        Prehled.Filter = x => x is Pobyt p && p.Spz.Contains(Pravidla.Normalizuj(Hledat), StringComparison.Ordinal);
        ObnovitCommand = new RelayCommand(() => Proved(Nacti));
        PrijezdCommand = new RelayCommand(() => Proved(() => Otevri(new PrijezdVM())), () => Mista.Any(x => x.Volno > 0));
        OdjezdCommand = new RelayCommand(() => Proved(() => Otevri(new OdjezdVM(Vybrany!.Id))),
            () => Vybrany is { Odjezd: null } && Prehled.Contains(Vybrany));
        NastaveniCommand = new RelayCommand(() => Proved(() => Otevri(new NastaveniVM())));
        Nacti();
    }

    private void Otevri(EditorVM editor)
    {
        Dialogy.Zobraz(editor);
        Nacti();
    }

    private void OnHledatChanged()
    {
        Vybrany = null;
        Prehled.Refresh();
    }

    private void OnHistorieChanged() => Proved(Nacti);

    public void Nacti()
    {
        var db = Globals.context;
        var mista = db.TypyMist.AsNoTracking().OrderBy(t => t.TypMistaId)
            .Select(t => new Obsazenost(t.TypMistaId, t.NazevTypu, t.PocetMist,
                t.Pobyty.Count(x => x.CasOdjezdu == null), t.HodinovaSazba)).ToList();
        var pobyty = db.Parkovani.AsNoTracking().Where(p => Historie || p.CasOdjezdu == null)
            .OrderBy(p => p.CasOdjezdu != null).ThenByDescending(p => p.CasOdjezdu).ThenBy(p => p.CasPrijezdu)
            .Select(p => new Pobyt(p.ParkovaniId, p.Vozidlo.Spz, p.TypMista.NazevTypu,
                p.CasPrijezdu, p.CasOdjezdu, p.Zaplaceno)).ToList();
        Vybrany = null;
        Mista.Clear();
        foreach (var m in mista) Mista.Add(m);
        using (Prehled.DeferRefresh())
        {
            Pobyty.Clear();
            foreach (var p in pobyty) Pobyty.Add(p);
        }
        Souhrn = $"Volno {mista.Sum(t => (long)t.Volno)} z {mista.Sum(t => (long)t.Kapacita)} míst";
        Stav = $"Aktualizováno {DateTime.Now:dd.MM.yyyy HH:mm:ss}";
    }
}
