using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace DataEntity.Migrations
{
    /// <inheritdoc />
    public partial class Vychozi : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "TYP_MISTA",
                columns: table => new
                {
                    id_typu_mista = table.Column<int>(type: "int", nullable: false),
                    nazev_typu = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    pocet_mist = table.Column<int>(type: "int", nullable: false),
                    hodinova_sazba = table.Column<decimal>(type: "decimal(10,2)", nullable: false),
                    verze = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TYP_MISTA", x => x.id_typu_mista);
                    table.CheckConstraint("CK_Mista_Kapacita", "[pocet_mist] > 0");
                    table.CheckConstraint("CK_Mista_Nazev", "([id_typu_mista]=1 AND [nazev_typu]=N'Běžné') OR ([id_typu_mista]=2 AND [nazev_typu]=N'ZTP') OR ([id_typu_mista]=3 AND [nazev_typu]=N'Autobus')");
                    table.CheckConstraint("CK_Mista_Sazba", "[hodinova_sazba] > 0");
                });

            migrationBuilder.CreateTable(
                name: "VOZIDLO",
                columns: table => new
                {
                    id_vozidla = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    spz = table.Column<string>(type: "nvarchar(12)", maxLength: 12, nullable: false),
                    typ_vozidla = table.Column<int>(type: "int", nullable: false),
                    verze = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VOZIDLO", x => x.id_vozidla);
                    table.CheckConstraint("CK_Vozidlo_Spz", "LEN([spz]) BETWEEN 2 AND 12 AND [spz] COLLATE Latin1_General_100_BIN2 NOT LIKE '%[^A-Z0-9]%' AND DATALENGTH([spz]) = 2 * LEN([spz])");
                    table.CheckConstraint("CK_Vozidlo_Typ", "[typ_vozidla] IN (1, 2)");
                });

            migrationBuilder.CreateTable(
                name: "PARKOVANI",
                columns: table => new
                {
                    id_parkovani = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    id_vozidla = table.Column<int>(type: "int", nullable: false),
                    id_typu_mista = table.Column<int>(type: "int", nullable: false),
                    cas_prijezdu = table.Column<DateTime>(type: "datetime2", nullable: false),
                    cas_odjezdu = table.Column<DateTime>(type: "datetime2", nullable: true),
                    zaplaceno = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    verze = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PARKOVANI", x => x.id_parkovani);
                    table.CheckConstraint("CK_Parkovani_Cas", "[cas_prijezdu] > '00010101' AND ([cas_odjezdu] IS NULL OR [cas_odjezdu] > [cas_prijezdu])");
                    table.CheckConstraint("CK_Parkovani_Uhrada", "([cas_odjezdu] IS NULL AND [zaplaceno]=0) OR ([cas_odjezdu] IS NOT NULL AND [zaplaceno]=1)");
                    table.ForeignKey(
                        name: "FK_PARKOVANI_TYP_MISTA_id_typu_mista",
                        column: x => x.id_typu_mista,
                        principalTable: "TYP_MISTA",
                        principalColumn: "id_typu_mista",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PARKOVANI_VOZIDLO_id_vozidla",
                        column: x => x.id_vozidla,
                        principalTable: "VOZIDLO",
                        principalColumn: "id_vozidla",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "TYP_MISTA",
                columns: new[] { "id_typu_mista", "hodinova_sazba", "nazev_typu", "pocet_mist" },
                values: new object[,]
                {
                    { 1, 30m, "Běžné", 20 },
                    { 2, 15m, "ZTP", 3 },
                    { 3, 60m, "Autobus", 2 }
                });

            migrationBuilder.CreateIndex(
                name: "IX_PARKOVANI_id_typu_mista_cas_odjezdu",
                table: "PARKOVANI",
                columns: new[] { "id_typu_mista", "cas_odjezdu" });

            migrationBuilder.CreateIndex(
                name: "IX_PARKOVANI_id_vozidla",
                table: "PARKOVANI",
                column: "id_vozidla",
                unique: true,
                filter: "[cas_odjezdu] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_PARKOVANI_id_vozidla_cas_prijezdu",
                table: "PARKOVANI",
                columns: new[] { "id_vozidla", "cas_prijezdu" });

            migrationBuilder.CreateIndex(
                name: "IX_TYP_MISTA_nazev_typu",
                table: "TYP_MISTA",
                column: "nazev_typu",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_VOZIDLO_spz",
                table: "VOZIDLO",
                column: "spz",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PARKOVANI");

            migrationBuilder.DropTable(
                name: "TYP_MISTA");

            migrationBuilder.DropTable(
                name: "VOZIDLO");
        }
    }
}
