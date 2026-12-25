# DBC_EvidenceVozidel
Semestrální projekt na předmět DBC

**Evidence vozidel na parkovišti**  
Jaroslav Sochor a Eliška Červinková, FST ZČU, akademický rok 2026/2027

[Analýza projektu (PDF)](DBC_Analyza_Evidence_vozidel.pdf) · [Word](DBC_Analyza_Evidence_vozidel.docx) · [Kontrola sestavení a testy](https://github.com/cerveli/DBC_EvidenceVozidel/actions/workflows/kontrola.yml)

## Spuštění ve Visual Studiu

1. Na Windows použijte Visual Studio 2022 od verze 17.12 nebo novější podporující .NET 9. V instalátoru vyberte vývoj desktopových aplikací v .NET a komponentu SQL Server Express LocalDB. Ověřte instalaci .NET 9 SDK příkazem `dotnet --list-sdks`.
2. Stáhněte celý repozitář přes **Code → Download ZIP** a rozbalte ho. Můžete jej také klonovat ve Visual Studiu.
3. Otevřete [Parkoviste.sln](Parkoviste.sln). Po obnovení balíčků NuGet nastavte **Parkoviste** jako spouštěný projekt.
4. Vedle zelené šipky vyberte **Parkoviste** pro běžný provoz nebo **Ukázka z analýzy** pro předvedení a stiskněte F5. Migrace se provedou při spuštění. První start může trvat déle.

## Bez Visual Studia

V posledním úspěšném běhu **Actions → Kontrola parkoviště** stáhněte archiv **Parkoviste-Windows-x64** a rozbalte celý obsah do jedné složky. Spusťte `Parkoviste.exe`. Sestavení obsahuje běhové prostředí .NET, vyžaduje místní [SQL Server Express LocalDB](https://learn.microsoft.com/cs-cz/sql/database-engine/configure-windows/sql-server-express-localdb). Pro ukázku spusťte ve složce aplikace `.\Parkoviste.exe --ukazka`.

Při potížích s připojením ověřte v terminálu `sqllocaldb info` a `sqllocaldb start MSSQLLocalDB`. Připojení používá účet Windows a instanci `(localdb)\MSSQLLocalDB`.

## Jak si aplikaci vyzkoušet

- Běžná databáze **DBC_EvidenceVozidel** začíná bez vozidel. V nastavení zkontrolujte kapacity a ceny. Sazbu lze měnit jen u prázdné kategorie.
- Databáze **DBC_EvidenceVozidel_Ukazka** se při prvním spuštění naplní daty z analýzy. Pozdější spuštění zachovají vaše změny.
- V nové ukázce je volných 22 z 25 míst. Zvolte **Nový příjezd**, zadejte `4P6 8023`, vyberte **ZTP** a čas `14.12.2026 09:05`. Po uložení zbývají dvě volná místa ZTP.
- Vyberte `1P23456`, klikněte na **Odjezd a úhrada** a zadejte `14.12.2026 09:35`. Od 8:10 uplynulo 85 minut. Dvě započaté hodiny po 30 Kč stojí 60 Kč. Zaškrtněte **Zaplaceno** a potvrďte odjezd.
- Zaškrtnutím **Včetně ukončených** zkontrolujte historii. Tlačítko **Obnovit** načte změny od jiné obsluhy. Uzavřené pobyty se zpětně neupravují.

## Struktura

| Část | Účel |
| --- | --- |
| [DataEntity](DataEntity) | Entity, validace, kontext EF Core 9, migrace SQL Serveru a ukázková data |
| [Parkoviste](Parkoviste) | WPF, MVVM, příkazy, filtry, společné ukládání a vracení změn |
| [Dotazy.sql](Dotazy.sql) | Zaparkovaná vozidla a obsazenost každé kategorie, včetně prázdných |
| [Testy](Testy) | Testovací program pro skutečnou LocalDB a vykreslení WPF oken |

## Ověření z kořenové složky řešení

```powershell
dotnet build Parkoviste.sln -c Release -warnaserror
dotnet run --project Testy -c Release --no-build
```

Testy pracují s novou databází s náhodným názvem začínajícím na `DBC_Test_`. Po dokončení ji odstraní. Nezasahují do provozní ani ukázkové databáze.

Aplikace eviduje kategorii místa, nikoli číslo stání. SPZ se ukládají velkými písmeny bez mezer a spojovníků. Oprávnění ZTP a přijetí platby kontroluje obsluha. Aplikace nepřijímá platby a neukládá čísla karet. Při změně času odjezdu je nutné úhradu znovu potvrdit.

Při přípravě návrhu, implementaci v C# a tvorbě testů byl použit ChatGPT (Codex).
