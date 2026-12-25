using Microsoft.EntityFrameworkCore;

namespace DataEntity;

public static class UkazkovaData
{
    public static void Doplnit(ParkovisteContext db)
    {
        if (db.Database.GetDbConnection().Database != ParkovisteContext.UkazkovaDb)
            throw new InvalidOperationException("Ukázku lze načíst jen do ukázkové databáze.");
        if (db.Vozidla.Any()) return;

        var v1 = new Vozidlo { Spz = "1P23456", TypVozidla = DruhVozidla.Osobni };
        var v2 = new Vozidlo { Spz = "2P46810", TypVozidla = DruhVozidla.Osobni };
        var v3 = new Vozidlo { Spz = "3P57901", TypVozidla = DruhVozidla.Autobus };
        var v4 = new Vozidlo { Spz = "4P68023", TypVozidla = DruhVozidla.Osobni };
        db.Vozidla.AddRange(v1, v2, v3, v4);
        db.Parkovani.AddRange(
            new Parkovani { Vozidlo = v1, TypMistaId = 1, CasPrijezdu = new(2026, 12, 13, 14, 0, 0),
                CasOdjezdu = new(2026, 12, 13, 15, 10, 0), Zaplaceno = true },
            new Parkovani { Vozidlo = v1, TypMistaId = 1, CasPrijezdu = new(2026, 12, 14, 8, 10, 0) },
            new Parkovani { Vozidlo = v2, TypMistaId = 1, CasPrijezdu = new(2026, 12, 14, 8, 25, 0) },
            new Parkovani { Vozidlo = v3, TypMistaId = 3, CasPrijezdu = new(2026, 12, 14, 8, 40, 0) });
        db.SaveChanges();
        db.ChangeTracker.Clear();
    }
}
