using Microsoft.EntityFrameworkCore;
using Suendenbock_App.Models.Domain.Bank;

namespace Suendenbock_App.Data;

/// <summary>
/// KKB-Teil des ApplicationDbContext (Kaiserliche Kronenbank).
/// Konfiguration in BankModellKonfigurieren, Aufruf am Ende von OnModelCreating.
/// </summary>
public partial class ApplicationDbContext
{
    public DbSet<BankKonto> BankKonten => Set<BankKonto>();
    public DbSet<BankKontoInhaber> BankKontoInhaber => Set<BankKontoInhaber>();
    public DbSet<BankBuchung> BankBuchungen => Set<BankBuchung>();
    public DbSet<BankDauerauftrag> BankDauerauftraege => Set<BankDauerauftrag>();
    public DbSet<BankAntrag> BankAntraege => Set<BankAntrag>();
    public DbSet<BankNachricht> BankNachrichten => Set<BankNachricht>();
    public DbSet<BankBriefGelesen> BankBriefeGelesen => Set<BankBriefGelesen>();
    public DbSet<BankKategorie> BankKategorien => Set<BankKategorie>();
    public DbSet<BankEinstellung> BankEinstellungen => Set<BankEinstellung>();

    internal static void BankModellKonfigurieren(ModelBuilder b)
    {
        b.Entity<BankKonto>(e =>
        {
            e.ToTable("BankKonten");
            e.Property(x => x.Innung).HasMaxLength(10).IsRequired();
            e.Property(x => x.Nummer).HasMaxLength(20).IsRequired();
            e.Property(x => x.Anmerkung).HasMaxLength(100);
            e.Property(x => x.InhaberHinweis).HasMaxLength(200);
            e.Property(x => x.PasswortHash).HasMaxLength(200);
            e.Property(x => x.Sparbetrag).HasPrecision(18, 2);
            e.Ignore(x => x.Kontonummer);
            e.HasIndex(x => new { x.Innung, x.Nummer }).IsUnique();
            e.HasOne(x => x.Guild).WithMany().HasForeignKey(x => x.GuildId).OnDelete(DeleteBehavior.SetNull);
        });

        b.Entity<BankKontoInhaber>(e =>
        {
            e.ToTable("BankKontoInhaber");
            e.HasOne(x => x.Konto).WithMany(k => k.Inhaber).HasForeignKey(x => x.KontoId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Character).WithMany().HasForeignKey(x => x.CharacterId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => new { x.KontoId, x.CharacterId }).IsUnique();
        });

        b.Entity<BankBuchung>(e =>
        {
            e.ToTable("BankBuchungen");
            e.Property(x => x.Betrag).HasPrecision(18, 2);
            e.Property(x => x.Text).HasMaxLength(300).IsRequired();
            e.Property(x => x.Spieldatum).HasMaxLength(20);
            e.Property(x => x.ErstelltVonUserId).HasMaxLength(450);
            e.HasOne(x => x.Konto).WithMany(k => k.Buchungen).HasForeignKey(x => x.KontoId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => x.KontoId);
        });

        b.Entity<BankDauerauftrag>(e =>
        {
            e.ToTable("BankDauerauftraege");
            e.Property(x => x.Betrag).HasPrecision(18, 2);
            e.Property(x => x.Empfaenger).HasMaxLength(150).IsRequired();
            e.Property(x => x.EmpfaengerIban).HasMaxLength(40).IsRequired();
            e.Property(x => x.Datum).HasMaxLength(20);
            e.Property(x => x.Referenz).HasMaxLength(300);
            e.HasOne(x => x.Konto).WithMany(k => k.Dauerauftraege).HasForeignKey(x => x.KontoId).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<BankAntrag>(e =>
        {
            e.ToTable("BankAntraege");
            e.Property(x => x.Betrag).HasPrecision(18, 2);
            e.Property(x => x.AntragstellerUserId).HasMaxLength(450).IsRequired();
            e.Property(x => x.AntragstellerName).HasMaxLength(150).IsRequired();
            e.Property(x => x.ZielName).HasMaxLength(200);
            e.Property(x => x.Zweck).HasMaxLength(300);
            e.Property(x => x.DauerauftragDaten).HasMaxLength(2000);
            e.Property(x => x.DauerauftragAlt).HasMaxLength(2000);
            e.Property(x => x.EntschiedenVonUserId).HasMaxLength(450);
            e.Property(x => x.EntschiedenVonName).HasMaxLength(150);
            e.HasOne(x => x.Konto).WithMany().HasForeignKey(x => x.KontoId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => x.Status);
        });

        b.Entity<BankNachricht>(e =>
        {
            e.ToTable("BankNachrichten");
            e.Property(x => x.UserId).HasMaxLength(450);
            e.Property(x => x.Betreff).HasMaxLength(200).IsRequired();
            e.Property(x => x.Text).HasMaxLength(4000).IsRequired();
            e.HasIndex(x => x.UserId);
            e.HasIndex(x => x.CharacterId);
        });

        b.Entity<BankBriefGelesen>(e =>
        {
            e.ToTable("BankBriefeGelesen");
            e.Property(x => x.UserId).HasMaxLength(450).IsRequired();
            e.Property(x => x.BriefKey).HasMaxLength(40).IsRequired();
            e.HasIndex(x => new { x.UserId, x.BriefKey }).IsUnique();
        });

        b.Entity<BankKategorie>(e =>
        {
            e.ToTable("BankKategorien");
            e.Property(x => x.Text).HasMaxLength(300).IsRequired();
            e.Property(x => x.Kategorie).HasMaxLength(40).IsRequired();
            e.HasIndex(x => new { x.KontoId, x.Einnahme, x.Text }).IsUnique();
        });

        b.Entity<BankEinstellung>(e => e.ToTable("BankEinstellungen"));
    }
}
