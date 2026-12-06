using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Suendenbock_App.Data;
using Suendenbock_App.Models.Domain;
using Suendenbock_App.Models.Domain.Bank;

namespace Suendenbock_App.Services
{
    /// <summary>
    /// KKB – Kaiserliche Kronenbank: wer was sieht, Kontostände, Freigaben und Daueraufträge.
    /// Konten gehören Charakteren; ein Login sieht die Konten seiner Charaktere.
    /// Das Gildenkonto sehen alle, die einen Charakter in der zugehörigen Gilde haben.
    /// </summary>
    public class BankService
    {
        public static readonly Dictionary<string, string> Innungen = new()
        {
            ["2210"] = "Böhmen", ["1160"] = "Bayern", ["1140"] = "Sachsen", ["5120"] = "Salzburg",
            ["4410"] = "Ungarn", ["1011"] = "Niederlande", ["3320"] = "2. Infanterie KH", ["6824"] = "Stadtwache Leipzick",
            ["3310"] = "1. Infanterie KH", ["0800"] = "Kirchengemeinde Bayern", ["5959"] = "Kaisergerichtshof",
            ["800"] = "Gildenamt Kalory Vary", ["6220"] = "Burgund"
        };

        public const int MaxDauerauftraege = 10;

        private readonly ApplicationDbContext _db;
        private readonly IPushNotificationService _push;
        private readonly IPasswordHasher<BankKonto> _hasher = new PasswordHasher<BankKonto>();

        public BankService(ApplicationDbContext db, IPushNotificationService push)
        {
            _db = db;
            _push = push;
        }

        // ================================================================
        // Wer bin ich, was sehe ich
        // ================================================================

        public Task<List<Character>> MeineCharaktereAsync(string userId) =>
            _db.Characters.Where(c => c.UserId == userId)
                .OrderBy(c => c.IsCompanion).ThenBy(c => c.Vorname).ToListAsync();

        /// <summary>Gilden, in denen einer meiner Charaktere ist</summary>
        public async Task<List<int>> MeineGildenAsync(IEnumerable<int> charakterIds)
        {
            var ids = charakterIds.ToList();
            return await _db.CharacterAffiliations
                .Where(a => ids.Contains(a.CharacterId) && a.GuildId != null)
                .Select(a => a.GuildId!.Value).Distinct().ToListAsync();
        }

        /// <summary>Alle Konten, die dieser Login sehen darf (ohne geschlossene)</summary>
        public async Task<List<BankKonto>> SichtbareKontenAsync(IEnumerable<int> charakterIds, List<int> gilden)
        {
            var ids = charakterIds.ToList();
            return await _db.BankKonten
                .Include(k => k.Inhaber).ThenInclude(i => i.Character)
                .Include(k => k.Buchungen)
                .Include(k => k.Dauerauftraege)
                .Where(k => !k.Geschlossen &&
                            ((k.Art == BankKontoart.Gildenkonto && k.GuildId != null && gilden.Contains(k.GuildId.Value)) ||
                             k.Inhaber.Any(i => ids.Contains(i.CharacterId))))
                .AsSplitQuery()
                .ToListAsync();
        }

        /// <summary>Darf dieser Login Anträge dieses Gildenkontos bestätigen?</summary>
        public async Task<bool> IstGildenmitgliedAsync(string userId, BankKonto konto)
        {
            if (konto.GuildId == null) return false;
            return await _db.CharacterAffiliations
                .AnyAsync(a => a.GuildId == konto.GuildId && a.Character != null && a.Character.UserId == userId);
        }

        // ================================================================
        // Beträge
        // ================================================================

        public static decimal Saldo(BankKonto k) =>
            k.Buchungen.Where(b => b.Einnahme).Sum(b => b.Betrag) - k.Buchungen.Where(b => !b.Einnahme).Sum(b => b.Betrag);

        public async Task<decimal> ReserviertAsync(int kontoId) =>
            await _db.BankAntraege.Where(a => a.KontoId == kontoId && a.Status == BankAntragStatus.Offen && a.Art == BankAntragArt.Auszahlung)
                .SumAsync(a => (decimal?)a.Betrag) ?? 0m;

        public async Task<decimal> VerfuegbarAsync(BankKonto k) => Saldo(k) - k.Sparbetrag - await ReserviertAsync(k.Id);

        public async Task<decimal> VerfuegbarAsync(int kontoId)
        {
            var k = await _db.BankKonten.Include(x => x.Buchungen).FirstAsync(x => x.Id == kontoId);
            return await VerfuegbarAsync(k);
        }

        public async Task<BankEinstellung> SpieldatumAsync()
        {
            var e = await _db.BankEinstellungen.OrderBy(x => x.Id).FirstOrDefaultAsync();
            if (e == null)
            {
                e = new BankEinstellung();
                _db.BankEinstellungen.Add(e);
                await _db.SaveChangesAsync();
            }
            return e;
        }

        public static string DatumText(BankEinstellung e) => $"{e.Tag}.{e.Monat}.{e.Jahr}";

        public async Task BuchenAsync(int kontoId, string text, decimal betrag, bool einnahme, string? userId, int? stornoVon = null)
        {
            var d = await SpieldatumAsync();
            _db.BankBuchungen.Add(new BankBuchung
            {
                KontoId = kontoId, Text = Kuerzen(text, 300), Betrag = betrag, Einnahme = einnahme,
                ErstelltVonUserId = userId, Spieldatum = DatumText(d), StornoVonId = stornoVon
            });
        }

        // ================================================================
        // Namen
        // ================================================================

        public static string VollerName(Character c) => $"{c.Vorname} {c.Nachname}".Trim();

        public static string Inhabername(BankKonto k) =>
            k.Art == BankKontoart.Gildenkonto ? (k.Guild?.Name is { Length: > 0 } g ? $"{g} Gilde" : "Gildenkonto")
            : k.Inhaber.Count > 0 ? string.Join(" & ", k.Inhaber.Where(i => i.Character != null).Select(i => VollerName(i.Character!)))
            : (k.InhaberHinweis ?? "ohne Inhaber");

        /// <summary>z. B. "Dienstkonto Okko" oder "Wolkenbruch Gilde"</summary>
        public static string KontoName(BankKonto k) =>
            k.Art == BankKontoart.Gildenkonto ? Inhabername(k)
            : $"{k.Art} {(k.Inhaber.Count > 0 ? string.Join(" & ", k.Inhaber.Where(i => i.Character != null).Select(i => i.Character!.Vorname)) : k.InhaberHinweis)}";

        public static string Kuerzen(string? s, int max) => string.IsNullOrEmpty(s) ? "" : (s.Length <= max ? s.Trim() : s.Substring(0, max).Trim());

        // ================================================================
        // Passwort (Pro-Abo)
        // ================================================================

        public string PasswortHash(BankKonto k, string pw) => _hasher.HashPassword(k, pw);

        public bool PasswortPasst(BankKonto k, string pw) =>
            !string.IsNullOrEmpty(k.PasswortHash) && _hasher.VerifyHashedPassword(k, k.PasswortHash, pw) != PasswordVerificationResult.Failed;

        // ================================================================
        // Freigaben
        // ================================================================

        public record DauerauftragDaten(string E, string Iban, decimal B, string? Dat, string? Ref, bool J, int Tag);

        public static DauerauftragDaten AusDauerauftrag(BankDauerauftrag d) =>
            new(d.Empfaenger, d.EmpfaengerIban, d.Betrag, d.Datum, d.Referenz, d.Jaehrlich, d.Tag);

        public static string Json(object o) => JsonSerializer.Serialize(o);

        public static DauerauftragDaten? LeseDaten(string? json) =>
            string.IsNullOrEmpty(json) ? null : JsonSerializer.Deserialize<DauerauftragDaten>(json);

        private static readonly System.Globalization.CultureInfo De = new("de-DE");

        /// <summary>Betrag im deutschen Format, unabhängig von der Server-Einstellung</summary>
        public static string Th(decimal d) => d.ToString("N2", De) + " Th";

        public static string AntragText(BankAntrag a)
        {
            if (a.Art == BankAntragArt.Auszahlung)
                return $"{Th(a.Betrag)} an {a.ZielName}{(string.IsNullOrEmpty(a.Zweck) ? "" : " · " + a.Zweck)}";
            var d = LeseDaten(a.DauerauftragDaten);
            var iv = d?.J == true ? "1x im Jahr" : "1x im Monat";
            var betrag = Th(d?.B ?? a.Betrag);
            return a.Art switch
            {
                BankAntragArt.DauerauftragNeu => $"Neuer Dauerauftrag: {betrag} an {d?.E} ({iv})",
                BankAntragArt.DauerauftragAendern => $"Dauerauftrag ändern: {betrag} an {d?.E} ({iv})",
                _ => $"Dauerauftrag löschen: {betrag} an {d?.E}"
            };
        }

        /// <summary>Neuer Antrag; alle anderen Gildenmitglieder bekommen eine Push-Nachricht</summary>
        public async Task AntragStellenAsync(BankAntrag a)
        {
            _db.BankAntraege.Add(a);
            await _db.SaveChangesAsync();

            var konto = await _db.BankKonten.FirstAsync(k => k.Id == a.KontoId);
            if (konto.GuildId == null) return;
            var empfaenger = await _db.CharacterAffiliations
                .Where(x => x.GuildId == konto.GuildId && x.Character != null && x.Character.UserId != null && x.Character.UserId != a.AntragstellerUserId)
                .Select(x => x.Character!.UserId!).Distinct().ToListAsync();
            foreach (var uid in empfaenger)
                await _push.SendToUserAsync(uid, "KKB · Freigabe nötig", $"{a.AntragstellerName} möchte: {AntragText(a)}", "/App/Bank");
        }

        /// <summary>Bestätigen oder ablehnen. Gibt eine Fehlermeldung zurück oder null.</summary>
        public async Task<string?> EntscheidenAsync(int antragId, bool ok, string userId, string name)
        {
            var a = await _db.BankAntraege.FirstOrDefaultAsync(x => x.Id == antragId);
            if (a == null || a.Status != BankAntragStatus.Offen) return "Dieser Antrag ist nicht mehr offen.";
            if (a.AntragstellerUserId == userId) return "Den eigenen Antrag muss ein anderes Mitglied bestätigen.";

            if (ok)
            {
                if (a.Art == BankAntragArt.Auszahlung)
                {
                    var konto = await _db.BankKonten.Include(k => k.Buchungen).FirstAsync(k => k.Id == a.KontoId);
                    // reserviert ist der Antrag schon – also ohne ihn rechnen
                    if (await VerfuegbarAsync(konto) + a.Betrag < a.Betrag) return "Auf dem Gildenkonto ist nicht mehr genug Geld.";
                    var zweck = string.IsNullOrEmpty(a.Zweck) ? "" : ": " + a.Zweck;
                    await BuchenAsync(a.KontoId, $"Auszahlung an {a.ZielName}{zweck}", a.Betrag, false, userId);
                    if (a.ZielKontoId != null)
                    {
                        var gname = Inhabername(await _db.BankKonten.Include(k => k.Guild).FirstAsync(k => k.Id == a.KontoId));
                        await BuchenAsync(a.ZielKontoId.Value, $"Auszahlung {gname}{zweck}", a.Betrag, true, userId);
                    }
                }
                else
                {
                    var d = LeseDaten(a.DauerauftragDaten);
                    if (a.Art == BankAntragArt.DauerauftragNeu && d != null)
                    {
                        if (await _db.BankDauerauftraege.CountAsync(x => x.KontoId == a.KontoId) >= MaxDauerauftraege)
                            return "Es sind schon 10 Daueraufträge angelegt.";
                        var neu = new BankDauerauftrag { KontoId = a.KontoId };
                        Uebernehmen(neu, d);
                        _db.BankDauerauftraege.Add(neu);
                    }
                    else if (a.DauerauftragId != null)
                    {
                        var da = await _db.BankDauerauftraege.FirstOrDefaultAsync(x => x.Id == a.DauerauftragId);
                        if (da == null) return "Den Dauerauftrag gibt es nicht mehr.";
                        if (a.Art == BankAntragArt.DauerauftragAendern && d != null) Uebernehmen(da, d);
                        if (a.Art == BankAntragArt.DauerauftragLoeschen) _db.BankDauerauftraege.Remove(da);
                    }
                }
            }

            a.Status = ok ? BankAntragStatus.Bestaetigt : BankAntragStatus.Abgelehnt;
            a.EntschiedenVonUserId = userId;
            a.EntschiedenVonName = name;
            a.EntschiedenAm = DateTime.Now;

            _db.BankNachrichten.Add(new BankNachricht
            {
                UserId = a.AntragstellerUserId,
                Betreff = ok ? $"{name} hat bestätigt" : $"{name} hat abgelehnt",
                Text = AntragText(a),
                Positiv = ok
            });
            await _db.SaveChangesAsync();
            await _push.SendToUserAsync(a.AntragstellerUserId, ok ? "KKB · Bestätigt" : "KKB · Abgelehnt", $"{name}: {AntragText(a)}", "/App/Bank");
            return null;
        }

        public static void Uebernehmen(BankDauerauftrag da, DauerauftragDaten d)
        {
            da.Empfaenger = Kuerzen(d.E, 150);
            da.EmpfaengerIban = Kuerzen(d.Iban, 40);
            da.Betrag = d.B;
            da.Datum = Kuerzen(d.Dat, 20);
            da.Referenz = Kuerzen(d.Ref, 300);
            da.Jaehrlich = d.J;
            da.Tag = Math.Clamp(d.Tag, 1, 28);
        }

        // ================================================================
        // Daueraufträge ausführen (Spielleitung)
        // ================================================================

        public static int MonatAus(string? datum)
        {
            var teile = (datum ?? "").Split('.');
            return teile.Length >= 2 && int.TryParse(teile[1], out var m) ? m : 0;
        }

        public async Task<List<BankDauerauftrag>> FaelligeAsync()
        {
            var d = await SpieldatumAsync();
            var alle = await _db.BankDauerauftraege.Include(x => x.Konto).Where(x => x.Konto != null && !x.Konto.Geschlossen).ToListAsync();
            return alle.Where(x => !x.Jaehrlich || MonatAus(x.Datum) == d.Monat).ToList();
        }

        /// <summary>Bucht alle fälligen Daueraufträge und stellt das Spieldatum einen Monat weiter</summary>
        public async Task<int> DauerauftraegeAusfuehrenAsync(string userId)
        {
            var faellig = await FaelligeAsync();
            var konten = await _db.BankKonten.Where(k => !k.Geschlossen).ToListAsync();
            string Norm(string s) => new string(s.Where(char.IsDigit).ToArray());
            var nachNummer = konten.GroupBy(k => Norm(k.Innung + k.Nummer)).ToDictionary(g => g.Key, g => g.First().Id);

            foreach (var da in faellig)
            {
                var text = string.IsNullOrWhiteSpace(da.Referenz) ? da.Empfaenger : da.Referenz;
                await BuchenAsync(da.KontoId, text, da.Betrag, false, userId);
                if (nachNummer.TryGetValue(Norm(da.EmpfaengerIban), out var ziel))
                    await BuchenAsync(ziel, text, da.Betrag, true, userId);
            }

            var d = await SpieldatumAsync();
            d.Monat++;
            if (d.Monat > 12) { d.Monat = 1; d.Jahr++; }
            await _db.SaveChangesAsync();
            return faellig.Count;
        }

        // ================================================================
        // Benachrichtigungen
        // ================================================================

        /// <summary>Zahl für den Punkt am Bank-Tab: offene Freigaben + ungelesene Nachrichten</summary>
        public static async Task<int> OffenAsync(ApplicationDbContext db, string userId, bool admin)
        {
            var chars = await db.Characters.Where(c => c.UserId == userId).Select(c => c.Id).ToListAsync();
            var gilden = await db.CharacterAffiliations.Where(a => chars.Contains(a.CharacterId) && a.GuildId != null).Select(a => a.GuildId!.Value).ToListAsync();
            var freigaben = await db.BankAntraege.CountAsync(a => a.Status == BankAntragStatus.Offen && a.AntragstellerUserId != userId &&
                (admin || (a.Konto != null && a.Konto.GuildId != null && gilden.Contains(a.Konto.GuildId.Value))));
            var nachrichten = await db.BankNachrichten.CountAsync(n => !n.Gelesen &&
                (n.UserId == userId || (n.CharacterId != null && chars.Contains(n.CharacterId.Value))));
            return freigaben + nachrichten;
        }

        public async Task BriefSendenAsync(IEnumerable<int> charakterIds, string betreff, string text)
        {
            var ids = charakterIds.Distinct().ToList();
            foreach (var id in ids)
                _db.BankNachrichten.Add(new BankNachricht { CharacterId = id, Betreff = Kuerzen(betreff, 200), Text = Kuerzen(text, 4000) });
            await _db.SaveChangesAsync();
            var users = await _db.Characters.Where(c => ids.Contains(c.Id) && c.UserId != null).Select(c => c.UserId!).Distinct().ToListAsync();
            foreach (var u in users)
                await _push.SendToUserAsync(u, "KKB · Neuer Brief", betreff, "/App/Bank");
        }
    }
}
