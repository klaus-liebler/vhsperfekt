using System.Globalization;
using Microsoft.EntityFrameworkCore;
using VhsPerfekt.Application.Anmeldung;
using VhsPerfekt.Application.Aufgaben;
using VhsPerfekt.Application.Betrieb;
using VhsPerfekt.Application.Finanzen;
using VhsPerfekt.Application.Portal;
using VhsPerfekt.Application.Protokoll;
using VhsPerfekt.Application.Shop;
using VhsPerfekt.Domain.Anmeldung;
using VhsPerfekt.Domain.Programm;
using VhsPerfekt.Infrastructure.Betrieb;
using VhsPerfekt.Infrastructure.Datenbank;
using VhsPerfekt.Web.Entwicklung;
using VhsPerfekt.Web.Sicherheit;
using Benutzer = VhsPerfekt.Application.Sicherheit.Benutzer;
using Rolle = VhsPerfekt.Application.Sicherheit.Rolle;

namespace VhsPerfekt.Web.Betrieb;

/// <summary>
/// Drehbuch des Schulungsbetriebs (QA-72): spielt Ereignisse von außen über dieselben Eingänge ein wie im Betrieb – Webshop-Buchung über den
/// <see cref="ShopDienst"/> hinter der Shop-API, Krankmeldung über das Dozierendenportal (als die Kursleitung selbst), Kontoauszug über den
/// Zahlungsimport, Mail, Brief und Telefon als Aufgabe im zuständigen Korb. Jedes Ereignis läuft in einem eigenen Arbeitsbereich; Ergebnis oder
/// Fehler stehen im Protokoll („Schulung.Drehbuch“). Kurse nennt das Drehbuch mit der Demo-Kursnummer (z. B. 26H-704), sie wird wie bei den
/// Demodaten auf das aktuelle Semester verschoben.
/// </summary>
internal sealed class Drehbuchspieler(Drehbuch drehbuch, Schulungsbetrieb betrieb, IServiceScopeFactory bereiche, ILogger<Drehbuchspieler> log)
    : IDrehbuchEinspieler
{
    public const string Aktion = "Schulung.Drehbuch";

    private static readonly CultureInfo De = CultureInfo.GetCultureInfo("de-DE");

    public Drehbuch Drehbuch => drehbuch;

    /// <summary>Drehbuch aus der Datei lesen; fehlt sie, bleibt es leer (Schulungsbetrieb wie bisher).</summary>
    public static Drehbuch Laden(string datei, ILogger log)
    {
        if (!File.Exists(datei))
        {
            log.LogWarning("Drehbuch {Datei} nicht gefunden – keine Ereignisse von außen", datei);
            return Drehbuch.Leer;
        }

        return Drehbuch.Lesen(File.ReadAllText(datei));
    }

    public IReadOnlyList<DateTimeOffset> Zeitpunkte(DateTimeOffset von, DateTimeOffset bis)
        => betrieb.Bezugstag is { } bezug
            ? drehbuch.Faellig(von, bis, bezug, betrieb.Uhr.LocalTimeZone).Select(e => Drehbuch.Zeitpunkt(e, bezug, betrieb.Uhr.LocalTimeZone)).Distinct().ToList()
            : [];

    public async Task<int> EinspielenAsync(DateTimeOffset von, DateTimeOffset bis, CancellationToken abbruch = default)
    {
        if (betrieb.Bezugstag is not { } bezug)
        {
            return 0;
        }

        var faellig = drehbuch.Faellig(von, bis, bezug, betrieb.Uhr.LocalTimeZone);
        foreach (var e in faellig)
        {
            string ergebnis;
            var erfolgreich = true;
            try
            {
                await using var arbeit = bereiche.CreateAsyncScope();
                ergebnis = await EreignisEinspielenAsync(arbeit.ServiceProvider, e, abbruch);
            }
            catch (Exception ex) when (ex is InvalidOperationException or ArgumentException or ShopFehler or PortalFehler or DbUpdateException or FormatException)
            {
                (ergebnis, erfolgreich) = ($"nicht eingespielt: {ex.Message}", false);
                log.LogWarning(ex, "Drehbuch: Ereignis {Id} gescheitert", e.Id);
            }

            await using var bereich = bereiche.CreateAsyncScope();
            await bereich.ServiceProvider.GetRequiredService<IAuditProtokoll>()
                .ProtokollierenAsync(Aktion, $"{e.Id}: {e.Titel} – {ergebnis}", erfolgreich: erfolgreich, abbruch: abbruch);
            await bereich.ServiceProvider.GetRequiredService<VhsPerfektDbContext>().SaveChangesAsync(abbruch);
            log.LogInformation("Drehbuch {Id} ({Zeit}): {Ergebnis}", e.Id, e.Zeit, ergebnis);
        }

        return faellig.Count;
    }

    /// <summary>
    /// Ein Ereignis über seinen Eingang einspielen (<paramref name="d"/>: eigener Arbeitsbereich); liefert eine kurze Beschreibung des Ergebnisses
    /// (ohne Personendaten).
    /// </summary>
    internal static async Task<string> EreignisEinspielenAsync(IServiceProvider d, Drehbuchereignis e, CancellationToken abbruch)
        => e.Art switch
        {
            "shop-buchung" => await ShopBuchungAsync(d, e, abbruch),
            "ausfall-kursleitung" => await AusfallAsync(d, e, abbruch),
            "eingang" => await EingangAsync(d, e, abbruch),
            "telefon" => await TelefonAsync(d, e, abbruch),
            "kontoauszug" => await KontoauszugAsync(d, abbruch),
            _ => throw new InvalidOperationException($"Unbekannte Art „{e.Art}“."),
        };

    // ---------- Eingänge ----------

    /// <summary>Webshop: Warenkorb anlegen und als Gast buchen (wie die Shop-API, ohne HTTP-Schutzschichten).</summary>
    private static async Task<string> ShopBuchungAsync(IServiceProvider d, Drehbuchereignis e, CancellationToken abbruch)
    {
        var shop = d.GetRequiredService<ShopDienst>();
        var kurs = await KursAsync(d, e.Pflicht("kurs"), abbruch);
        var korb = await shop.WarenkorbAnlegenAsync([kurs.Kursnummer], null, abbruch);
        var einst = await shop.EinstellungenAsync(abbruch);
        var lastschrift = string.Equals(e.Wert("zahlart"), "lastschrift", StringComparison.OrdinalIgnoreCase);
        var name = $"{e.Pflicht("vorname")} {e.Pflicht("nachname")}";
        var anfrage = new BuchungsAnfrage(
            new TeilnehmerAngabe(e.Pflicht("vorname"), e.Pflicht("nachname"), DateOnly.TryParse(e.Wert("geburtsdatum"), De, out var geb) ? geb : null,
                e.Pflicht("email"), e.Pflicht("strasse"), e.Pflicht("plz"), e.Pflicht("ort"), e.Wert("sprache")),
            lastschrift ? "lastschrift" : "rechnung",
            lastschrift ? new LastschriftAngabe(name, e.Pflicht("iban"), null) : null,
            lastschrift
                ? [new("agb", einst.AgbVersion, true), new("datenschutz", einst.DatenschutzVersion, true), new("sepa", einst.MandatVersion, true)]
                : [new("agb", einst.AgbVersion, true), new("datenschutz", einst.DatenschutzVersion, true)]);
        var antwort = await shop.BuchenAsync(korb.Id, anfrage, $"drehbuch-{e.Id}-{korb.Id:N}", null, abbruch);
        var warteliste = korb.Positionen.Any(p => p.Warteliste);
        return $"Webshop-Buchung {kurs.Kursnummer} ({(warteliste ? "Warteliste" : "Platz")}, {antwort.Zahlart})";
    }

    /// <summary>Dozierendenportal: die Kursleitung meldet den nächsten Termin ihres Kurses ab (angemeldet als sie selbst).</summary>
    private static async Task<string> AusfallAsync(IServiceProvider d, Drehbuchereignis e, CancellationToken abbruch)
    {
        var uhr = d.GetRequiredService<TimeProvider>();
        var kurs = await KursAsync(d, e.Pflicht("kurs"), abbruch);
        var jetzt = uhr.GetLocalNow().DateTime;
        var termin = kurs.Veranstaltungen.Where(v => !v.Ausgefallen && v.Beginn > jetzt).OrderBy(v => v.Beginn).ThenBy(v => v.Id).FirstOrDefault()
                     ?? throw new InvalidOperationException($"{kurs.Kursnummer} hat keinen künftigen Termin.");
        var dozent = termin.DozentId ?? kurs.Leitung?.PersonId ?? throw new InvalidOperationException($"{kurs.Kursnummer} hat keine Kursleitung.");
        var db = d.GetRequiredService<VhsPerfektDbContext>();
        var konten = await db.Benutzerkonten.Where(k => k.PersonId == dozent).OrderBy(k => k.Id).ToListAsync(abbruch);
        var konto = konten.FirstOrDefault(k => k.Aktiv && k.Rollen.Contains(Rolle.Dozierende))
                    ?? throw new InvalidOperationException($"Die Kursleitung von {kurs.Kursnummer} hat kein Konto für das Dozierendenportal.");
        d.GetRequiredService<BenutzerKontext>().Gesetzt = new Benutzer(konto.Login, konto.Name, Rolle.Dozierende);
        var informiert = await d.GetRequiredService<DozentenportalDienst>().AusfallMeldenAsync(termin.Id, e.Pflicht("grund"), e.Wert("nachricht"), abbruch);
        return $"Ausfall für {kurs.Kursnummer} am {termin.Beginn:dd.MM. HH:mm} gemeldet{(informiert > 0 ? $", {informiert} Teilnehmende informiert" : "")}";
    }

    /// <summary>Mail oder Brief: Aufgabe im Korb (Teilnehmerservice oder die angegebene Rolle), mit Verweis auf die Person.</summary>
    private static async Task<string> EingangAsync(IServiceProvider d, Drehbuchereignis e, CancellationToken abbruch)
    {
        var (personId, name, kurs) = await AbsenderAsync(d, e, abbruch);
        var rolle = e.Wert("rolle") is { } r ? Enum.Parse<Rolle>(r, ignoreCase: true) : (Rolle?)null;
        var aufgabe = await d.GetRequiredService<AufgabenDienst>().EingangAnlegenAsync(e.Wert("kanal") ?? "Mail", name, Ersetzen(e.Pflicht("betreff"), name, kurs),
            Ersetzen(e.Wert("text") ?? string.Empty, name, kurs), personId, rolle, abbruch);
        return $"Aufgabe „{aufgabe.Titel}“ im Korb {AufgabenDienst.Korb(aufgabe)}";
    }

    /// <summary>Telefon: Rückrufbitte wie aus der Schnellauswahl am Tresen.</summary>
    private static async Task<string> TelefonAsync(IServiceProvider d, Drehbuchereignis e, CancellationToken abbruch)
    {
        var (personId, name, kurs) = await AbsenderAsync(d, e, abbruch);
        var aufgabe = await d.GetRequiredService<AufgabenDienst>().RueckrufAnlegenAsync(personId, name, e.Wert("telefon"),
            Ersetzen(e.Pflicht("anliegen"), name, kurs), abbruch);
        return $"Rückrufbitte im Korb {AufgabenDienst.Korb(aufgabe)}";
    }

    /// <summary>Zahlungsimport: Kontoauszug der Bank (simuliert aus den offenen Posten und exportierten Läufen) einlesen.</summary>
    private static async Task<string> KontoauszugAsync(IServiceProvider d, CancellationToken abbruch)
    {
        var zahlungen = d.GetRequiredService<ZahlungsDienst>();
        var (datei, inhalt) = await zahlungen.DemoAuszugAsync(abbruch);
        var ergebnis = await zahlungen.EinlesenAsync(datei, inhalt, abbruch);
        // Wie nach dem Einlesen am Bildschirm: Was sicher passt, ordnet die Buchhaltung mit einem Klick zu; der Rest bleibt als Aufgabe.
        return $"Kontoauszug eingelesen: {ergebnis.Umsaetze} Umsätze, davon {ergebnis.Sicher} sicher zuordenbar";
    }

    // ---------- Hilfen ----------

    private static async Task<Kurs> KursAsync(IServiceProvider d, string demoNummer, CancellationToken abbruch)
    {
        var db = d.GetRequiredService<VhsPerfektDbContext>();
        var z = await Demozeit.LadenAsync(db, d.GetRequiredService<TimeProvider>());
        var nummer = z.Nr(demoNummer);
        return await db.Kurse.Include(k => k.Veranstaltungen).AsSplitQuery().FirstOrDefaultAsync(k => k.Kursnummer == nummer, abbruch)
               ?? throw new InvalidOperationException($"Kurs {nummer} (Drehbuch: {demoNummer}) gibt es nicht.");
    }

    /// <summary>Absender: n-te angemeldete Person eines Kurses (kurs + teilnehmer, ab 1) oder ein fester Name (absender, z. B. eine Behörde).</summary>
    private static async Task<(Guid? PersonId, string Name, Kurs? Kurs)> AbsenderAsync(IServiceProvider d, Drehbuchereignis e, CancellationToken abbruch)
    {
        if (e.Wert("kurs") is not { } nr)
        {
            return (null, e.Pflicht("absender"), null);
        }

        var kurs = await KursAsync(d, nr, abbruch);
        if (e.Wert("teilnehmer") is not { } n)
        {
            return (null, e.Pflicht("absender"), kurs);
        }

        var angemeldet = (await d.GetRequiredService<AnmeldungDienst>().TeilnehmendeAsync(kurs.Id, abbruch))
            .Where(t => t.Belegung.Status == Belegungsstatus.Angemeldet).ToList();
        var index = int.Parse(n, CultureInfo.InvariantCulture) - 1;
        if (index < 0 || index >= angemeldet.Count)
        {
            throw new InvalidOperationException($"{kurs.Kursnummer} hat keine {index + 1}. angemeldete Person ({angemeldet.Count} angemeldet).");
        }

        return (angemeldet[index].Belegung.PersonId, angemeldet[index].Name, kurs);
    }

    private static string Ersetzen(string text, string name, Kurs? kurs)
        => text.Replace("{Name}", name, StringComparison.Ordinal)
            .Replace("{Kursnummer}", kurs?.Kursnummer ?? string.Empty, StringComparison.Ordinal)
            .Replace("{Kurs}", kurs is null ? string.Empty : $"{kurs.Kursnummer} {kurs.Titel}", StringComparison.Ordinal);
}
