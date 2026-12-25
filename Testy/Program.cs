using DataEntity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Parkoviste;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Threading;

namespace Testy;

// Použijeme zdroje App.xaml. Běžný start WPF by při prvním průchodu dispatcherem
// otevřel také provozní databázi a druhé hlavní okno.
internal sealed class TestovaciAplikace : App
{
    protected override void OnStartup(StartupEventArgs e) { }
    protected override void OnExit(ExitEventArgs e) { }
}

internal static class Program
{
    private static int hotovo;

    [STAThread]
    public static void Main()
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("cs-CZ");
        var app = new TestovaciAplikace { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        app.InitializeComponent();
        Globals.Upozorni = text => throw new InvalidOperationException(text);
        PravidlaCeny();
        string jmeno = "DBC_Test_" + Guid.NewGuid().ToString("N");
        using var db = new ParkovisteContext(jmeno);
        try
        {
            Globals.Spustit(db);
            Over(!db.Database.HasPendingModelChanges(), "Shoda migrace s modelem");
            Over(db.Database.GetAppliedMigrations().Count() == 2, "Obě migrace");
            Over(db.TypyMist.Count() == 3 && !db.Vozidla.Any(), "Prázdná databáze se třemi kategoriemi");
            Databaze(db);
            Okna(db);
            Console.WriteLine($"Celkem prošlo {hotovo} kontrol.");
        }
        finally
        {
            if (db.Database.GetDbConnection().Database == jmeno) db.Database.EnsureDeleted();
            app.Shutdown();
        }
    }

    private static void Over(bool plati, string co)
    {
        if (!plati) throw new InvalidOperationException("Neprošlo: " + co);
        Console.WriteLine($"OK {++hotovo}: {co}");
    }

    private static void PravidlaCeny()
    {
        DateTime a = new(2025, 1, 1, 8, 10, 0);
        Over(Pravidla.Cena(a, a.AddMinutes(85), 30) == 60, "Příklad z analýzy");
        Over(Pravidla.Cena(a, a.AddHours(1), 30) == 30, "Přesně jedna hodina");
        Over(Pravidla.Cena(a, a.AddHours(1).AddTicks(1), 30) == 60, "První okamžik další hodiny");
        Over(Pravidla.ZkusSazbu("16,50", out var x) && x == 16.50m && !Pravidla.ZkusSazbu("0", out _)
            && !Pravidla.ZkusSazbu("1.234", out _), "Česká desetinná čárka a neplatné ceny");
        Over(Pravidla.Normalizuj(" 1p2-3456 ") == "1P23456", "Sjednocení SPZ");
    }

    private static void Odmitni(ParkovisteContext db, string sql, int cislo, string co)
    {
        try { db.Database.ExecuteSqlRaw(sql); }
        catch (SqlException ex) when (ex.Errors.Cast<SqlError>().Any(e => e.Number == cislo))
        {
            Over(true, co);
            return;
        }
        throw new InvalidOperationException("Databáze přijala neplatná data: " + co);
    }

    private static void Databaze(ParkovisteContext db)
    {
        db.Database.ExecuteSqlRaw("INSERT INTO VOZIDLO(spz,typ_vozidla) VALUES ('AA111',1),('BB222',1),('BUS33',2)");
        Odmitni(db, "INSERT INTO VOZIDLO(spz,typ_vozidla) VALUES ('AA111',1)", 2601, "Jedinečná SPZ");
        const string vloz = "INSERT INTO PARKOVANI(id_vozidla,id_typu_mista,cas_prijezdu) SELECT id_vozidla,";
        db.Database.ExecuteSqlRaw("UPDATE TYP_MISTA SET pocet_mist=1 WHERE id_typu_mista=1");
        db.Database.ExecuteSqlRaw(vloz + "1,'20250101' FROM VOZIDLO WHERE spz='AA111'");
        Odmitni(db, vloz + "2,'20250102' FROM VOZIDLO WHERE spz='AA111'", 2601, "Druhý otevřený pobyt");
        Odmitni(db, vloz + "1,'20250102' FROM VOZIDLO WHERE spz='BB222'", 51004, "Plná kategorie");
        Odmitni(db, vloz + "2,'20250102' FROM VOZIDLO WHERE spz='BUS33'", 51002, "Autobus na místě ZTP");
        Odmitni(db, "UPDATE PARKOVANI SET cas_odjezdu='20250102'", 547, "Odjezd bez zaplacení");
        Odmitni(db, "UPDATE PARKOVANI SET cas_odjezdu=cas_prijezdu,zaplaceno=1", 547, "Nulová délka pobytu");
        Odmitni(db, "UPDATE TYP_MISTA SET hodinova_sazba=42 WHERE id_typu_mista=1", 51006, "Změna sazby za provozu");
        Odmitni(db, "DELETE FROM VOZIDLO WHERE spz='AA111'", 547, "Ochrana navázaného vozidla");
        db.Database.ExecuteSqlRaw("UPDATE TYP_MISTA SET pocet_mist=20 WHERE id_typu_mista=1");
        db.Database.ExecuteSqlRaw(vloz + "1,'20250101' FROM VOZIDLO WHERE spz='BB222'");
        Odmitni(db, "UPDATE TYP_MISTA SET pocet_mist=1 WHERE id_typu_mista=1", 51006, "Kapacita pod obsazeností");
        db.Database.ExecuteSqlRaw("UPDATE PARKOVANI SET cas_odjezdu='20250102', zaplaceno=1");
        Odmitni(db, "DELETE FROM PARKOVANI", 51001, "Historii nelze smazat");
        Odmitni(db, vloz + "1,'20250101' FROM VOZIDLO WHERE spz='AA111'", 51003, "Časový překryv");
        var t = db.TypyMist.Single(p => p.TypMistaId == 1);
        t.PocetMist = 10;
        db.Vozidla.Add(new Vozidlo { Spz = "XX111", TypVozidla = DruhVozidla.Osobni });
        Globals.Vratit();
        Over(t.PocetMist == 20 && !db.ChangeTracker.HasChanges() && !db.Vozidla.Any(v => v.Spz == "XX111"),
            "Vrácení změn a odpojení nových řádků");
        if (File.Exists("Dotazy.sql"))
        {
            db.Database.OpenConnection();
            using var cmd = db.Database.GetDbConnection().CreateCommand();
            cmd.CommandText = File.ReadAllText("Dotazy.sql");
            using var reader = cmd.ExecuteReader();
            Over(!reader.Read() && reader.NextResult() && reader.Read() && reader.GetInt32(2) == 0,
                "Oba dotazy a prázdná kategorie");
        }
    }

    private static void Vykresli(Window okno)
    {
        okno.Show();
        okno.UpdateLayout();
        okno.Dispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);
    }

    private static void Nahled(Window okno, string jmeno)
    {
        if (Environment.GetEnvironmentVariable("GITHUB_ACTIONS") != "true") return;
        okno.Dispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);
        okno.UpdateLayout();
        var plocha = (FrameworkElement)okno.Content;
        var obraz = new System.Windows.Media.Imaging.RenderTargetBitmap((int)plocha.ActualWidth,
            (int)plocha.ActualHeight, 96, 96, System.Windows.Media.PixelFormats.Pbgra32);
        obraz.Render(plocha);
        var png = new System.Windows.Media.Imaging.PngBitmapEncoder();
        png.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(obraz));
        Directory.CreateDirectory("nahledy");
        using var soubor = File.Create($"nahledy/{jmeno}.png");
        png.Save(soubor);
    }

    private static void Okna(ParkovisteContext db)
    {
        var zdroj = PresentationTraceSources.DataBindingSource;
        zdroj.Switch.Level = SourceLevels.Error;
        using var log = new StringWriter();
        using var listener = new TextWriterTraceListener(log);
        zdroj.Listeners.Add(listener);
        var okno = new HlavniView();
        Vykresli(okno);
        Over(ReferenceEquals(Globals.context, db) && db.Database.GetDbConnection().Database.StartsWith("DBC_Test_"),
            "Po otevření oken zůstává aktivní testovací databáze");
        var vm = (HlavniVM)okno.DataContext;
        Over(vm.Pobyty.Count == 0 && vm.Mista.Sum(x => x.Volno) == 25, "Prázdný přehled");
        var n = new NastaveniVM();
        var nw = Dialogy.Vytvor(n);
        Vykresli(nw);
        n.Radky[0].Kapacita = "-5";
        Over(!n.UlozitCommand.CanExecute(null), "Neplatná kapacita");
        n.Radky[0].Kapacita = "21";
        n.Radky[1].Sazba = "17,50";
        foreach (var r in n.Radky)
            Console.WriteLine($"{r.Nazev}: {r.Kapacita} míst, sazba {r.Sazba}, změna {r.Zmeneno}, chyba {r.Chyba}");
        db.SavingChanges += (_, _) =>
        {
            if (!ReferenceEquals(db, Globals.context) || !db.Database.GetDbConnection().Database.StartsWith("DBC_Test_"))
                throw new InvalidOperationException("Neplatný kontext pro testy.");
        };
        db.SavedChanges += (_, e) => Console.WriteLine($"Zapsáno řádků: {e.EntitiesSavedCount}");
        Over(n.UlozitCommand.CanExecute(null), "Po opravě vstupů je ukládání povoleno. " + n.Chyba);
        Nahled(nw, "Nastaveni");
        Over(n.Zmeneno && n.Radky[0].Kapacita == "21", "Hodnota v editoru před potvrzením");
        n.UlozitCommand.Execute(null);
        Over(n.Ulozeno, "Formulář potvrdil uložení");
        foreach (var r in db.TypyMist.AsNoTracking().ToList())
            Console.WriteLine($"SQL {r.NazevTypu}: {r.PocetMist} míst, sazba {r.HodinovaSazba}");
        Over(db.TypyMist.AsNoTracking().Single(t => t.TypMistaId == 1).PocetMist == 21, "Nová kapacita v databázi");
        Over(db.TypyMist.AsNoTracking().Single(t => t.TypMistaId == 2).HodinovaSazba == 17.50m, "Uložení nastavení");
        var p = new PrijezdVM();
        var pw = Dialogy.Vytvor(p);
        Vykresli(pw);
        Over(!p.UlozitCommand.CanExecute(null), "Prázdná SPZ blokuje příjezd");
        var oznameni = new List<string?>();
        ((INotifyPropertyChanged)(object)p).PropertyChanged += (_, e) => oznameni.Add(e.PropertyName);
        p.Spz = "bus 33";
        Over(!p.NovyTyp && p.Druh == DruhVozidla.Autobus && p.Misto?.Id == 3 && oznameni.Contains("Druh"),
            "Automatické doplnění autobusu a notifikace Fody");
        p.Spz = "1P2 3456";
        p.Druh = DruhVozidla.Osobni;
        p.Prijezd = "03.01.2025 08:10";
        Over(p.UlozitCommand.CanExecute(null), "Povolený příjezd. " + p.Chyba);
        Nahled(pw, "Prijezd");
        p.UlozitCommand.Execute(null);
        vm.Nacti();
        Over(p.Ulozeno && vm.Pobyty.Single().Spz == "1P23456", "Příjezd nového vozidla přes formulář");
        vm.Hledat = "neexistuje";
        Over(vm.Prehled.IsEmpty, "Filtr podle SPZ");
        vm.Hledat = "1p2";
        vm.Vybrany = vm.Pobyty.Single();
        Over(vm.OdjezdCommand.CanExecute(null), "Výběr aktivního pobytu");
        Nahled(okno, "Hlavni");
        var o = new OdjezdVM(vm.Vybrany.Id);
        var ow = Dialogy.Vytvor(o);
        Vykresli(ow);
        o.Odjezd = "03.01.2025 08:00";
        Over(!o.UlozitCommand.CanExecute(null), "Odjezd před příjezdem");
        o.Zaplaceno = true;
        o.Odjezd = "03.01.2025 09:35";
        Over(!o.Zaplaceno && !o.UlozitCommand.CanExecute(null), "Změna času ruší potvrzení úhrady");
        o.Zaplaceno = true;
        Over(o.UlozitCommand.CanExecute(null), "Povolený odjezd. " + o.Chyba);
        Nahled(ow, "Odjezd");
        o.UlozitCommand.Execute(null);
        vm.Nacti();
        Over(o.Ulozeno && vm.Pobyty.Count == 0 && vm.Mista.Sum(t => t.Volno) == 26, "Uvolnění místa po úhradě");
        vm.Historie = true;
        Over(vm.Pobyty.Count == 3 && vm.Pobyty.All(x => x.Zaplaceno), "Zobrazení historie plateb");
        var znovu = new PrijezdVM { Spz = "1p23456", Prijezd = "04.01.2025 08:00" };
        Over(znovu.Uloz() && db.Vozidla.Count() == 4, "Další pobyt stejného vozidla");
        okno.Close();
        listener.Flush();
        zdroj.Listeners.Remove(listener);
        Over(log.ToString().Length == 0, "WPF bez chyb vazeb " + log);
    }
}
