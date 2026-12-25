using DataEntity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Windows;

namespace Parkoviste;

public static class Globals
{
    public static ParkovisteContext context { get; private set; } = null!;
    public static bool Ukazka { get; private set; }
    public const string FormatCasu = "dd.MM.yyyy HH:mm:ss";

    public static bool Cas(string s, out DateTime cas) =>
        DateTime.TryParseExact(s.Trim(), [FormatCasu, "dd.MM.yyyy HH:mm", "d.M.yyyy H:mm", "d.M.yyyy H:mm:ss"],
            CultureInfo.InvariantCulture, DateTimeStyles.AllowWhiteSpaces, out cas);

    public static void Spustit(ParkovisteContext db)
    {
        context = db;
        context.Database.Migrate();
        Ukazka = context.Database.GetDbConnection().Database == ParkovisteContext.UkazkovaDb;
        if (Ukazka) UkazkovaData.Doplnit(db);
    }

    public static string PopisChyby(Exception ex)
    {
        if (ex is ValidationException) return ex.Message;
        if (ex is DbUpdateConcurrencyException)
            return "Jiná obsluha mezitím záznam změnila. Zavřete formulář a obnovte přehled.";
        if (ex.GetBaseException() is SqlException sql)
        {
            foreach (SqlError chyba in sql.Errors)
                if (chyba.Number is >= 51001 and <= 51007) return chyba.Message;
            return sql.Number switch
            {
                2601 or 2627 => "SPZ už existuje nebo vozidlo právě parkuje. Obnovte přehled.",
                1205 => "Souběžná změna dat. Obnovte přehled a zkuste akci znovu.",
                547 => "Záznam porušuje vazbu nebo omezení databáze. Zkontrolujte zadané hodnoty.",
                _ => $"Chyba SQL Serveru ({sql.Number}). Ověřte instalaci LocalDB a dostupnost databáze."
            };
        }
        return ex.GetBaseException().Message;
    }

    public static Action<string> Upozorni { get; set; } = text =>
        MessageBox.Show(text, "Evidence vozidel", MessageBoxButton.OK, MessageBoxImage.Warning);

    // Přehledy čteme bez sledování. Až při potvrzení přeneseme hodnoty formuláře do kontextu.
    public static bool UlozitData(Action priprav)
    {
        try
        {
            priprav();
            if (context.SaveChanges() == 0)
                throw new ValidationException("Žádná změna se neuložila. Zkontrolujte zadané údaje.");
            context.ChangeTracker.Clear();
            return true;
        }
        catch (Exception ex)
        {
            Vratit();
            Upozorni(PopisChyby(ex));
            return false;
        }
    }

    public static void Vratit()
    {
        foreach (var e in context.ChangeTracker.Entries().ToList())
        {
            if (e.State == EntityState.Added) e.State = EntityState.Detached;
            else if (e.State is EntityState.Deleted or EntityState.Modified)
            {
                e.CurrentValues.SetValues(e.OriginalValues);
                e.State = EntityState.Unchanged;
            }
        }
        context.ChangeTracker.Clear();
    }

    public static bool PovolitZavreni(EditorVM vm)
    {
        if (vm.Ulozeno || !vm.Zmeneno) return true;
        var volba = MessageBox.Show("Chcete uložit rozpracované změny?\nAno – uložit, Ne – zahodit, Storno – pokračovat v úpravách.",
            "Neuložené změny", MessageBoxButton.YesNoCancel, MessageBoxImage.Question, MessageBoxResult.Cancel);
        if (volba == MessageBoxResult.Cancel) return false;
        if (volba == MessageBoxResult.Yes) return vm.Uloz();
        Vratit();
        return true;
    }
}
