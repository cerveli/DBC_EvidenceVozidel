using DataEntity;
using Microsoft.EntityFrameworkCore;
using PropertyChanged;
using System.Collections.ObjectModel;
using System.ComponentModel.DataAnnotations;

namespace Parkoviste;

[AddINotifyPropertyChangedInterface]
public class PrijezdVM : EditorVM
{
    private readonly Dictionary<string, Vozidlo> vozidla;
    private readonly string puvodniCas = DateTime.Now.ToString(Globals.FormatCasu);
    private DruhVozidla druh = DruhVozidla.Osobni;
    [AlsoNotifyFor(nameof(Druh), nameof(NovyTyp), nameof(Info), nameof(Chyba))]
    public string Spz { get; set; } = "";
    public string Prijezd { get; set; }
    public DruhVozidla[] Druhy { get; } = Enum.GetValues<DruhVozidla>();
    public ObservableCollection<Obsazenost> Kategorie { get; }
    public Obsazenost? Misto { get; set; }

    public PrijezdVM()
    {
        Prijezd = puvodniCas;
        vozidla = Globals.context.Vozidla.AsNoTracking().ToDictionary(v => v.Spz);
        Kategorie = new(Globals.context.TypyMist.AsNoTracking().OrderBy(t => t.TypMistaId)
            .Select(t => new Obsazenost(t.TypMistaId, t.NazevTypu, t.PocetMist,
                t.Pobyty.Count(x => x.CasOdjezdu == null), t.HodinovaSazba)).ToList());
        Misto = Kategorie.First(t => t.Id == TypMista.Bezne);
    }

    private Vozidlo? Zname => vozidla.GetValueOrDefault(Pravidla.Normalizuj(Spz));
    public bool NovyTyp => Zname == null;
    public string Info => Spz.Length == 0 ? "" : NovyTyp ? "Nové vozidlo" : "Vozidlo je v evidenci";
    public DruhVozidla Druh
    {
        get => Zname?.TypVozidla ?? druh;
        set => druh = value;
    }

    private void OnSpzChanged() => NastavKategorii();
    private void OnDruhChanged() => NastavKategorii();

    private void NastavKategorii()
    {
        if (Misto == null || !Pravidla.Povoleno(Druh, Misto.Id))
            Misto = Kategorie.First(t => Pravidla.Povoleno(Druh, t.Id));
    }

    public string Dostupnost => Misto == null ? "" :
        $"Volná místa před příjezdem: {Misto.Volno} z {Misto.Kapacita}    •    Sazba {Misto.Sazba:N2} Kč/h";
    public override bool Zmeneno => Spz.Length != 0 || Prijezd != puvodniCas ||
        Druh != DruhVozidla.Osobni || Misto?.Id != TypMista.Bezne;

    public override string Chyba
    {
        get
        {
            if (string.IsNullOrWhiteSpace(Spz)) return "Zadejte registrační značku.";
            var v = new Vozidlo { Spz = Pravidla.Normalizuj(Spz), TypVozidla = Druh };
            var errors = new List<ValidationResult>();
            if (!Validator.TryValidateObject(v, new ValidationContext(v), errors, true))
                return errors[0].ErrorMessage ?? "Zkontrolujte SPZ.";
            if (Misto == null || !Pravidla.Povoleno(Druh, Misto.Id)) return "Zvolte odpovídající kategorii místa.";
            if (Misto.Volno < 1) return "V této kategorii není volné místo.";
            if (!Globals.Cas(Prijezd, out var cas) || cas == default) return "Zadejte čas ve tvaru dd.MM.rrrr HH:mm:ss.";
            if (cas > DateTime.Now) return "Příjezd nesmí být v budoucnosti.";
            return "";
        }
    }

    protected override void PripravZmeny()
    {
        var db = Globals.context;
        string spz = Pravidla.Normalizuj(Spz);
        Globals.Cas(Prijezd, out var cas);
        var vozidlo = db.Vozidla.SingleOrDefault(x => x.Spz == spz);
        if (vozidlo != null)
        {
            if (vozidlo.TypVozidla != Druh)
                throw new ValidationException("Typ vozidla se změnil. Otevřete příjezd znovu.");
            if (db.Parkovani.Any(p => p.VozidloId == vozidlo.VozidloId && p.CasOdjezdu == null))
                throw new ValidationException("Vozidlo už parkuje.");
        }
        else vozidlo = new Vozidlo { Spz = spz, TypVozidla = Druh };
        db.Parkovani.Add(new Parkovani { Vozidlo = vozidlo, TypMistaId = Misto!.Id, CasPrijezdu = cas });
    }
}
