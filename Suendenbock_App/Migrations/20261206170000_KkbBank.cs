using System;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Suendenbock_App.Data;

#nullable disable

namespace Suendenbock_App.Migrations
{
    /// <summary>KKB – Kaiserliche Kronenbank: Konten, Buchungen, Daueraufträge, Freigaben, Bank-Postfach.</summary>
    [DbContext(typeof(ApplicationDbContext))]
    [Migration("20261206170000_KkbBank")]
    public partial class KkbBank : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "BankKonten",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Anmerkung = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Art = table.Column<int>(type: "int", nullable: false),
                    ErstelltAm = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Geschlossen = table.Column<bool>(type: "bit", nullable: false),
                    GuildId = table.Column<int>(type: "int", nullable: true),
                    InhaberHinweis = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Innung = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    Nummer = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    PasswortHash = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    ProAbo = table.Column<bool>(type: "bit", nullable: false),
                    Sparbetrag = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BankKonten", x => x.Id);
                    table.ForeignKey(
                        name: "FK_BankKonten_Guilds_GuildId",
                        column: x => x.GuildId,
                        principalTable: "Guilds",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "BankKontoInhaber",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CharacterId = table.Column<int>(type: "int", nullable: false),
                    KontoId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BankKontoInhaber", x => x.Id);
                    table.ForeignKey(
                        name: "FK_BankKontoInhaber_BankKonten_KontoId",
                        column: x => x.KontoId,
                        principalTable: "BankKonten",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_BankKontoInhaber_Characters_CharacterId",
                        column: x => x.CharacterId,
                        principalTable: "Characters",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "BankBuchungen",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Betrag = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Einnahme = table.Column<bool>(type: "bit", nullable: false),
                    ErstelltAm = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ErstelltVonUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    KontoId = table.Column<int>(type: "int", nullable: false),
                    Spieldatum = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    StornoVonId = table.Column<int>(type: "int", nullable: true),
                    Text = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BankBuchungen", x => x.Id);
                    table.ForeignKey(
                        name: "FK_BankBuchungen_BankKonten_KontoId",
                        column: x => x.KontoId,
                        principalTable: "BankKonten",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "BankDauerauftraege",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Betrag = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Datum = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    Empfaenger = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    EmpfaengerIban = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    Jaehrlich = table.Column<bool>(type: "bit", nullable: false),
                    KontoId = table.Column<int>(type: "int", nullable: false),
                    Referenz = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    Tag = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BankDauerauftraege", x => x.Id);
                    table.ForeignKey(
                        name: "FK_BankDauerauftraege_BankKonten_KontoId",
                        column: x => x.KontoId,
                        principalTable: "BankKonten",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "BankAntraege",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AntragstellerCharacterId = table.Column<int>(type: "int", nullable: true),
                    AntragstellerName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    AntragstellerUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    Art = table.Column<int>(type: "int", nullable: false),
                    Betrag = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    DauerauftragAlt = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    DauerauftragDaten = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    DauerauftragId = table.Column<int>(type: "int", nullable: true),
                    EntschiedenAm = table.Column<DateTime>(type: "datetime2", nullable: true),
                    EntschiedenVonName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    EntschiedenVonUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    ErstelltAm = table.Column<DateTime>(type: "datetime2", nullable: false),
                    KontoId = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    ZielKontoId = table.Column<int>(type: "int", nullable: true),
                    ZielName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Zweck = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BankAntraege", x => x.Id);
                    table.ForeignKey(
                        name: "FK_BankAntraege_BankKonten_KontoId",
                        column: x => x.KontoId,
                        principalTable: "BankKonten",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "BankNachrichten",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Betreff = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    CharacterId = table.Column<int>(type: "int", nullable: true),
                    ErstelltAm = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Gelesen = table.Column<bool>(type: "bit", nullable: false),
                    Positiv = table.Column<bool>(type: "bit", nullable: false),
                    Text = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    UserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BankNachrichten", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "BankBriefeGelesen",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    BriefKey = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    UserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BankBriefeGelesen", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "BankKategorien",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Einnahme = table.Column<bool>(type: "bit", nullable: false),
                    Kategorie = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    KontoId = table.Column<int>(type: "int", nullable: false),
                    Text = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BankKategorien", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "BankEinstellungen",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Jahr = table.Column<int>(type: "int", nullable: false),
                    Monat = table.Column<int>(type: "int", nullable: false),
                    Tag = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BankEinstellungen", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_BankKonten_GuildId",
                table: "BankKonten",
                column: "GuildId");

            migrationBuilder.CreateIndex(
                name: "IX_BankKonten_Innung_Nummer",
                table: "BankKonten",
                columns: new[] { "Innung", "Nummer" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_BankKontoInhaber_CharacterId",
                table: "BankKontoInhaber",
                column: "CharacterId");

            migrationBuilder.CreateIndex(
                name: "IX_BankKontoInhaber_KontoId_CharacterId",
                table: "BankKontoInhaber",
                columns: new[] { "KontoId", "CharacterId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_BankBuchungen_KontoId",
                table: "BankBuchungen",
                column: "KontoId");

            migrationBuilder.CreateIndex(
                name: "IX_BankDauerauftraege_KontoId",
                table: "BankDauerauftraege",
                column: "KontoId");

            migrationBuilder.CreateIndex(
                name: "IX_BankAntraege_KontoId",
                table: "BankAntraege",
                column: "KontoId");

            migrationBuilder.CreateIndex(
                name: "IX_BankAntraege_Status",
                table: "BankAntraege",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_BankNachrichten_CharacterId",
                table: "BankNachrichten",
                column: "CharacterId");

            migrationBuilder.CreateIndex(
                name: "IX_BankNachrichten_UserId",
                table: "BankNachrichten",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_BankBriefeGelesen_UserId_BriefKey",
                table: "BankBriefeGelesen",
                columns: new[] { "UserId", "BriefKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_BankKategorien_KontoId_Einnahme_Text",
                table: "BankKategorien",
                columns: new[] { "KontoId", "Einnahme", "Text" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "BankEinstellungen");

            migrationBuilder.DropTable(
                name: "BankKategorien");

            migrationBuilder.DropTable(
                name: "BankBriefeGelesen");

            migrationBuilder.DropTable(
                name: "BankNachrichten");

            migrationBuilder.DropTable(
                name: "BankAntraege");

            migrationBuilder.DropTable(
                name: "BankDauerauftraege");

            migrationBuilder.DropTable(
                name: "BankBuchungen");

            migrationBuilder.DropTable(
                name: "BankKontoInhaber");

            migrationBuilder.DropTable(
                name: "BankKonten");
        }
    }
}
