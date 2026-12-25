using System.Globalization;

namespace DataEntity;

public static class Pravidla
{
    public static string Normalizuj(string spz) =>
        spz.ToUpperInvariant().Replace(" ", "").Replace("-", "").Trim();

    public static bool Povoleno(DruhVozidla vozidlo, int kategorie) => vozidlo switch
    {
        DruhVozidla.Osobni => kategorie is TypMista.Bezne or TypMista.Ztp,
        DruhVozidla.Autobus => kategorie == TypMista.Autobus,
        _ => false
    };

    public static int Hodiny(DateTime prijezd, DateTime odjezd)
    {
        if (odjezd <= prijezd) throw new ArgumentException("Odjezd musí následovat po příjezdu.");
        // Přesně 60 minut = 1 hodina. První tik navíc už patří do další hodiny.
        return (int)(((odjezd - prijezd).Ticks - 1) / TimeSpan.TicksPerHour + 1);
    }

    public static decimal Cena(DateTime prijezd, DateTime odjezd, decimal sazba)
    {
        if (sazba <= 0) throw new ArgumentOutOfRangeException(nameof(sazba));
        return Hodiny(prijezd, odjezd) * sazba;
    }

    public static bool ZkusSazbu(string text, out decimal sazba)
    {
        string cislo = text.Trim().Replace(',', '.');
        return decimal.TryParse(cislo, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out sazba)
            && sazba is > 0 and <= 99999999.99m
            && (!cislo.Contains('.') || cislo.Split('.')[1].Length is 1 or 2);
    }
}
