namespace Suendenbock_App.Models.Domain.Bank
{
    // ================================================================
    // KKB – Kaiserliche Kronenbank
    // Konten gehören Charakteren (nicht Logins). Wer sich anmeldet, sieht die
    // Konten seiner Charaktere und – wenn einer davon in der Gilde ist – das Gildenkonto.
    // ================================================================

    public enum BankKontoart
    {
        Gildenkonto = 0,
        Dienstkonto = 1,   // = Arbeitskonto
        Ehekonto = 2,      // = Privatkonto, gehört beiden Partnern
        Familienkonto = 3  // = Privatkonto
    }

    public class BankKonto
    {
        public int Id { get; set; }

        /// <summary>Innungscode, z. B. "3310" (1. Infanterie KH). Kontonummer = Innung + Nummer.</summary>
        public string Innung { get; set; } = string.Empty;

        /// <summary>z. B. "0100 772 81"</summary>
        public string Nummer { get; set; } = string.Empty;

        public BankKontoart Art { get; set; }

        /// <summary>z. B. "1. Infanterie KH" oder "Verknüpftes Konto"</summary>
        public string? Anmerkung { get; set; }

        /// <summary>Nur beim Gildenkonto: zu welcher Gilde es gehört (Mitglieder sehen es)</summary>
        public int? GuildId { get; set; }
        public Guild? Guild { get; set; }

        /// <summary>Inhaber laut Bank-Blatt, solange noch kein Charakter zugeordnet ist</summary>
        public string? InhaberHinweis { get; set; }

        public bool Geschlossen { get; set; }

        // Pro-Abo (aus dem Brief "Kontoführungsgebühren")
        public bool ProAbo { get; set; }
        public decimal Sparbetrag { get; set; }
        public string? PasswortHash { get; set; }

        public DateTime ErstelltAm { get; set; } = DateTime.Now;

        public List<BankKontoInhaber> Inhaber { get; set; } = new();
        public List<BankBuchung> Buchungen { get; set; } = new();
        public List<BankDauerauftrag> Dauerauftraege { get; set; } = new();

        public string Kontonummer => $"{Innung} {Nummer}".Trim();
    }

    public class BankKontoInhaber
    {
        public int Id { get; set; }
        public int KontoId { get; set; }
        public BankKonto? Konto { get; set; }
        public int CharacterId { get; set; }
        public Character? Character { get; set; }
    }

    public class BankBuchung
    {
        public int Id { get; set; }
        public int KontoId { get; set; }
        public BankKonto? Konto { get; set; }

        /// <summary>Immer positiv; Richtung steht in Einnahme</summary>
        public decimal Betrag { get; set; }
        public bool Einnahme { get; set; }
        public string Text { get; set; } = string.Empty;

        /// <summary>Spieldatum der Buchung, z. B. "1.12.1618" (optional)</summary>
        public string? Spieldatum { get; set; }

        public DateTime ErstelltAm { get; set; } = DateTime.Now;
        public string? ErstelltVonUserId { get; set; }

        /// <summary>Gesetzt, wenn diese Buchung eine andere storniert</summary>
        public int? StornoVonId { get; set; }
    }

    public class BankDauerauftrag
    {
        public int Id { get; set; }
        public int KontoId { get; set; }
        public BankKonto? Konto { get; set; }

        public string Empfaenger { get; set; } = string.Empty;
        public string EmpfaengerIban { get; set; } = string.Empty;
        public decimal Betrag { get; set; }
        /// <summary>Überweisungsdatum (Spieldatum), z. B. "04.11.1618"</summary>
        public string? Datum { get; set; }
        public string? Referenz { get; set; }
        public bool Jaehrlich { get; set; }
        /// <summary>Überweisungstag im Monat (1–28)</summary>
        public int Tag { get; set; } = 1;
    }

    public enum BankAntragArt
    {
        Auszahlung = 0,
        DauerauftragNeu = 1,
        DauerauftragAendern = 2,
        DauerauftragLoeschen = 3
    }

    public enum BankAntragStatus
    {
        Offen = 0,
        Bestaetigt = 1,
        Abgelehnt = 2,
        Zurueckgezogen = 3
    }

    /// <summary>
    /// Vier-Augen-Prinzip: Geld verlässt das Gildenkonto erst, wenn ein anderes
    /// Gildenmitglied (oder die Spielleitung) bestätigt.
    /// </summary>
    public class BankAntrag
    {
        public int Id { get; set; }
        public int KontoId { get; set; }
        public BankKonto? Konto { get; set; }

        public BankAntragArt Art { get; set; }
        public BankAntragStatus Status { get; set; } = BankAntragStatus.Offen;

        public string AntragstellerUserId { get; set; } = string.Empty;
        public int? AntragstellerCharacterId { get; set; }
        public string AntragstellerName { get; set; } = string.Empty;

        // Auszahlung
        public decimal Betrag { get; set; }
        public int? ZielKontoId { get; set; }
        public string? ZielName { get; set; }
        public string? Zweck { get; set; }

        // Dauerauftrag
        public int? DauerauftragId { get; set; }
        /// <summary>Neue bzw. alte Werte des Dauerauftrags als JSON</summary>
        public string? DauerauftragDaten { get; set; }
        public string? DauerauftragAlt { get; set; }

        public DateTime ErstelltAm { get; set; } = DateTime.Now;
        public string? EntschiedenVonUserId { get; set; }
        public string? EntschiedenVonName { get; set; }
        public DateTime? EntschiedenAm { get; set; }
    }

    /// <summary>Briefe und Benachrichtigungen im Bank-Postfach</summary>
    public class BankNachricht
    {
        public int Id { get; set; }
        /// <summary>Empfänger: ein Charakter (sein Spieler sieht es) …</summary>
        public int? CharacterId { get; set; }
        /// <summary>… oder direkt ein Login</summary>
        public string? UserId { get; set; }
        public string Betreff { get; set; } = string.Empty;
        public string Text { get; set; } = string.Empty;
        public bool Positiv { get; set; }
        public bool Gelesen { get; set; }
        public DateTime ErstelltAm { get; set; } = DateTime.Now;
    }

    /// <summary>Welche festen Briefe (Willkommen, Kontoführungsgebühren) ein Login gelesen hat</summary>
    public class BankBriefGelesen
    {
        public int Id { get; set; }
        public string UserId { get; set; } = string.Empty;
        public string BriefKey { get; set; } = string.Empty;
    }

    /// <summary>Selbst gewähltes Thema für Buchungen mit diesem Text (statt automatisch)</summary>
    public class BankKategorie
    {
        public int Id { get; set; }
        public int KontoId { get; set; }
        public bool Einnahme { get; set; }
        public string Text { get; set; } = string.Empty;
        public string Kategorie { get; set; } = string.Empty;
    }

    /// <summary>Eine Zeile: aktuelles Spieldatum für Daueraufträge</summary>
    public class BankEinstellung
    {
        public int Id { get; set; }
        public int Tag { get; set; } = 1;
        public int Monat { get; set; } = 12;
        public int Jahr { get; set; } = 1618;
    }
}
