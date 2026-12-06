using Microsoft.EntityFrameworkCore;
using Suendenbock_App.Models.Domain;
using Suendenbock_App.Models.Domain.Bank;

namespace Suendenbock_App.Data.Seeders
{
    /// <summary>
    /// Startdaten der KKB aus den Sheets „SÜNDENBOCK › BANK“ (Konten, Stände) und
    /// „KKB App“ (Buchungen und Daueraufträge des Gildenkontos).
    /// Läuft bei jedem Start, legt aber nur an, was fehlt. Inhaber werden über
    /// Vor- und Nachname den Charakteren zugeordnet; was nicht eindeutig passt,
    /// bleibt offen und kann auf der Website (Bank-Verwaltung) zugeordnet werden.
    /// </summary>
    public static class BankSeeder
    {
        private record Person(string Vorname, string[] Nachnamen, string Anzeige);
        private record KontoSeed(Person[] Inhaber, BankKontoart Art, string Innung, string Nummer, decimal Stand, string Anmerkung);

        private static readonly Person Jewa = new("Jewa", new[] { "Brand" }, "Jewa Brand");
        private static readonly Person Okko = new("Okko", new[] { "Brand" }, "Okko Brand");
        private static readonly Person Jeremias = new("Jeremias", new[] { "Vojtec", "Fassschmied" }, "Jeremias Vojtec");
        private static readonly Person Franz = new("Franz", new[] { "Kerner" }, "Franz Kerner");
        private static readonly Person Gabriel = new("Gabriel", new[] { "Guten" }, "Gabriel-Dorian von den Guten");
        private static readonly Person Konrad = new("Konrad", new[] { "Hohenzollern" }, "Konrad Wolfram von Hohenzollern");
        private static readonly Person Wilhelm = new("Wilhelm", new[] { "Salzburg" }, "Wilhelm von Salzburg-Wellern");
        private static readonly Person Hironimus = new("Hironimus", new[] { "Salzburg" }, "Hironimus von Salzburg");
        private static readonly Person Josefin = new("Josefin", new[] { "Salzburg" }, "Josefin Renata II von Salzburg");
        private static readonly Person Fredericke = new("Fredericke", new[] { "Feigenwinter", "Leitzsch", "Sönnberg", "Sönneberg" }, "Fredericke Engel Feigenwinter bei Leitzsch-Wilhelm");
        private static readonly Person Yannis = new("Yannis", new[] { "Sönneberg", "Sönnberg" }, "Yannis von Sönneberg");
        private static readonly Person Salome = new("Salome", new[] { "Wellern" }, "Salome von Wellern");

        private static readonly KontoSeed[] Konten =
        {
            new(new[] { Jewa, Okko }, BankKontoart.Ehekonto, "2210", "0100 772 82", 4063m, "Verknüpftes Konto"),
            new(new[] { Okko }, BankKontoart.Dienstkonto, "3310", "0100 772 81", 762.5m, "1. Infanterie KH"),
            new(new[] { Jeremias }, BankKontoart.Dienstkonto, "6824", "6030 000 66", 2324m, "Stadtwache Leipzick"),
            new(new[] { Franz }, BankKontoart.Dienstkonto, "3310", "8583 924 34", 1277324m, "1. Infanterie KH"),
            new(new[] { Jeremias }, BankKontoart.Familienkonto, "2210", "0684 356 19", 20m, "Verknüpftes Konto"),
            new(new[] { Gabriel }, BankKontoart.Dienstkonto, "3310", "6854 645 41", 0m, "1. Infanterie KH"),
            new(new[] { Konrad }, BankKontoart.Dienstkonto, "3320", "5245 356 18", 500m, "2. Infanterie KH"),
            new(new[] { Gabriel }, BankKontoart.Familienkonto, "6220", "6344 636 79", 543m, "Familie Gut"),
            new(new[] { Wilhelm }, BankKontoart.Dienstkonto, "3310", "0100 279 41", 0.5m, "1. Infanterie KH"),
            new(new[] { Hironimus }, BankKontoart.Dienstkonto, "0800", "1110 222 30", 20m, "Kirchegemeinde Bayern"),
            new(new[] { Josefin, Wilhelm }, BankKontoart.Ehekonto, "3310", "0100 279 42", 250m, "Verknüpftes Konto"),
            new(new[] { Fredericke, Yannis }, BankKontoart.Ehekonto, "1140", "2231 857 11", 60.1m, "Verknüpftes Konto"),
            new(new[] { Yannis }, BankKontoart.Dienstkonto, "5959", "2231 857 10", 855.9m, "Kaisergerichtshof"),
            new(new[] { Salome }, BankKontoart.Dienstkonto, "3310", "6854 274 32", 1076m, "1. Infanterie KH"),
        };

        // Gildenkonto Wolkenbruch, Sheet „KKB App › Finanzübersicht“ (in Reihenfolge)
        private static readonly (string, decimal)[] GildeEin =
        {
            ("Buchgeld", 3035m), ("Gildenamt Preisgeld", 3000m), ("Císarloto", 438.7m), ("Rückerstattung Brönn", 240m), ("Kanzleimiete", 20m),
            ("MITGLIEDSNUMMER A09M5864S", 125m), ("Baeinzalung Gilde", 900m), ("Christian, Verkaufserlös", 2625.6m), ("Witwenrente, Y.v. Sönneberg", 276m),
            ("Der Pavillion", 6817m), ("Baeinzalung Okko", 300m), ("Baeinzalung Jonada", 330m), ("Baeinzalung Salome", 720m), ("Baeinzalung Jeremia", 750m),
            ("Baeinzalung Schlotter", 14.8m), ("ARMUT", 5000m), ("Toria war Arbeiten :)", 300m), ("Sternenlicht AG Mo.Divi.", 1250m), ("Buchgeld", 3035m),
            ("Gildenamt Preisgeld", 150m), ("Kanzleimiete", 20m), ("MITGLIEDSNUMMER A09M5864S", 125m), ("Witwenrente, Y.v. Sönneberg", 276m), ("Der Pavillion", 7217m),
            ("Toria war Arbeiten :)", 500m), ("Gildenamt Preisgeld", 2900m), ("Schuldenbegleichung", 20040m), ("Von Wellern, Ausrüstung", 720m)
        };

        private static readonly (string, decimal)[] GildeAus =
        {
            ("Rechnung Briefservice", 38.4m), ("D00M9866D", 210m), ("Die Senke, Ratenzahlung, Leitzsch-Wilhelm", 3000m), ("Jahresbeitrag 1618, Fassschmied, LPZ, E02LPZ060189", 115m),
            ("1618-42", 12m), ("ERLINGING DE GEBRUIKSTERM IJN BROM DE WITT 10 JAAR", 1200m), ("VIEHSTEUER PABLO / 1618", 120m), ("WOLKENBRUCH HAARE", 388.5m),
            ("AKTENZEICHEN 17.628.H", 287.8m), ("MARKTBESTELLUNG WOLKENBRUCH", 857m), ("K-857452", 2220m), ("LIEFERRUNG SÜDBRÜGGE", 266m), ("NOWEMERHOLOSKO", 160m),
            ("FUER MEINE FRAU HELOISE UND UNSER KIND", 1000m), ("KATINKA VOJTEC ANWALTSFACHANGESTELLTE", 22.5m), ("Kanzleimiete", 20m), ("Dvorak", 304.7m),
            ("Katlizek", 406.3m), ("Pokorny", 406.3m), ("Popovic", 406.3m), ("Novak", 507.9m), ("Urban", 507.9m), ("Vankova-Sönneberg", 812.6m),
            ("Rechnung Maelle-Vivianne", 1382.4m), ("Rechnung PSY-18-2176", 1940.5m), ("Grundsteuer Von Den Guten", 1200m), ("Überweisung an Helmke", 100m),
            ("Antrittsgebühr", 20m), ("Letha Kauf von Aktien", 5000m), ("D00M9866D", 210m), ("Die Senke, Ratenzahlung, Leitzsch-Wilhelm", 3000m),
            ("WOLKENBRUCH HAARE", 388.5m), ("MARKTBESTELLUNG WOLKENBRUCH", 857m), ("LIEFERRUNG SÜDBRÜGGE", 266m), ("KATINKA VOJTEC ANWALTSFACHANGESTELLTE", 22.5m),
            ("Kanzleimiete", 20m), ("Dvorak", 404.7m), ("Katlizek", 506.3m), ("Pokorny", 506.3m), ("Popovic", 506.3m), ("Novak", 607.9m), ("Urban", 607.9m),
            ("Vankova-Sönneberg", 912.6m), ("Grundsteuer Von Den Guten", 1200m), ("Antrittsgebühr", 20m)
        };

        private static readonly BankDauerauftrag[] GildeDauerauftraege =
        {
            new() { Empfaenger = "Lékarská asociace Kalory Vary", EmpfaengerIban = "900 4455 200 11", Betrag = 210m, Datum = "04.11.1618", Referenz = "D00M9866D", Jaehrlich = true, Tag = 1 },
            new() { Empfaenger = "Pfändungsamt Györ", EmpfaengerIban = "4410 7723 232 37", Betrag = 1500m, Datum = "04.11.1618", Referenz = "Die Senke, Ratenzahlung, Leitzsch-Wilhelm", Jaehrlich = false, Tag = 1 },
            new() { Empfaenger = "Landes Kammer Direktion Sachsen", EmpfaengerIban = "1140 0000 00 36", Betrag = 115m, Datum = "04.11.1618", Referenz = "Jahresbeitrag 1618, Fassschmied, LPZ, E02LPZ060189", Jaehrlich = true, Tag = 1 },
            new() { Empfaenger = "Wolkenbruch Gilde", EmpfaengerIban = "800 113 427", Betrag = 20m, Datum = "04.11.1618", Referenz = "Kanzleimiete", Jaehrlich = false, Tag = 1 },
            new() { Empfaenger = "ADVOKATNI KOMORA KALORY VARY", EmpfaengerIban = "900 4455 200 11", Betrag = 125m, Datum = "07.11.1618", Referenz = "MITGLIEDSNUMMER A09M5864S", Jaehrlich = true, Tag = 1 },
        };

        public const string Anfangsbestand = "Anfangsbestand (Bank-Blatt)";

        public static async Task SeedAsync(ApplicationDbContext db, ILogger? log = null)
        {
            if (!await db.BankEinstellungen.AnyAsync())
                db.BankEinstellungen.Add(new BankEinstellung { Tag = 1, Monat = 12, Jahr = 1618 });

            // ---- Gildenkonto Wolkenbruch ----
            if (!await db.BankKonten.AnyAsync(k => k.Art == BankKontoart.Gildenkonto))
            {
                var gilde = await db.Guilds.FirstOrDefaultAsync(g => g.Name.Contains("Wolkenbruch"));
                var konto = new BankKonto
                {
                    Art = BankKontoart.Gildenkonto, Innung = "800", Nummer = "113 427", Anmerkung = "Gildenamt Kalory Vary",
                    GuildId = gilde?.Id, InhaberHinweis = "Wolkenbruch Gilde"
                };
                // Einnahmen und Ausgaben abwechselnd, damit „Letzte Buchungen“ gemischt sind
                for (int i = 0; i < Math.Max(GildeEin.Length, GildeAus.Length); i++)
                {
                    if (i < GildeEin.Length) konto.Buchungen.Add(new BankBuchung { Text = GildeEin[i].Item1, Betrag = GildeEin[i].Item2, Einnahme = true, Spieldatum = "1618" });
                    if (i < GildeAus.Length) konto.Buchungen.Add(new BankBuchung { Text = GildeAus[i].Item1, Betrag = GildeAus[i].Item2, Einnahme = false, Spieldatum = "1618" });
                }
                foreach (var d in GildeDauerauftraege)
                    konto.Dauerauftraege.Add(new BankDauerauftrag
                    {
                        Empfaenger = d.Empfaenger, EmpfaengerIban = d.EmpfaengerIban, Betrag = d.Betrag,
                        Datum = d.Datum, Referenz = d.Referenz, Jaehrlich = d.Jaehrlich, Tag = d.Tag
                    });
                db.BankKonten.Add(konto);
                await db.SaveChangesAsync();
                log?.LogInformation("KKB: Gildenkonto angelegt (Gilde {Gilde})", gilde?.Name ?? "nicht gefunden");
            }
            else
            {
                // Gilde nachtragen, falls sie beim ersten Start noch fehlte
                var konto = await db.BankKonten.FirstAsync(k => k.Art == BankKontoart.Gildenkonto);
                if (konto.GuildId == null)
                {
                    var gilde = await db.Guilds.FirstOrDefaultAsync(g => g.Name.Contains("Wolkenbruch"));
                    if (gilde != null) { konto.GuildId = gilde.Id; await db.SaveChangesAsync(); }
                }
            }

            // ---- Spielerkonten ----
            var charaktere = await db.Characters.AsNoTracking()
                .Select(c => new { c.Id, c.Vorname, c.Nachname, c.IsCompanion }).ToListAsync();

            int? Finde(Person p)
            {
                var treffer = charaktere.Where(c =>
                        (c.Vorname ?? "").StartsWith(p.Vorname, StringComparison.OrdinalIgnoreCase) &&
                        p.Nachnamen.Any(n => (c.Nachname ?? "").Contains(n, StringComparison.OrdinalIgnoreCase)))
                    .ToList();
                if (treffer.Count > 1) treffer = treffer.Where(c => !c.IsCompanion).ToList();
                if (treffer.Count == 1) return treffer[0].Id;
                log?.LogWarning("KKB: Inhaber {Name} nicht eindeutig gefunden ({Anzahl} Treffer)", p.Anzeige, treffer.Count);
                return null;
            }

            foreach (var s in Konten)
            {
                var konto = await db.BankKonten.Include(k => k.Inhaber)
                    .FirstOrDefaultAsync(k => k.Innung == s.Innung && k.Nummer == s.Nummer);
                if (konto == null)
                {
                    konto = new BankKonto
                    {
                        Art = s.Art, Innung = s.Innung, Nummer = s.Nummer, Anmerkung = s.Anmerkung,
                        InhaberHinweis = string.Join(" & ", s.Inhaber.Select(p => p.Anzeige))
                    };
                    if (s.Stand != 0)
                        konto.Buchungen.Add(new BankBuchung { Text = Anfangsbestand, Betrag = s.Stand, Einnahme = true, Spieldatum = "1618" });
                    db.BankKonten.Add(konto);
                }

                // Inhaber nur ergänzen, solange noch keiner zugeordnet ist (Admin-Zuordnung hat Vorrang)
                if (konto.Inhaber.Count == 0)
                {
                    foreach (var p in s.Inhaber)
                    {
                        var id = Finde(p);
                        if (id != null && konto.Inhaber.All(i => i.CharacterId != id))
                            konto.Inhaber.Add(new BankKontoInhaber { CharacterId = id.Value });
                    }
                }
            }
            await db.SaveChangesAsync();
        }
    }
}
