using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Suendenbock_App.Data;
using Suendenbock_App.Models.Domain;
using Suendenbock_App.Models.Domain.Bank;
using Suendenbock_App.Services;

namespace Suendenbock_App.Controllers
{
    /// <summary>
    /// KKB – Kaiserliche Kronenbank. JSON-Schnittstelle für den Bank-Tab der App
    /// (/App/Bank) und die Bank-Verwaltung auf der Website (/Bank/Verwaltung).
    /// </summary>
    [Authorize]
    [ApiController]
    [Route("api/bank")]
    [AutoValidateAntiforgeryToken]
    public class BankApiController : ControllerBase
    {
        private const string UnlockCookie = "kkb_ul";

        private readonly ApplicationDbContext _db;
        private readonly BankService _bank;
        private readonly UserManager<ApplicationUser> _users;
        private readonly IDataProtector _protector;

        public BankApiController(ApplicationDbContext db, BankService bank, UserManager<ApplicationUser> users, IDataProtectionProvider dp)
        {
            _db = db;
            _bank = bank;
            _users = users;
            _protector = dp.CreateProtector("KKB.Entsperrt");
        }

        private string UserId => _users.GetUserId(User) ?? "";
        private bool IstAdmin => User.IsInRole("Gott");

        // ================================================================
        // Kontext des Logins
        // ================================================================

        private sealed class Kontext
        {
            public List<Character> Charaktere = new();
            public List<int> Gilden = new();
            public List<BankKonto> Konten = new();
            public HashSet<int> Entsperrt = new();
            public Character? Als;
            public string Name = "";
            public bool Gesperrt(BankKonto k) => !string.IsNullOrEmpty(k.PasswortHash) && !Entsperrt.Contains(k.Id);
        }

        private async Task<Kontext> LadeAsync(int? als = null)
        {
            var c = new Kontext();
            c.Charaktere = await _bank.MeineCharaktereAsync(UserId);
            c.Gilden = await _bank.MeineGildenAsync(c.Charaktere.Select(x => x.Id));
            c.Konten = await _bank.SichtbareKontenAsync(c.Charaktere.Select(x => x.Id), c.Gilden);
            c.Entsperrt = LeseEntsperrt();
            c.Als = c.Charaktere.FirstOrDefault(x => x.Id == als) ?? c.Charaktere.FirstOrDefault();
            c.Name = c.Als != null ? BankService.VollerName(c.Als) : (User.Identity?.Name ?? "Spielleitung").Split('@')[0];
            return c;
        }

        private HashSet<int> LeseEntsperrt()
        {
            try
            {
                if (Request.Cookies.TryGetValue(UnlockCookie, out var v) && !string.IsNullOrEmpty(v))
                {
                    var teile = _protector.Unprotect(v).Split('|');
                    if (teile.Length == 2 && teile[0] == UserId)
                        return teile[1].Split(',', StringSplitOptions.RemoveEmptyEntries).Select(int.Parse).ToHashSet();
                }
            }
            catch { /* ungültiges Cookie: alles gesperrt */ }
            return new HashSet<int>();
        }

        private void SchreibeEntsperrt(HashSet<int> ids)
        {
            Response.Cookies.Append(UnlockCookie, _protector.Protect($"{UserId}|{string.Join(',', ids)}"),
                new CookieOptions { HttpOnly = true, Secure = Request.IsHttps, SameSite = SameSiteMode.Lax, IsEssential = true });
        }

        private static IActionResult Fehler(string text) => new BadRequestObjectResult(new { fehler = text });
        private static string Th(decimal d) => BankService.Th(d);

        // ================================================================
        // Zustand für den Bank-Tab
        // ================================================================

        [HttpGet("zustand")]
        public async Task<IActionResult> Zustand([FromQuery] int? als)
        {
            var c = await LadeAsync(als);
            var datum = await _bank.SpieldatumAsync();
            var kontoIds = c.Konten.Select(k => k.Id).ToList();
            var gildenKonten = c.Konten.Where(k => k.Art == BankKontoart.Gildenkonto).Select(k => k.Id).ToList();

            var antraege = await _db.BankAntraege
                .Where(a => a.Status == BankAntragStatus.Offen && (gildenKonten.Contains(a.KontoId) || a.AntragstellerUserId == UserId))
                .OrderBy(a => a.ErstelltAm).ToListAsync();
            var reserviert = antraege.Where(a => a.Art == BankAntragArt.Auszahlung).GroupBy(a => a.KontoId).ToDictionary(g => g.Key, g => g.Sum(a => a.Betrag));

            var kategorien = await _db.BankKategorien.Where(k => kontoIds.Contains(k.KontoId)).ToListAsync();
            var charIds = c.Charaktere.Select(x => x.Id).ToList();
            var nachrichten = await _db.BankNachrichten
                .Where(n => n.UserId == UserId || (n.CharacterId != null && charIds.Contains(n.CharacterId.Value)))
                .OrderByDescending(n => n.Id).Take(50).ToListAsync();
            var gelesen = await _db.BankBriefeGelesen.Where(g => g.UserId == UserId).Select(g => g.BriefKey).ToListAsync();

            // Für „Auszahlen“: alle offenen Konten (ohne Gildenkonten), nur Name, kein Stand
            var zielKonten = gildenKonten.Count == 0 ? new List<BankKonto>() : await _db.BankKonten
                .Include(k => k.Inhaber).ThenInclude(i => i.Character)
                .Where(k => !k.Geschlossen && k.Art != BankKontoart.Gildenkonto).ToListAsync();
            var ziele = zielKonten
                .Select(k => new { id = k.Id, name = BankService.KontoName(k), inhaber = BankService.Inhabername(k), nr = k.Kontonummer })
                .OrderBy(x => x.inhaber).ToList();

            var guildNamen = await _db.Guilds.Where(g => c.Gilden.Contains(g.Id)).ToDictionaryAsync(g => g.Id, g => g.Name);

            var konten = c.Konten
                .OrderBy(k => k.Art == BankKontoart.Gildenkonto ? 0 : k.Art == BankKontoart.Dienstkonto ? 1 : 2)
                .Select(k =>
                {
                    var gesperrt = c.Gesperrt(k);
                    var buch = gesperrt ? new List<BankBuchung>() : k.Buchungen.OrderBy(b => b.Id).ToList();
                    var gname = k.GuildId != null && guildNamen.TryGetValue(k.GuildId.Value, out var gn) ? gn + " Gilde" : "Gildenkonto";
                    return new
                    {
                        id = k.Id,
                        art = k.Art.ToString(),
                        gilde = k.Art == BankKontoart.Gildenkonto,
                        name = k.Art == BankKontoart.Gildenkonto ? gname : k.Art.ToString(),
                        voll = k.Art == BankKontoart.Gildenkonto ? gname : BankService.KontoName(k),
                        inhaber = k.Art == BankKontoart.Gildenkonto ? gname : BankService.Inhabername(k),
                        nr = k.Kontonummer,
                        innung = k.Innung,
                        innungName = BankService.Innungen.TryGetValue(k.Innung, out var inn) ? inn : null,
                        anm = k.Anmerkung,
                        gesperrt,
                        pro = k.ProAbo,
                        spar = gesperrt ? 0 : k.Sparbetrag,
                        hatPw = !string.IsNullOrEmpty(k.PasswortHash),
                        saldo = gesperrt ? 0 : BankService.Saldo(k),
                        reserviert = reserviert.TryGetValue(k.Id, out var r) ? r : 0m,
                        buchungen = buch.Select(b => new { id = b.Id, t = b.Text, b = b.Betrag, e = b.Einnahme }),
                        dauerauftraege = gesperrt ? null : k.Dauerauftraege.OrderBy(d => d.Id).Select(d => new
                        {
                            id = d.Id, e = d.Empfaenger, iban = d.EmpfaengerIban, b = d.Betrag, dat = d.Datum ?? "", @ref = d.Referenz ?? "",
                            iv = d.Jaehrlich ? "J" : "M", tag = d.Tag
                        }),
                        kat = kategorien.Where(x => x.KontoId == k.Id).ToDictionary(x => (x.Einnahme ? "in|" : "out|") + x.Text, x => x.Kategorie)
                    };
                }).ToList();

            return Ok(new
            {
                ich = new
                {
                    name = c.Name,
                    vorname = c.Als?.Vorname ?? c.Name,
                    als = c.Als?.Id,
                    charaktere = c.Charaktere.Select(x => new { id = x.Id, name = BankService.VollerName(x) }),
                    admin = IstAdmin,
                    mitglied = gildenKonten.Count > 0
                },
                datum = new { d = datum.Tag, m = datum.Monat, y = datum.Jahr },
                konten,
                antraege = antraege.Select(a => new
                {
                    id = a.Id, konto = a.KontoId, art = a.Art.ToString(), von = a.AntragstellerName, mein = a.AntragstellerUserId == UserId,
                    text = BankService.AntragText(a), betrag = a.Betrag
                }),
                nachrichten = nachrichten.Select(n => new { id = n.Id, t = n.Betreff, text = n.Text, gelesen = n.Gelesen, ok = n.Positiv }),
                briefeGelesen = gelesen,
                ziele,
                max = BankService.MaxDauerauftraege
            });
        }

        // ================================================================
        // Aktionen der Spieler
        // ================================================================

        public record EntsperrenDto(int KontoId, string Passwort);

        [HttpPost("entsperren")]
        public async Task<IActionResult> Entsperren(EntsperrenDto dto)
        {
            var c = await LadeAsync();
            var k = c.Konten.FirstOrDefault(x => x.Id == dto.KontoId);
            if (k == null) return NotFound();
            if (!_bank.PasswortPasst(k, dto.Passwort ?? "")) return Fehler("Das Passwort stimmt nicht.");
            c.Entsperrt.Add(k.Id);
            SchreibeEntsperrt(c.Entsperrt);
            return Ok();
        }

        public record UmbuchenDto(int Von, int An, decimal Betrag, int? Als);

        /// <summary>Zwischen eigenen Konten oder Einzahlung aufs Gildenkonto (ohne Freigabe)</summary>
        [HttpPost("umbuchen")]
        public async Task<IActionResult> Umbuchen(UmbuchenDto dto)
        {
            var c = await LadeAsync(dto.Als);
            var von = c.Konten.FirstOrDefault(k => k.Id == dto.Von && k.Art != BankKontoart.Gildenkonto);
            var an = c.Konten.FirstOrDefault(k => k.Id == dto.An);
            if (von == null || an == null || von.Id == an.Id) return Fehler("Bitte zwei eigene Konten wählen.");
            if (c.Gesperrt(von)) return Fehler("Das Konto ist gesperrt.");
            if (dto.Betrag <= 0) return Fehler("Bitte einen Betrag größer als 0 angeben.");
            if (dto.Betrag > await _bank.VerfuegbarAsync(von)) return Fehler("So viel liegt nicht auf dem Konto.");

            if (an.Art == BankKontoart.Gildenkonto)
            {
                await _bank.BuchenAsync(von.Id, $"Bareinzahlung an {BankService.KontoName(an)}", dto.Betrag, false, UserId);
                await _bank.BuchenAsync(an.Id, $"Bareinzahlung {c.Als?.Vorname ?? c.Name}", dto.Betrag, true, UserId);
            }
            else
            {
                await _bank.BuchenAsync(von.Id, $"Umbuchung an {BankService.KontoName(an)}", dto.Betrag, false, UserId);
                await _bank.BuchenAsync(an.Id, $"Umbuchung von {BankService.KontoName(von)}", dto.Betrag, true, UserId);
            }
            await _db.SaveChangesAsync();
            return Ok();
        }

        public record AuszahlungDto(int KontoId, int? Ziel, string? Name, string? Iban, decimal Betrag, string? Zweck, int? Als);

        /// <summary>Auszahlung vom Gildenkonto: nur als Antrag, ein anderes Mitglied muss bestätigen</summary>
        [HttpPost("auszahlung")]
        public async Task<IActionResult> Auszahlung(AuszahlungDto dto)
        {
            var c = await LadeAsync(dto.Als);
            var k = c.Konten.FirstOrDefault(x => x.Id == dto.KontoId && x.Art == BankKontoart.Gildenkonto);
            if (k == null) return Fehler("Nur Gildenmitglieder können vom Gildenkonto auszahlen.");
            if (c.Gesperrt(k)) return Fehler("Das Gildenkonto ist gesperrt.");
            if (dto.Betrag <= 0) return Fehler("Bitte einen Betrag größer als 0 angeben.");
            if (dto.Betrag > await _bank.VerfuegbarAsync(k)) return Fehler("So viel ist auf dem Gildenkonto nicht verfügbar.");

            string zielName;
            if (dto.Ziel != null)
            {
                var ziel = await _db.BankKonten.Include(x => x.Inhaber).ThenInclude(i => i.Character)
                    .FirstOrDefaultAsync(x => x.Id == dto.Ziel && !x.Geschlossen && x.Art != BankKontoart.Gildenkonto);
                if (ziel == null) return Fehler("Das Zielkonto gibt es nicht.");
                zielName = BankService.KontoName(ziel);
            }
            else
            {
                if (string.IsNullOrWhiteSpace(dto.Name) || string.IsNullOrWhiteSpace(dto.Iban)) return Fehler("Bitte Empfänger und IBAN angeben.");
                zielName = $"{dto.Name!.Trim()} ({dto.Iban!.Trim()})";
            }

            await _bank.AntragStellenAsync(new BankAntrag
            {
                KontoId = k.Id, Art = BankAntragArt.Auszahlung, Betrag = dto.Betrag, ZielKontoId = dto.Ziel,
                ZielName = BankService.Kuerzen(zielName, 200), Zweck = BankService.Kuerzen(dto.Zweck, 300),
                AntragstellerUserId = UserId, AntragstellerCharacterId = c.Als?.Id, AntragstellerName = c.Name
            });
            return Ok();
        }

        public record EntscheidenDto(bool Ok, int? Als);

        [HttpPost("antrag/{id:int}/entscheiden")]
        public async Task<IActionResult> Entscheiden(int id, EntscheidenDto dto)
        {
            var c = await LadeAsync(dto.Als);
            var a = await _db.BankAntraege.FirstOrDefaultAsync(x => x.Id == id);
            if (a == null) return NotFound();
            var darf = IstAdmin || c.Konten.Any(k => k.Id == a.KontoId && k.Art == BankKontoart.Gildenkonto);
            if (!darf) return Fehler("Nur Gildenmitglieder können Anträge bestätigen.");
            var fehler = await _bank.EntscheidenAsync(id, dto.Ok, UserId, c.Name);
            return fehler == null ? Ok() : Fehler(fehler);
        }

        [HttpPost("antrag/{id:int}/zurueckziehen")]
        public async Task<IActionResult> Zurueckziehen(int id)
        {
            var a = await _db.BankAntraege.FirstOrDefaultAsync(x => x.Id == id && x.AntragstellerUserId == UserId && x.Status == BankAntragStatus.Offen);
            if (a == null) return NotFound();
            a.Status = BankAntragStatus.Zurueckgezogen;
            await _db.SaveChangesAsync();
            return Ok();
        }

        public record DauerauftragDto(int KontoId, int? Id, string E, string Iban, decimal B, string? Dat, string? Ref, string Iv, int Tag, int? Als);

        /// <summary>Anlegen oder ändern. Beim Gildenkonto entsteht ein Antrag.</summary>
        [HttpPost("dauerauftrag")]
        public async Task<IActionResult> Dauerauftrag(DauerauftragDto dto)
        {
            var c = await LadeAsync(dto.Als);
            var k = c.Konten.FirstOrDefault(x => x.Id == dto.KontoId);
            if (k == null) return NotFound();
            if (c.Gesperrt(k)) return Fehler("Das Konto ist gesperrt.");
            if (string.IsNullOrWhiteSpace(dto.E) || string.IsNullOrWhiteSpace(dto.Iban)) return Fehler("Bitte Empfänger und IBAN angeben.");
            if (dto.B <= 0) return Fehler("Bitte einen Betrag größer als 0 angeben.");

            var daten = new BankService.DauerauftragDaten(dto.E.Trim(), dto.Iban.Trim(), dto.B, dto.Dat?.Trim(), dto.Ref?.Trim(), dto.Iv == "J", Math.Clamp(dto.Tag, 1, 28));
            var vorhanden = dto.Id == null ? null : k.Dauerauftraege.FirstOrDefault(d => d.Id == dto.Id);
            if (dto.Id != null && vorhanden == null) return NotFound();
            if (vorhanden == null && k.Dauerauftraege.Count >= BankService.MaxDauerauftraege) return Fehler("Derzeit sind maximal 10 Daueraufträge möglich.");

            if (k.Art == BankKontoart.Gildenkonto)
            {
                await _bank.AntragStellenAsync(new BankAntrag
                {
                    KontoId = k.Id,
                    Art = vorhanden == null ? BankAntragArt.DauerauftragNeu : BankAntragArt.DauerauftragAendern,
                    DauerauftragId = vorhanden?.Id,
                    DauerauftragDaten = BankService.Json(daten),
                    DauerauftragAlt = vorhanden == null ? null : BankService.Json(BankService.AusDauerauftrag(vorhanden)),
                    Betrag = dto.B,
                    AntragstellerUserId = UserId, AntragstellerCharacterId = c.Als?.Id, AntragstellerName = c.Name
                });
                return Ok(new { antrag = true });
            }

            if (vorhanden == null)
            {
                var neu = new BankDauerauftrag { KontoId = k.Id };
                BankService.Uebernehmen(neu, daten);
                _db.BankDauerauftraege.Add(neu);
            }
            else BankService.Uebernehmen(vorhanden, daten);
            await _db.SaveChangesAsync();
            return Ok(new { antrag = false });
        }

        public record AlsDto(int? Als);

        [HttpPost("dauerauftrag/{id:int}/loeschen")]
        public async Task<IActionResult> DauerauftragLoeschen(int id, AlsDto dto)
        {
            var c = await LadeAsync(dto.Als);
            var k = c.Konten.FirstOrDefault(x => x.Dauerauftraege.Any(d => d.Id == id));
            if (k == null) return NotFound();
            if (c.Gesperrt(k)) return Fehler("Das Konto ist gesperrt.");
            var da = k.Dauerauftraege.First(d => d.Id == id);

            if (k.Art == BankKontoart.Gildenkonto)
            {
                await _bank.AntragStellenAsync(new BankAntrag
                {
                    KontoId = k.Id, Art = BankAntragArt.DauerauftragLoeschen, DauerauftragId = da.Id,
                    DauerauftragDaten = BankService.Json(BankService.AusDauerauftrag(da)), Betrag = da.Betrag,
                    AntragstellerUserId = UserId, AntragstellerCharacterId = c.Als?.Id, AntragstellerName = c.Name
                });
                return Ok(new { antrag = true });
            }
            _db.BankDauerauftraege.Remove(da);
            await _db.SaveChangesAsync();
            return Ok(new { antrag = false });
        }

        public record ProDto(bool Aktiv);

        [HttpPost("konto/{id:int}/pro")]
        public async Task<IActionResult> Pro(int id, ProDto dto)
        {
            var c = await LadeAsync();
            var k = c.Konten.FirstOrDefault(x => x.Id == id);
            if (k == null) return NotFound();
            if (c.Gesperrt(k)) return Fehler("Das Konto ist gesperrt.");
            k.ProAbo = dto.Aktiv;
            if (!dto.Aktiv) { k.Sparbetrag = 0; k.PasswortHash = null; }
            await _db.SaveChangesAsync();
            return Ok();
        }

        public record SparDto(decimal Betrag, bool Ein);

        [HttpPost("konto/{id:int}/spar")]
        public async Task<IActionResult> Spar(int id, SparDto dto)
        {
            var c = await LadeAsync();
            var k = c.Konten.FirstOrDefault(x => x.Id == id);
            if (k == null) return NotFound();
            if (c.Gesperrt(k) || !k.ProAbo) return Fehler("Das Sparkonto gibt es nur mit dem Pro-Abo.");
            if (dto.Betrag <= 0) return Fehler("Bitte einen Betrag größer als 0 angeben.");
            if (dto.Ein && dto.Betrag > await _bank.VerfuegbarAsync(k)) return Fehler("So viel liegt nicht auf dem Konto.");
            if (!dto.Ein && dto.Betrag > k.Sparbetrag) return Fehler("So viel liegt nicht im Sparkonto.");
            k.Sparbetrag += dto.Ein ? dto.Betrag : -dto.Betrag;
            await _db.SaveChangesAsync();
            return Ok();
        }

        public record PasswortDto(string? Passwort);

        [HttpPost("konto/{id:int}/passwort")]
        public async Task<IActionResult> Passwort(int id, PasswortDto dto)
        {
            var c = await LadeAsync();
            var k = c.Konten.FirstOrDefault(x => x.Id == id);
            if (k == null) return NotFound();
            if (c.Gesperrt(k) || !k.ProAbo) return Fehler("Ein Passwort gibt es nur mit dem Pro-Abo.");
            if (string.IsNullOrEmpty(dto.Passwort)) k.PasswortHash = null;
            else
            {
                if (dto.Passwort.Length < 4) return Fehler("Mindestens 4 Zeichen.");
                k.PasswortHash = _bank.PasswortHash(k, dto.Passwort);
                c.Entsperrt.Add(k.Id);
                SchreibeEntsperrt(c.Entsperrt);
            }
            await _db.SaveChangesAsync();
            return Ok();
        }

        public record KategorieDto(int KontoId, bool Ein, string Text, string? Kategorie);

        [HttpPost("kategorie")]
        public async Task<IActionResult> Kategorie(KategorieDto dto)
        {
            var c = await LadeAsync();
            if (!c.Konten.Any(k => k.Id == dto.KontoId)) return NotFound();
            var text = BankService.Kuerzen(dto.Text, 300);
            var vorhanden = await _db.BankKategorien.FirstOrDefaultAsync(x => x.KontoId == dto.KontoId && x.Einnahme == dto.Ein && x.Text == text);
            if (string.IsNullOrEmpty(dto.Kategorie)) { if (vorhanden != null) _db.BankKategorien.Remove(vorhanden); }
            else if (vorhanden != null) vorhanden.Kategorie = BankService.Kuerzen(dto.Kategorie, 40);
            else _db.BankKategorien.Add(new BankKategorie { KontoId = dto.KontoId, Einnahme = dto.Ein, Text = text, Kategorie = BankService.Kuerzen(dto.Kategorie, 40) });
            await _db.SaveChangesAsync();
            return Ok();
        }

        public record GelesenDto(string? Brief, int? Nachricht);

        [HttpPost("gelesen")]
        public async Task<IActionResult> Gelesen(GelesenDto dto)
        {
            if (!string.IsNullOrEmpty(dto.Brief) && dto.Brief.Length <= 40 &&
                !await _db.BankBriefeGelesen.AnyAsync(g => g.UserId == UserId && g.BriefKey == dto.Brief))
                _db.BankBriefeGelesen.Add(new BankBriefGelesen { UserId = UserId, BriefKey = dto.Brief });

            if (dto.Nachricht != null)
            {
                var chars = await _db.Characters.Where(x => x.UserId == UserId).Select(x => x.Id).ToListAsync();
                var n = await _db.BankNachrichten.FirstOrDefaultAsync(x => x.Id == dto.Nachricht &&
                    (x.UserId == UserId || (x.CharacterId != null && chars.Contains(x.CharacterId.Value))));
                if (n != null) n.Gelesen = true;
            }
            await _db.SaveChangesAsync();
            return Ok();
        }

        // ================================================================
        // Spielleitung (Rolle „Gott“): App-Schnellzugriff und Website
        // ================================================================

        [HttpGet("admin/zustand")]
        [Authorize(Roles = "Gott")]
        public async Task<IActionResult> AdminZustand()
        {
            var konten = await _db.BankKonten
                .Include(k => k.Inhaber).ThenInclude(i => i.Character)
                .Include(k => k.Guild)
                .Include(k => k.Buchungen)
                .Include(k => k.Dauerauftraege)
                .AsSplitQuery().ToListAsync();
            var antraege = await _db.BankAntraege.Where(a => a.Status == BankAntragStatus.Offen).OrderBy(a => a.ErstelltAm).ToListAsync();
            var reserviert = antraege.Where(a => a.Art == BankAntragArt.Auszahlung).GroupBy(a => a.KontoId).ToDictionary(g => g.Key, g => g.Sum(a => a.Betrag));
            var datum = await _bank.SpieldatumAsync();
            var faellig = await _bank.FaelligeAsync();
            var stornierte = konten.SelectMany(k => k.Buchungen).Where(b => b.StornoVonId != null).Select(b => b.StornoVonId!.Value).ToHashSet();
            var charaktere = await _db.Characters.OrderBy(c => c.Vorname).ThenBy(c => c.Nachname)
                .Select(c => new { id = c.Id, name = (c.Vorname + " " + c.Nachname).Trim(), mitSpieler = c.UserId != null }).ToListAsync();

            string Name(BankKonto k) => k.Art == BankKontoart.Gildenkonto ? BankService.Inhabername(k) : BankService.KontoName(k);

            return Ok(new
            {
                datum = new { d = datum.Tag, m = datum.Monat, y = datum.Jahr },
                faellig = new { anzahl = faellig.Count, summe = faellig.Sum(f => f.Betrag) },
                innungen = BankService.Innungen,
                charaktere,
                konten = konten
                    .OrderBy(k => k.Art == BankKontoart.Gildenkonto ? 0 : 1).ThenBy(k => BankService.Inhabername(k))
                    .Select(k => new
                    {
                        id = k.Id, art = k.Art.ToString(), name = Name(k), inhaberName = BankService.Inhabername(k),
                        inhaber = k.Inhaber.Select(i => i.CharacterId), hinweis = k.Inhaber.Count == 0 ? k.InhaberHinweis : null,
                        nr = k.Kontonummer, innung = k.Innung, anm = k.Anmerkung, geschlossen = k.Geschlossen,
                        saldo = BankService.Saldo(k), spar = k.Sparbetrag, reserviert = reserviert.TryGetValue(k.Id, out var r) ? r : 0m,
                        dauerauftraege = k.Dauerauftraege.Select(d => new { id = d.Id, e = d.Empfaenger, @ref = d.Referenz, b = d.Betrag, iv = d.Jaehrlich ? "J" : "M", tag = d.Tag })
                    }),
                journal = konten.SelectMany(k => k.Buchungen.Select(b => new
                    {
                        id = b.Id, konto = k.Id, kontoName = Name(k), t = b.Text, b = b.Betrag, e = b.Einnahme,
                        datum = b.Spieldatum, storniert = stornierte.Contains(b.Id), storno = b.StornoVonId != null
                    }))
                    .OrderByDescending(b => b.id).Take(500),
                antraege = antraege.Select(a => new { id = a.Id, konto = a.KontoId, von = a.AntragstellerName, mein = false, text = BankService.AntragText(a), betrag = a.Betrag })
            });
        }

        public record AdminBuchungDto(int KontoId, bool Ein, decimal Betrag, string Text);

        [HttpPost("admin/buchung")]
        [Authorize(Roles = "Gott")]
        public async Task<IActionResult> AdminBuchung(AdminBuchungDto dto)
        {
            if (!await _db.BankKonten.AnyAsync(k => k.Id == dto.KontoId)) return NotFound();
            if (dto.Betrag <= 0) return Fehler("Bitte einen Betrag größer als 0 angeben.");
            if (string.IsNullOrWhiteSpace(dto.Text)) return Fehler("Bitte einen Buchungstext angeben.");
            await _bank.BuchenAsync(dto.KontoId, dto.Text.Trim(), dto.Betrag, dto.Ein, UserId);
            await _db.SaveChangesAsync();
            return Ok();
        }

        public record AdminUeberweisungDto(int Von, int An, decimal Betrag, string? Text);

        [HttpPost("admin/ueberweisung")]
        [Authorize(Roles = "Gott")]
        public async Task<IActionResult> AdminUeberweisung(AdminUeberweisungDto dto)
        {
            var von = await _db.BankKonten.Include(k => k.Inhaber).ThenInclude(i => i.Character).Include(k => k.Guild).Include(k => k.Buchungen).FirstOrDefaultAsync(k => k.Id == dto.Von);
            var an = await _db.BankKonten.Include(k => k.Inhaber).ThenInclude(i => i.Character).Include(k => k.Guild).FirstOrDefaultAsync(k => k.Id == dto.An);
            if (von == null || an == null || von.Id == an.Id) return Fehler("Bitte zwei verschiedene Konten wählen.");
            if (dto.Betrag <= 0) return Fehler("Bitte einen Betrag größer als 0 angeben.");
            if (dto.Betrag > await _bank.VerfuegbarAsync(von)) return Fehler("So viel liegt nicht auf dem Konto.");
            var zweck = string.IsNullOrWhiteSpace(dto.Text) ? "" : ": " + dto.Text.Trim();
            string N(BankKonto k) => k.Art == BankKontoart.Gildenkonto ? BankService.Inhabername(k) : BankService.KontoName(k);
            await _bank.BuchenAsync(von.Id, $"Überweisung an {N(an)}{zweck}", dto.Betrag, false, UserId);
            await _bank.BuchenAsync(an.Id, $"Überweisung von {N(von)}{zweck}", dto.Betrag, true, UserId);
            await _db.SaveChangesAsync();
            return Ok();
        }

        [HttpPost("admin/storno/{id:int}")]
        [Authorize(Roles = "Gott")]
        public async Task<IActionResult> AdminStorno(int id)
        {
            var b = await _db.BankBuchungen.FirstOrDefaultAsync(x => x.Id == id);
            if (b == null) return NotFound();
            if (b.StornoVonId != null || await _db.BankBuchungen.AnyAsync(x => x.StornoVonId == id)) return Fehler("Diese Buchung ist schon storniert.");
            await _bank.BuchenAsync(b.KontoId, "Storno: " + b.Text, b.Betrag, !b.Einnahme, UserId, b.Id);
            await _db.SaveChangesAsync();
            return Ok();
        }

        [HttpPost("admin/ausfuehren")]
        [Authorize(Roles = "Gott")]
        public async Task<IActionResult> AdminAusfuehren()
        {
            var n = await _bank.DauerauftraegeAusfuehrenAsync(UserId);
            return Ok(new { anzahl = n });
        }

        [HttpPost("admin/dauerauftrag/{id:int}/loeschen")]
        [Authorize(Roles = "Gott")]
        public async Task<IActionResult> AdminDauerauftragLoeschen(int id)
        {
            var da = await _db.BankDauerauftraege.FirstOrDefaultAsync(x => x.Id == id);
            if (da == null) return NotFound();
            _db.BankDauerauftraege.Remove(da);
            await _db.SaveChangesAsync();
            return Ok();
        }

        public record AdminKontoDto(string Art, string Innung, List<int> Inhaber, string? Anmerkung, decimal Anfang);

        [HttpPost("admin/konto")]
        [Authorize(Roles = "Gott")]
        public async Task<IActionResult> AdminKonto(AdminKontoDto dto)
        {
            if (!Enum.TryParse<BankKontoart>(dto.Art, out var art) || art == BankKontoart.Gildenkonto) return Fehler("Bitte eine Kontoart wählen.");
            if (string.IsNullOrWhiteSpace(dto.Innung) || dto.Innung.Length > 10) return Fehler("Bitte eine Innung wählen.");
            var inhaber = (dto.Inhaber ?? new()).Distinct().ToList();
            if (inhaber.Count == 0) return Fehler("Bitte mindestens einen Inhaber wählen.");
            if (await _db.Characters.CountAsync(c => inhaber.Contains(c.Id)) != inhaber.Count) return Fehler("Unbekannter Charakter.");
            if (dto.Anfang < 0) return Fehler("Der Anfangsbestand darf nicht negativ sein.");

            string nummer;
            do
            {
                var z = Random.Shared.NextInt64(0, 10_000_000_000).ToString("D10");
                nummer = $"{z[..4]} {z[4..7]} {z[7..9]}";
            } while (await _db.BankKonten.AnyAsync(k => k.Innung == dto.Innung && k.Nummer == nummer));

            var konto = new BankKonto
            {
                Art = art, Innung = dto.Innung.Trim(), Nummer = nummer,
                Anmerkung = BankService.Kuerzen(string.IsNullOrWhiteSpace(dto.Anmerkung)
                    ? (inhaber.Count > 1 ? "Verknüpftes Konto" : BankService.Innungen.GetValueOrDefault(dto.Innung.Trim())) : dto.Anmerkung, 100),
                Inhaber = inhaber.Select(i => new BankKontoInhaber { CharacterId = i }).ToList()
            };
            _db.BankKonten.Add(konto);
            await _db.SaveChangesAsync();
            if (dto.Anfang > 0)
            {
                await _bank.BuchenAsync(konto.Id, "Anfangsbestand", dto.Anfang, true, UserId);
                await _db.SaveChangesAsync();
            }
            return Ok(new { nr = konto.Kontonummer });
        }

        public record AdminInhaberDto(List<int> Inhaber);

        [HttpPost("admin/konto/{id:int}/inhaber")]
        [Authorize(Roles = "Gott")]
        public async Task<IActionResult> AdminInhaber(int id, AdminInhaberDto dto)
        {
            var k = await _db.BankKonten.Include(x => x.Inhaber).FirstOrDefaultAsync(x => x.Id == id);
            if (k == null) return NotFound();
            if (k.Art == BankKontoart.Gildenkonto) return Fehler("Das Gildenkonto gehört der Gilde, nicht einzelnen Charakteren.");
            var ids = (dto.Inhaber ?? new()).Distinct().ToList();
            if (await _db.Characters.CountAsync(c => ids.Contains(c.Id)) != ids.Count) return Fehler("Unbekannter Charakter.");
            _db.BankKontoInhaber.RemoveRange(k.Inhaber.Where(i => !ids.Contains(i.CharacterId)));
            foreach (var cid in ids.Where(cid => k.Inhaber.All(i => i.CharacterId != cid)))
                k.Inhaber.Add(new BankKontoInhaber { CharacterId = cid });
            await _db.SaveChangesAsync();
            return Ok();
        }

        public record AdminSchliessenDto(bool Geschlossen);

        [HttpPost("admin/konto/{id:int}/schliessen")]
        [Authorize(Roles = "Gott")]
        public async Task<IActionResult> AdminSchliessen(int id, AdminSchliessenDto dto)
        {
            var k = await _db.BankKonten.Include(x => x.Buchungen).FirstOrDefaultAsync(x => x.Id == id);
            if (k == null) return NotFound();
            if (dto.Geschlossen && (BankService.Saldo(k) != 0 || k.Sparbetrag != 0))
                return Fehler($"Das Konto hat noch {Th(BankService.Saldo(k))}. Bitte erst auf 0 bringen.");
            k.Geschlossen = dto.Geschlossen;
            await _db.SaveChangesAsync();
            return Ok();
        }

        public record AdminBriefDto(string An, string Betreff, string Text);

        [HttpPost("admin/brief")]
        [Authorize(Roles = "Gott")]
        public async Task<IActionResult> AdminBrief(AdminBriefDto dto)
        {
            if (string.IsNullOrWhiteSpace(dto.Betreff) || string.IsNullOrWhiteSpace(dto.Text)) return Fehler("Bitte Betreff und Text angeben.");
            List<int> ids;
            if (dto.An == "alle")
            {
                var gilden = await _db.BankKonten.Where(k => k.Art == BankKontoart.Gildenkonto && k.GuildId != null && !k.Geschlossen).Select(k => k.GuildId!.Value).ToListAsync();
                ids = await _db.BankKontoInhaber.Where(i => i.Konto != null && !i.Konto.Geschlossen).Select(i => i.CharacterId)
                    .Union(_db.CharacterAffiliations.Where(a => a.GuildId != null && gilden.Contains(a.GuildId.Value)).Select(a => a.CharacterId))
                    .ToListAsync();
            }
            else if (int.TryParse(dto.An, out var cid) && await _db.Characters.AnyAsync(c => c.Id == cid)) ids = new() { cid };
            else return Fehler("Bitte einen Empfänger wählen.");
            await _bank.BriefSendenAsync(ids, dto.Betreff.Trim(), dto.Text.Trim());
            return Ok(new { anzahl = ids.Count });
        }
    }
}
