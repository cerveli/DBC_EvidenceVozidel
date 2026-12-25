using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

namespace DataEntity;

public class ParkovisteContext : DbContext
{
    public const string ProvozniDb = "DBC_EvidenceVozidel";
    public const string UkazkovaDb = "DBC_EvidenceVozidel_Ukazka";
    private readonly string databaze;
    public ParkovisteContext() : this(ProvozniDb) { }
    public ParkovisteContext(string nazev) => databaze = nazev;

    public DbSet<Vozidlo> Vozidla => Set<Vozidlo>();
    public DbSet<TypMista> TypyMist => Set<TypMista>();
    public DbSet<Parkovani> Parkovani => Set<Parkovani>();

    protected override void OnConfiguring(DbContextOptionsBuilder options)
    {
        var pripojeni = new Microsoft.Data.SqlClient.SqlConnectionStringBuilder
        {
            DataSource = @"(localdb)\MSSQLLocalDB",
            InitialCatalog = databaze,
            IntegratedSecurity = true,
            TrustServerCertificate = true
        };
        options.UseSqlServer(pripojeni.ConnectionString).UseLazyLoadingProxies();
    }

    protected override void OnModelCreating(ModelBuilder model)
    {
        var v = model.Entity<Vozidlo>();
        v.HasIndex(x => x.Spz).IsUnique();
        v.ToTable("VOZIDLO", t =>
        {
            t.UseSqlOutputClause(false);
            t.HasCheckConstraint("CK_Vozidlo_Typ", "[typ_vozidla] IN (1, 2)");
            t.HasCheckConstraint("CK_Vozidlo_Spz",
                "LEN([spz]) BETWEEN 2 AND 12 AND [spz] COLLATE Latin1_General_100_BIN2 NOT LIKE '%[^A-Z0-9]%' AND DATALENGTH([spz]) = 2 * LEN([spz])");
        });

        var m = model.Entity<TypMista>();
        m.HasIndex(x => x.NazevTypu).IsUnique();
        m.ToTable("TYP_MISTA", t =>
        {
            t.UseSqlOutputClause(false);
            t.HasCheckConstraint("CK_Mista_Kapacita", "[pocet_mist] > 0");
            t.HasCheckConstraint("CK_Mista_Sazba", "[hodinova_sazba] > 0");
            t.HasCheckConstraint("CK_Mista_Nazev",
                "([id_typu_mista]=1 AND [nazev_typu]=N'Běžné') OR " +
                "([id_typu_mista]=2 AND [nazev_typu]=N'ZTP') OR " +
                "([id_typu_mista]=3 AND [nazev_typu]=N'Autobus')");
        });
        m.HasData(
            new { TypMistaId = 1, NazevTypu = "Běžné", PocetMist = 20, HodinovaSazba = 30m },
            new { TypMistaId = 2, NazevTypu = "ZTP", PocetMist = 3, HodinovaSazba = 15m },
            new { TypMistaId = 3, NazevTypu = "Autobus", PocetMist = 2, HodinovaSazba = 60m });

        var p = model.Entity<Parkovani>();
        p.HasOne(x => x.Vozidlo).WithMany(x => x.Pobyty)
            .HasForeignKey(x => x.VozidloId).OnDelete(DeleteBehavior.Restrict);
        p.HasOne(x => x.TypMista).WithMany(x => x.Pobyty)
            .HasForeignKey(x => x.TypMistaId).OnDelete(DeleteBehavior.Restrict);
        p.HasIndex(x => x.VozidloId).IsUnique().HasFilter("[cas_odjezdu] IS NULL");
        p.HasIndex(x => new { x.TypMistaId, x.CasOdjezdu });
        p.HasIndex(x => new { x.VozidloId, x.CasPrijezdu });
        p.Property(x => x.Zaplaceno).HasDefaultValue(false);
        p.ToTable("PARKOVANI", t =>
        {
            t.UseSqlOutputClause(false);
            t.HasCheckConstraint("CK_Parkovani_Cas",
                "[cas_prijezdu] > '00010101' AND ([cas_odjezdu] IS NULL OR [cas_odjezdu] > [cas_prijezdu])");
            t.HasCheckConstraint("CK_Parkovani_Uhrada",
                "([cas_odjezdu] IS NULL AND [zaplaceno]=0) OR ([cas_odjezdu] IS NOT NULL AND [zaplaceno]=1)");
        });
    }

    private void OveritZmeny()
    {
        foreach (var polozka in ChangeTracker.Entries<BaseModel>()
                     .Where(e => e.State is EntityState.Added or EntityState.Modified).ToList())
        {
            if (polozka.Entity is Vozidlo v) v.Spz = Pravidla.Normalizuj(v.Spz ?? "");
            if (polozka.Entity is TypMista t && decimal.Round(t.HodinovaSazba, 2) != t.HodinovaSazba)
                throw new ValidationException("Sazbu zadejte nejvýše na dvě desetinná místa.");
            polozka.Entity.Overit();
        }
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        OveritZmeny();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken token = default)
    {
        OveritZmeny();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, token);
    }
}
