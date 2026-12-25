using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace DataEntity.Migrations;

// Kontroly přes více řádků a tabulek. Jednoduchá omezení jsou v ParkovisteContext.
[DbContext(typeof(ParkovisteContext))]
[Migration("20261225235959_Kontroly")]
public class Kontroly : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            CREATE TRIGGER dbo.TR_Parkovani ON dbo.PARKOVANI
            AFTER INSERT, UPDATE, DELETE AS
            BEGIN
                SET NOCOUNT ON;
                IF EXISTS (
                    SELECT 1 FROM deleted d
                    LEFT JOIN inserted i ON d.id_parkovani=i.id_parkovani
                    WHERE i.id_parkovani IS NULL OR d.cas_odjezdu IS NOT NULL
                       OR d.id_vozidla<>i.id_vozidla OR d.id_typu_mista<>i.id_typu_mista
                       OR d.cas_prijezdu<>i.cas_prijezdu)
                    THROW 51001, N'Záznam nelze smazat ani zpětně měnit. Lze jen ukončit probíhající pobyt.', 1;

                IF EXISTS (
                    SELECT 1 FROM inserted i
                    JOIN dbo.VOZIDLO v WITH (HOLDLOCK) ON v.id_vozidla=i.id_vozidla
                    WHERE (v.typ_vozidla=1 AND i.id_typu_mista=3)
                       OR (v.typ_vozidla=2 AND i.id_typu_mista<>3))
                    THROW 51002, N'Kategorie místa neodpovídá typu vozidla.', 1;

                IF EXISTS (
                    SELECT 1 FROM inserted i
                    JOIN dbo.PARKOVANI p WITH (UPDLOCK,HOLDLOCK)
                      ON p.id_vozidla=i.id_vozidla AND p.id_parkovani<>i.id_parkovani
                    WHERE (p.cas_odjezdu IS NULL OR p.cas_odjezdu>i.cas_prijezdu)
                      AND (i.cas_odjezdu IS NULL OR i.cas_odjezdu>p.cas_prijezdu))
                    THROW 51003, N'Vozidlo má v tomto čase jiné parkování.', 1;

                IF EXISTS (
                    SELECT 1 FROM dbo.TYP_MISTA t WITH (UPDLOCK,HOLDLOCK)
                    WHERE t.id_typu_mista IN (SELECT id_typu_mista FROM inserted)
                      AND t.pocet_mist < (SELECT COUNT(*) FROM dbo.PARKOVANI p WITH (UPDLOCK,HOLDLOCK)
                        WHERE p.id_typu_mista=t.id_typu_mista AND p.cas_odjezdu IS NULL))
                    THROW 51004, N'V této kategorii už není volné místo.', 1;
            END
            """);

        migrationBuilder.Sql("""
            CREATE TRIGGER dbo.TR_TypMista ON dbo.TYP_MISTA
            AFTER UPDATE, DELETE AS
            BEGIN
                SET NOCOUNT ON;
                IF EXISTS (SELECT id_typu_mista FROM deleted EXCEPT SELECT id_typu_mista FROM inserted)
                    THROW 51005, N'Předdefinovanou kategorii nelze smazat.', 1;
                IF EXISTS (
                    SELECT 1 FROM inserted i JOIN deleted d ON d.id_typu_mista=i.id_typu_mista
                    CROSS APPLY (SELECT COUNT(*) AS obsazeno FROM dbo.PARKOVANI p WITH (UPDLOCK,HOLDLOCK)
                        WHERE p.id_typu_mista=i.id_typu_mista AND p.cas_odjezdu IS NULL) stav
                    WHERE i.pocet_mist<stav.obsazeno OR
                          (i.hodinova_sazba<>d.hodinova_sazba AND stav.obsazeno>0))
                    THROW 51006, N'Kapacita nesmí klesnout pod obsazenost. Sazbu měňte jen u prázdné kategorie.', 1;
            END
            """);

        migrationBuilder.Sql("""
            CREATE TRIGGER dbo.TR_Vozidlo ON dbo.VOZIDLO
            AFTER UPDATE AS
            BEGIN
                SET NOCOUNT ON;
                IF EXISTS (
                    SELECT 1 FROM inserted i JOIN deleted d ON d.id_vozidla=i.id_vozidla
                    JOIN dbo.PARKOVANI p ON p.id_vozidla=i.id_vozidla
                    WHERE i.typ_vozidla<>d.typ_vozidla OR i.spz<>d.spz)
                    THROW 51007, N'Vozidlu s evidovaným pobytem nelze měnit SPZ ani typ.', 1;
            END
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("DROP TRIGGER dbo.TR_Vozidlo");
        migrationBuilder.Sql("DROP TRIGGER dbo.TR_TypMista");
        migrationBuilder.Sql("DROP TRIGGER dbo.TR_Parkovani");
    }
}
