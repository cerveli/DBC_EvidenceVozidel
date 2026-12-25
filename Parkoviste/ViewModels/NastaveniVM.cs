using DataEntity;
using Microsoft.EntityFrameworkCore;
using PropertyChanged;
using System.Collections.ObjectModel;
using System.Globalization;

namespace Parkoviste;

[AddINotifyPropertyChangedInterface]
public class RadekNastaveni : BaseVM
{
    private readonly TypMista puvodni;
    public string Nazev => puvodni.NazevTypu;
    public int Obsazeno { get; }
    public bool LzeMenitSazbu => Obsazeno == 0;
    public string Kapacita { get; set; }
    public string Sazba { get; set; }

    public RadekNastaveni(TypMista typ, int obsazeno)
    {
        puvodni = typ;
        Obsazeno = obsazeno;
        Kapacita = typ.PocetMist.ToString();
        Sazba = typ.HodinovaSazba.ToString("F2", CultureInfo.GetCultureInfo("cs-CZ"));
    }

    public bool Zmeneno => !int.TryParse(Kapacita, out var mist) || mist != puvodni.PocetMist ||
        !Pravidla.ZkusSazbu(Sazba, out var sazba) || sazba != puvodni.HodinovaSazba;

    public string Chyba
    {
        get
        {
            if (!int.TryParse(Kapacita, out var n) || n < 1) return "Zadejte kladný celý počet míst.";
            if (n < Obsazeno) return $"Je obsazeno {Obsazeno} míst. Kapacitu nelze tolik snížit.";
            if (!Pravidla.ZkusSazbu(Sazba, out var sazba)) return "Zadejte kladnou sazbu s nejvýše dvěma desetinnými místy.";
            if (!LzeMenitSazbu && sazba != puvodni.HodinovaSazba) return "V obsazené kategorii nelze změnit cenu.";
            return "";
        }
    }

    public void Priprav()
    {
        if (!Zmeneno) return;
        Pravidla.ZkusSazbu(Sazba, out var sazba);
        var data = Globals.context.TypyMist.Single(t => t.TypMistaId == puvodni.TypMistaId);
        if (!data.RowVersion.SequenceEqual(puvodni.RowVersion))
            throw new DbUpdateConcurrencyException();
        data.PocetMist = int.Parse(Kapacita);
        data.HodinovaSazba = sazba;
    }
}

[AddINotifyPropertyChangedInterface]
public class NastaveniVM : EditorVM
{
    public ObservableCollection<RadekNastaveni> Radky { get; } = new();
    public override bool Zmeneno => Radky.Any(x => x.Zmeneno);
    public override string Chyba => Radky.Select(x => x.Chyba).FirstOrDefault(x => x.Length != 0) ?? "";

    public NastaveniVM()
    {
        var typy = Globals.context.TypyMist.AsNoTracking().OrderBy(t => t.TypMistaId)
            .Select(t => new { Typ = t, Pocet = t.Pobyty.Count(x => x.CasOdjezdu == null) }).ToList();
        foreach (var t in typy) Radky.Add(new RadekNastaveni(t.Typ, t.Pocet));
    }

    protected override void PripravZmeny()
    {
        foreach (var radek in Radky) radek.Priprav();
    }
}
