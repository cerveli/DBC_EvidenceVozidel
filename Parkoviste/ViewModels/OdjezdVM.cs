using DataEntity;
using Microsoft.EntityFrameworkCore;
using PropertyChanged;
using System.ComponentModel.DataAnnotations;

namespace Parkoviste;

[AddINotifyPropertyChangedInterface]
public class OdjezdVM : EditorVM
{
    private readonly Parkovani pobyt;
    private readonly string puvodniCas = DateTime.Now.ToString(Globals.FormatCasu);
    public string Spz { get; }
    public string Kategorie { get; }
    public decimal Sazba { get; }
    public DateTime Prijezd => pobyt.CasPrijezdu;
    public string Odjezd { get; set; }
    public bool Zaplaceno { get; set; }
    public override bool Zmeneno => Odjezd != puvodniCas || Zaplaceno;

    public OdjezdVM(int id)
    {
        pobyt = Globals.context.Parkovani.AsNoTracking().Include(p => p.Vozidlo).Include(p => p.TypMista)
            .SingleOrDefault(p => p.ParkovaniId == id && p.CasOdjezdu == null)
            ?? throw new ValidationException("Pobyt už skončil. Obnovte seznam vozidel.");
        Spz = pobyt.Vozidlo.Spz;
        Kategorie = pobyt.TypMista.NazevTypu;
        Sazba = pobyt.TypMista.HodinovaSazba;
        Odjezd = puvodniCas;
    }

    private void OnOdjezdChanged() => Zaplaceno = false;

    public string ChybaCasu
    {
        get
        {
            if (!Globals.Cas(Odjezd, out var doKdy)) return "Zadejte čas ve tvaru dd.MM.rrrr HH:mm:ss.";
            if (doKdy <= Prijezd) return "Odjezd musí následovat po příjezdu.";
            if (doKdy > DateTime.Now) return "Odjezd nesmí být v budoucnosti.";
            return "";
        }
    }

    public override string Chyba => ChybaCasu.Length > 0 ? ChybaCasu :
        Zaplaceno ? "" : "Po přijetí platby potvrďte úhradu.";
    public string Doba
    {
        get
        {
            if (!Globals.Cas(Odjezd, out var doKdy) || ChybaCasu.Length != 0) return "—";
            var doba = doKdy - Prijezd;
            return $"{(int)doba.TotalHours} h {doba.Minutes} min {doba.Seconds} s";
        }
    }
    public string Vypocet => Globals.Cas(Odjezd, out var cas) && ChybaCasu.Length == 0
        ? $"{Pravidla.Hodiny(Prijezd, cas)} × {Sazba:N2} Kč" : "—";
    public string Castka => Globals.Cas(Odjezd, out var cas) && ChybaCasu.Length == 0
        ? $"{Pravidla.Cena(Prijezd, cas, Sazba):N2} Kč" : "—";

    protected override void PripravZmeny()
    {
        Globals.Cas(Odjezd, out var doKdy);
        // Připojíme pouze jeden řádek s původní verzí, bez změny vozidla a kategorie.
        var data = new Parkovani { ParkovaniId = pobyt.ParkovaniId, RowVersion = pobyt.RowVersion,
            CasPrijezdu = Prijezd, VozidloId = pobyt.VozidloId, TypMistaId = pobyt.TypMistaId };
        Globals.context.Entry(data).State = EntityState.Unchanged;
        data.CasOdjezdu = doKdy;
        data.Zaplaceno = Zaplaceno;
    }
}
