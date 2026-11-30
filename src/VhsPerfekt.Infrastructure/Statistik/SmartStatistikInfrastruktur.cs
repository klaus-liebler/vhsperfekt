using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using VhsPerfekt.Application.Statistik;
using VhsPerfekt.Domain.Anmeldung;
using VhsPerfekt.Domain.Finanzen;
using VhsPerfekt.Domain.Gemeinsam;
using VhsPerfekt.Domain.Personen;
using VhsPerfekt.Domain.Programm;
using VhsPerfekt.Domain.Statistik;
using VhsPerfekt.Infrastructure.Datenbank;

namespace VhsPerfekt.Infrastructure.Statistik;

/// <summary>Fakten für SmartStatistics (QA-70): wenige Abfragen ohne Verfolgung, Merkmale wie in der VHS-Statistik (Geschlecht zum Kursdatum, Alter zum 31.12.).</summary>
internal sealed class SmartStatistikQuelle(VhsPerfektDbContext db, TimeProvider uhr) : ISmartStatistikQuelle
{
    private static readonly CultureInfo De = CultureInfo.GetCultureInfo("de-DE");

    public async Task<IReadOnlyList<Fakt>> FaktenAsync(string kennzahl, DateOnly von, DateOnly bis, CancellationToken abbruch = default)
    {
        var fachbereiche = await db.Fachbereiche.AsNoTracking().ToDictionaryAsync(f => f.Nr, f => $"{f.Nr} {f.Name}", abbruch);
        var integration = (await db.Kursarten.AsNoTracking().Where(a => a.Nutzungsart == Nutzungsart.Integrationskurs).Select(a => a.Id).ToListAsync(abbruch)).ToHashSet();
        var anfang = von.ToDateTime(TimeOnly.MinValue);
        var ende = bis.ToDateTime(TimeOnly.MaxValue);
        Dictionary<string, string> Merkmale(Kurs k, DateTime tag) => new()
        {
            ["fachbereich"] = fachbereiche.GetValueOrDefault(k.Fachbereich, $"{k.Fachbereich}"),
            ["monat"] = tag.ToString("yyyy-MM", CultureInfo.InvariantCulture),
            ["wochentag"] = De.DateTimeFormat.GetDayName(tag.DayOfWeek),
            ["integrationskurs"] = integration.Contains(k.KursartId) ? "ja" : "nein",
        };

        if (kennzahl == "umsatz")
        {
            return await UmsatzAsync(von, bis, fachbereiche, abbruch);
        }

        var kurse = await db.Kurse.AsNoTracking().IgnoreAutoIncludes().Include(k => k.Veranstaltungen)
            .Where(k => k.ArchiviertAm == null && k.Status == Kursstatus.Veroeffentlicht)
            .Where(k => k.Veranstaltungen.Any(v => v.Beginn >= anfang && v.Beginn <= ende))
            .ToListAsync(abbruch);
        switch (kennzahl)
        {
            case "kurse":
                return kurse.Where(k => k.ErsterTermin is { } t && t >= anfang && t <= ende).Select(k => new Fakt(null, Merkmale(k, k.ErsterTermin!.Value), 1)).ToList();
            case "unterrichtseinheiten":
                return kurse.SelectMany(k => k.Veranstaltungen.Where(v => !v.Ausgefallen && v.Beginn >= anfang && v.Beginn <= ende)
                    .Select(v => new Fakt(null, Merkmale(k, v.Beginn), Math.Round((decimal)(v.Ende - v.Beginn).TotalMinutes / 45m, 2)))).ToList();
            case "ausfaelle":
                return kurse.SelectMany(k => k.Veranstaltungen.Where(v => v.Ausgefallen && v.Beginn >= anfang && v.Beginn <= ende)
                    .Select(v => new Fakt(null, Merkmale(k, v.Beginn), 1))).ToList();
            case "teilnahmen":
                break;
            default:
                return [];
        }

        // Teilnahmen: Kurse mit Beginn im Zeitraum, Anmeldungen mit Platz
        var mitBeginn = kurse.Where(k => k.ErsterTermin is { } t && t >= anfang && t <= ende).ToDictionary(k => k.Id);
        var ids = mitBeginn.Keys.ToList();
        var faelle = await db.Belegungen.IgnoreAutoIncludes().AsNoTracking()
            .Where(b => ids.Contains(b.KursId) && b.Status == Belegungsstatus.Angemeldet)
            .Join(db.Personen.AsNoTracking().IgnoreAutoIncludes(), b => b.PersonId, p => p.Id, (b, p) => new { b.KursId, b.PersonId, p.AnonymisiertGeburtskohorte })
            .ToListAsync(abbruch);
        var personIds = faelle.Select(f => f.PersonId).Distinct().ToList();
        var geburtsdaten = (await db.Set<PersonMerkmal>().AsNoTracking()
                .Where(m => m.Art == MerkmalArt.Geburtsdatum && EF.Property<Guid?>(m, "ErsetztDurchVorgangId") == null && personIds.Contains(EF.Property<Guid>(m, "PersonId")))
                .Select(m => new { PersonId = EF.Property<Guid>(m, "PersonId"), Version = m }).ToListAsync(abbruch))
            .GroupBy(x => x.PersonId).ToDictionary(g => g.Key, g => g.First().Version.AlsDatum());
        var geschlechter = (await db.Set<PersonMerkmal>().AsNoTracking()
                .Where(m => m.Art == MerkmalArt.Geschlecht && personIds.Contains(EF.Property<Guid>(m, "PersonId")))
                .Select(m => new { PersonId = EF.Property<Guid>(m, "PersonId"), Version = m }).ToListAsync(abbruch))
            .ToLookup(x => x.PersonId, x => x.Version);
        var jetzt = uhr.GetLocalNow();
        return faelle.Select(f =>
        {
            var k = mitBeginn[f.KursId];
            var beginn = k.ErsterTermin!.Value;
            var m = Merkmale(k, beginn);
            m["geschlecht"] = geschlechter[f.PersonId].AlsStichtag(DateOnly.FromDateTime(beginn), jetzt)?.Inhalt is { Length: > 0 } g ? g : "nicht erfasst";
            var stichtag = new DateOnly(beginn.Year, 12, 31);
            m["altersgruppe"] = geburtsdaten.GetValueOrDefault(f.PersonId) is { } geb
                ? Domain.Datenschutz.Statistik.Altersgruppe(geb, stichtag)
                : Domain.Datenschutz.Statistik.AltersgruppeAusKohorte(f.AnonymisiertGeburtskohorte, stichtag);
            return new Fakt(SmartStatistikSpeicher.Pseudonym(f.PersonId), m, 1);
        }).ToList();
    }

    private async Task<IReadOnlyList<Fakt>> UmsatzAsync(DateOnly von, DateOnly bis, Dictionary<int, string> fachbereiche, CancellationToken abbruch)
    {
        var belege = await db.Set<Beleg>().AsNoTracking().Where(b => b.Nummer != null
            && (b.Art == Belegart.Rechnung || b.Art == Belegart.Gutschrift || b.Art == Belegart.Storno)).ToListAsync(abbruch);
        var kurse = await db.Kurse.AsNoTracking().IgnoreAutoIncludes().Select(k => new { k.Id, k.Fachbereich }).ToDictionaryAsync(k => k.Id, k => k.Fachbereich, abbruch);
        int Vorzeichen(Beleg b) => b.Art switch
        {
            Belegart.Rechnung => 1,
            Belegart.Gutschrift => -1,
            _ => belege.FirstOrDefault(x => x.Id == b.BezugBelegId)?.Art switch { Belegart.Rechnung => -1, Belegart.Gutschrift => 1, _ => 0 },
        };
        return belege.Where(b => b.Belegdatum >= von && b.Belegdatum <= bis)
            .SelectMany(b => b.Positionen.Select(p => new Fakt(null, new Dictionary<string, string>
            {
                ["fachbereich"] = p.KursId is { } k && kurse.TryGetValue(k, out var fb) ? fachbereiche.GetValueOrDefault(fb, $"{fb}") : "ohne Kurs",
                ["monat"] = b.Belegdatum.ToString("yyyy-MM", CultureInfo.InvariantCulture),
            }, Vorzeichen(b) * p.BetragCent / 100m)))
            .ToList();
    }
}

internal sealed class SmartStatistikSpeicher(VhsPerfektDbContext db) : ISmartStatistikSpeicher
{
    /// <summary>Einwegwert der Person für den Differenzschutz (nicht die Id, nicht das Protokoll-Pseudonym).</summary>
    public static string Pseudonym(Guid person)
        => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes("smartstatistik:" + person.ToString("N"))))[..16];

    public async Task<IReadOnlyList<Smartstatistik>> SichtbareAsync(string kennung, CancellationToken abbruch = default)
        => await db.Set<Smartstatistik>().Include(s => s.Dimensionen).Include(s => s.Filter).AsSplitQuery()
            .Where(s => s.BesitzerKennung == kennung || s.Geteilt).OrderBy(s => s.Titel).ThenBy(s => s.Id).ToListAsync(abbruch);

    public Task<Smartstatistik?> LadenAsync(Guid id, CancellationToken abbruch = default)
        => db.Set<Smartstatistik>().Include(s => s.Dimensionen).Include(s => s.Filter).AsSplitQuery().FirstOrDefaultAsync(s => s.Id == id, abbruch);

    public void Hinzufuegen(Smartstatistik statistik) => db.Add(statistik);

    public void Entfernen(Smartstatistik statistik) => db.Remove(statistik);

    public void LaufHinzufuegen(Smartstatistiklauf lauf, IEnumerable<string> grundgesamtheit)
    {
        db.Add(lauf);
        db.AddRange(grundgesamtheit.Select(p => new Smartstatistiklaufperson(lauf.Id, p)));
    }

    public async Task<IReadOnlyList<IReadOnlySet<string>>> FruehereGrundgesamtheitenAsync(string kennung, string kennzahl, DateTimeOffset seit,
        CancellationToken abbruch = default)
    {
        var laeufe = await db.Set<Smartstatistiklauf>().AsNoTracking()
            .Where(l => l.Kennung == kennung && l.Kennzahl == kennzahl && !l.Probelauf && l.Grund == null && l.Zeitpunkt >= seit).Select(l => l.Id).ToListAsync(abbruch);
        if (laeufe.Count == 0)
        {
            return [];
        }

        var personen = (await db.Set<Smartstatistiklaufperson>().AsNoTracking().Where(p => laeufe.Contains(p.SmartstatistiklaufId)).ToListAsync(abbruch))
            .ToLookup(p => p.SmartstatistiklaufId, p => p.Pseudonym);
        return laeufe.Select(l => (IReadOnlySet<string>)personen[l].ToHashSet()).ToList();
    }

    public Task SpeichernAsync(CancellationToken abbruch = default) => db.SaveChangesAsync(abbruch);
}

internal static class SmartStatistikMapping
{
    public static void Anwenden(ModelBuilder mb)
    {
        mb.Entity<Smartstatistik>(b =>
        {
            b.ToTable("Smartstatistiken");
            b.HasKey(s => s.Id);
            b.Property(s => s.Id).ValueGeneratedNever();
            b.Property(s => s.BesitzerKennung).HasMaxLength(100);
            b.Property(s => s.Titel).HasMaxLength(200);
            b.Property(s => s.Kennzahl).HasMaxLength(60);
            b.Property(s => s.Darstellung).HasMaxLength(20);
            b.Ignore(s => s.Beschreibung);
            b.HasMany(s => s.Dimensionen).WithOne().HasForeignKey(d => d.SmartstatistikId).OnDelete(DeleteBehavior.Cascade);
            b.HasMany(s => s.Filter).WithOne().HasForeignKey(f => f.SmartstatistikId).OnDelete(DeleteBehavior.Cascade);
            b.Navigation(s => s.Dimensionen).UsePropertyAccessMode(PropertyAccessMode.Field);
            b.Navigation(s => s.Filter).UsePropertyAccessMode(PropertyAccessMode.Field);
            b.HasIndex(s => s.BesitzerKennung);
        });
        mb.Entity<Smartstatistikdimension>(b =>
        {
            b.ToTable("SmartstatistikDimensionen");
            b.HasKey(d => d.Id);
            b.Property(d => d.Id).ValueGeneratedNever();
            b.Property(d => d.Dimension).HasMaxLength(60);
        });
        mb.Entity<Smartstatistikfilter>(b =>
        {
            b.ToTable("SmartstatistikFilter");
            b.HasKey(f => f.Id);
            b.Property(f => f.Id).ValueGeneratedNever();
            b.Property(f => f.Dimension).HasMaxLength(60);
            b.Property(f => f.Wert).HasMaxLength(200);
        });
        mb.Entity<Smartstatistiklauf>(b =>
        {
            b.ToTable("Smartstatistiklaeufe");
            b.HasKey(l => l.Id);
            b.Property(l => l.Id).ValueGeneratedNever();
            b.Property(l => l.Kennung).HasMaxLength(100);
            b.Property(l => l.Kennzahl).HasMaxLength(60);
            b.Property(l => l.Grund).HasMaxLength(2000);
            b.Ignore(l => l.Abgelehnt);
            b.HasOne<Smartstatistik>().WithMany().HasForeignKey(l => l.SmartstatistikId).OnDelete(DeleteBehavior.SetNull);
            b.HasIndex(l => new { l.Kennung, l.Kennzahl, l.Zeitpunkt });
        });
        mb.Entity<Smartstatistiklaufperson>(b =>
        {
            b.ToTable("SmartstatistiklaufPersonen");
            b.HasKey(p => p.Id);
            b.Property(p => p.Id).ValueGeneratedNever();
            b.Property(p => p.Pseudonym).HasMaxLength(32);
            b.HasOne<Smartstatistiklauf>().WithMany().HasForeignKey(p => p.SmartstatistiklaufId).OnDelete(DeleteBehavior.Cascade);
            b.HasIndex(p => p.SmartstatistiklaufId);
        });
    }
}
