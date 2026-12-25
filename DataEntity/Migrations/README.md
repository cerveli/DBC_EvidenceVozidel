# Migrace databáze

1. Vychozi vytvoří tři tabulky, indexy, omezení a výchozí kategorie míst. Soubory s příponou Designer.cs a ModelSnapshot.cs vygeneroval nástroj dotnet-ef.
2. Kontroly doplní databázové triggery pro kapacitu, návaznost časů, typ vozidla a ochranu historie.

Aplikace při spuštění použije Database.Migrate(). Ručně lze ve Visual Studiu spustit příkaz Update-Database -Project DataEntity -StartupProject DataEntity.
