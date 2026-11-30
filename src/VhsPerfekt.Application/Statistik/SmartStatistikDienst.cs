using System.Globalization;
using System.Text;
using System.Text.Json;
using VhsPerfekt.Application.Betrieb;
using VhsPerfekt.Application.Finanzen;
using VhsPerfekt.Application.Protokoll;
using VhsPerfekt.Application.Sicherheit;
using VhsPerfekt.Domain.Statistik;

namespace VhsPerfekt.Application.Statistik;

// SmartStatistics (QA-70, aus SchulPerfekt FK-13): Statistiken aus einem semantischen Katalog, beschrieben per Formular oder von einer KI, die
// nur den Katalog kennt. VhsPerfekt prüft (Rechte, Mindestzellgröße, Differenzschutz), rechnet selbst und zeigt das Ergebnis nur der Person.

/// <summary>Fakten je Kennzahl im Zeitraum – nur im Server, Personen nur als Pseudonym (für Mindestzellgröße und Differenzschutz).</summary>
public interface ISmartStatistikQuelle
{
    Task<IReadOnlyList<Fakt>> FaktenAsync(string kennzahl, DateOnly von, DateOnly bis, CancellationToken abbruch = default);
}

/// <summary>Gespeicherte Statistiken und Läufe (Protokoll mit Grundgesamtheit für den Differenzschutz).</summary>
public interface ISmartStatistikSpeicher
{
    Task<IReadOnlyList<Smartstatistik>> SichtbareAsync(string kennung, CancellationToken abbruch = default);

    Task<Smartstatistik?> LadenAsync(Guid id, CancellationToken abbruch = default);

    void Hinzufuegen(Smartstatistik statistik);

    void Entfernen(Smartstatistik statistik);

    void LaufHinzufuegen(Smartstatistiklauf lauf, IEnumerable<string> grundgesamtheit);

    /// <summary>Grundgesamtheiten früherer, angenommener echter Läufe derselben Person und Kennzahl seit <paramref name="seit"/>.</summary>
    Task<IReadOnlyList<IReadOnlySet<string>>> FruehereGrundgesamtheitenAsync(string kennung, string kennzahl, DateTimeOffset seit, CancellationToken abbruch = default);

    Task SpeichernAsync(CancellationToken abbruch = default);
}

/// <summary>Semantischer Katalog: Kennzahlen und Dimensionen – keine Tabellen, Spalten oder Werte der vhs.</summary>
public static class Smartkatalog
{
    public const string Teilnahme = "Teilnahme";
    public const string Programm = "Programm";
    public const string Finanzen = "Finanzen";

    public static readonly IReadOnlyList<Dimensionsbeschreibung> Dimensionen =
    [
        new("fachbereich", "Fachbereich"), new("monat", "Monat (JJJJ-MM)"),
        new("wochentag", "Wochentag", ["Montag", "Dienstag", "Mittwoch", "Donnerstag", "Freitag", "Samstag", "Sonntag"]),
        new("geschlecht", "Geschlecht (zum Kursdatum)"), new("altersgruppe", "Altersgruppe (zum 31.12.)"),
        new("integrationskurs", "Integrationskurs", ["ja", "nein"]),
    ];

    public static readonly IReadOnlyList<Kennzahlbeschreibung> Kennzahlen =
    [
        new("teilnahmen", "Teilnahmen (Anmeldungen mit Platz, Kursbeginn im Zeitraum)", "Teilnahmen", Teilnahme, "Programmplanung und Statistik", false, true, "Anzahl",
            ["fachbereich", "monat", "wochentag", "geschlecht", "altersgruppe", "integrationskurs"]),
        new("kurse", "Kurse (stattfindend, Beginn im Zeitraum)", "Kurse", Programm, "Programmplanung", false, false, "Anzahl",
            ["fachbereich", "monat", "wochentag", "integrationskurs"]),
        new("unterrichtseinheiten", "Unterrichtseinheiten (45 min) der stattfindenden Termine", "UE", Programm, "Programmplanung", false, false, "Summe",
            ["fachbereich", "monat", "wochentag", "integrationskurs"]),
        new("ausfaelle", "ausgefallene Termine", "Termine", Programm, "Unterrichtsversorgung", false, false, "Anzahl",
            ["fachbereich", "monat", "wochentag", "integrationskurs"]),
        new("umsatz", "Umsatz aus Rechnungen, Gutschriften und Stornos (Belegdatum)", "Euro", Finanzen, "Haushalt und Controlling", false, false, "Summe",
            ["fachbereich", "monat"]),
    ];

    /// <summary>Wer welche Datenkategorie schulweit auswerten darf (R3).</summary>
    public static IReadOnlyList<Rolle> Rollen(string kategorie) => kategorie switch
    {
        Teilnahme => Auswertungsrollen.Lesen,
        Programm => [.. Auswertungsrollen.Lesen, Rolle.Teilnehmerservice, Rolle.IntegrationskursTeam],
        Finanzen => Finanzrollen.Lesen,
        _ => [],
    };

    /// <summary>Katalog als JSON für eine KI (Kennzahlen, Dimensionen, Schema der Beschreibung) – ohne jeden Wert der vhs.</summary>
    public static string AlsJson(IReadOnlyList<Kennzahlbeschreibung> kennzahlen) => JsonSerializer.Serialize(new
    {
        hinweis = "Katalog von VhsPerfekt (SmartStatistics). Beschreibe eine Statistik nur mit diesen Schlüsseln; VhsPerfekt prüft und rechnet selbst. "
                  + "Werte siehst du nie; Zellen mit weniger als k Personen werden unterdrückt.",
        kennzahlen = kennzahlen.Select(k => new { schluessel = k.Schluessel, name = k.Name, einheit = k.Einheit, aggregat = k.Aggregat, dimensionen = k.Dimensionen }),
        dimensionen = Dimensionen.Select(d => new { schluessel = d.Schluessel, name = d.Name, werte = d.Werte }),
        darstellungen = Statistikpruefer.Darstellungen,
        beschreibung = new
        {
            kennzahl = "teilnahmen", dimensionen = new[] { "fachbereich", "geschlecht" }, filter = new Dictionary<string, string[]> { ["integrationskurs"] = ["nein"] },
            von = "2026-01-01", bis = "2026-12-31", darstellung = "Tabelle",
        },
    }, new JsonSerializerOptions { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping });
}

public sealed record Statistikantwort(bool Gueltig, IReadOnlyList<string> Fehler, Statistikergebnis? Ergebnis, Kennzahlbeschreibung? Kennzahl, int Mindestzellgroesse,
    bool Probelauf);

public sealed record Smartstatistikzeile(Guid Id, string Titel, string Kennzahl, string Darstellung, bool Eigen, bool Geteilt);

/// <summary>
/// SmartStatistics (QA-70): prüft Beschreibungen deterministisch (Katalog, Rolle der Person, Mindestzellgröße k, Differenzschutz), rechnet im Server
/// und gibt das Ergebnis nur an die Oberfläche der Person. Probeläufe rechnen gegen erfundene Daten mit gleichem Katalog. Jeder Lauf steht im
/// Protokoll, Ablehnungen mit Grund.
/// </summary>
public sealed class SmartStatistikDienst(ISmartStatistikQuelle quelle, ISmartStatistikSpeicher speicher, IAktuellerBenutzer benutzer, IAuditProtokoll protokoll,
    TimeProvider uhr, SmartStatistikOptionen optionen)
{
    private static readonly CultureInfo De = CultureInfo.GetCultureInfo("de-DE");

    public int Schwelle(Kennzahlbeschreibung k) => k.Besonders ? optionen.MindestzellgroesseBesondere : optionen.Mindestzellgroesse;

    private async Task<Func<string, bool>> DarfLesenAsync(CancellationToken abbruch)
    {
        var wer = await benutzer.ErmittelnAsync(abbruch);
        return kategorie => wer.Rolle is { } r && Smartkatalog.Rollen(kategorie).Contains(r);
    }

    /// <summary>Katalog, gefiltert auf das, was die aktive Rolle auswerten darf (an eine KI geht nur dieser Ausschnitt).</summary>
    public async Task<IReadOnlyList<Kennzahlbeschreibung>> KatalogAsync(CancellationToken abbruch = default)
    {
        var darf = await DarfLesenAsync(abbruch);
        return Smartkatalog.Kennzahlen.Where(k => darf(k.Datenkategorie)).ToList();
    }

    public async Task<IReadOnlyList<string>> PruefenAsync(Statistikbeschreibung b, CancellationToken abbruch = default)
        => Statistikpruefer.Pruefen(b, Smartkatalog.Kennzahlen, Smartkatalog.Dimensionen, await DarfLesenAsync(abbruch));

    /// <summary>Ausführen: prüfen, Fakten im Server erheben, aggregieren und unterdrücken, Differenzschutz, Lauf protokollieren.</summary>
    public async Task<Statistikantwort> AusfuehrenAsync(Statistikbeschreibung b, Guid? statistikId = null, CancellationToken abbruch = default)
    {
        ArgumentNullException.ThrowIfNull(b);
        var wer = await benutzer.ErmittelnAsync(abbruch);
        var fehler = (await PruefenAsync(b, abbruch)).ToList();
        var k = Smartkatalog.Kennzahlen.FirstOrDefault(x => x.Schluessel == b.Kennzahl);
        var schwelle = k is null ? optionen.Mindestzellgroesse : Schwelle(k);
        Statistikergebnis? ergebnis = null;
        if (fehler.Count == 0)
        {
            ergebnis = Statistikpruefer.Auswerten(await quelle.FaktenAsync(k!.Schluessel, b.Von, b.Bis, abbruch), b, k, schwelle);
            if (k.Personenbezug)
            {
                var fruehere = await speicher.FruehereGrundgesamtheitenAsync(wer.Kennung, k.Schluessel, uhr.GetUtcNow().AddDays(-90), abbruch);
                if (fruehere.Any(alt => Statistikpruefer.Differenzgefahr(ergebnis.Grundgesamtheit, alt, schwelle)))
                {
                    fehler.Add($"Abgelehnt: Zusammen mit einer früheren Abfrage ließe sich auf weniger als {schwelle} Personen schließen (Differenzschutz). "
                               + "Bitte eine gröbere Auswahl wählen.");
                    ergebnis = null;
                }
            }
        }

        await ProtokollAsync(wer.Kennung, b.Kennzahl, false, fehler, ergebnis, statistikId, abbruch);
        return new Statistikantwort(fehler.Count == 0, fehler, ergebnis, k, schwelle, false);
    }

    /// <summary>
    /// Probelauf: dieselbe Beschreibung gegen erfundene Daten (gleicher Katalog, feste Zufallsfolge). Werte dürfen an eine KI, damit sie prüfen kann,
    /// ob ihre Beschreibung die Frage trifft; echte Daten berührt ein Probelauf nie.
    /// </summary>
    public async Task<Statistikantwort> ProbelaufAsync(Statistikbeschreibung b, CancellationToken abbruch = default)
    {
        ArgumentNullException.ThrowIfNull(b);
        var wer = await benutzer.ErmittelnAsync(abbruch);
        var fehler = Statistikpruefer.Pruefen(b, Smartkatalog.Kennzahlen, Smartkatalog.Dimensionen, _ => true).ToList();
        var k = Smartkatalog.Kennzahlen.FirstOrDefault(x => x.Schluessel == b.Kennzahl);
        Statistikergebnis? ergebnis = null;
        if (fehler.Count == 0)
        {
            ergebnis = Statistikpruefer.Auswerten(Probedaten(k!, b.Von, b.Bis), b, k!, optionen.Mindestzellgroesse);
        }

        await ProtokollAsync(wer.Kennung, b.Kennzahl, true, fehler, ergebnis, null, abbruch);
        return new Statistikantwort(fehler.Count == 0, fehler, ergebnis, k, optionen.Mindestzellgroesse, true);
    }

    /// <summary>Erfundene Fakten mit fester Zufallsfolge je Kennzahl (Fachbereiche 1–8, Geschlecht und Altersgruppe wie in der Statistik).</summary>
    public static IReadOnlyList<Fakt> Probedaten(Kennzahlbeschreibung k, DateOnly von, DateOnly bis)
    {
        ArgumentNullException.ThrowIfNull(k);
        var zufall = new Random(k.Schluessel.Aggregate(17, (h, c) => (h * 31) + c));
        string[] geschlechter = ["weiblich", "männlich", "divers", "nicht erfasst"];
        string[] alter = ["unter 18", "18–24", "25–34", "35–49", "50–64", "65 und älter"];
        var tage = Math.Max(1, bis.DayNumber - von.DayNumber + 1);
        var liste = new List<Fakt>();
        for (var i = 0; i < 600; i++)
        {
            var tag = von.AddDays(zufall.Next(tage));
            var merkmale = new Dictionary<string, string>
            {
                ["fachbereich"] = $"FB {zufall.Next(1, 9)}", ["monat"] = tag.ToString("yyyy-MM", CultureInfo.InvariantCulture),
                ["wochentag"] = De.DateTimeFormat.GetDayName(tag.DayOfWeek), ["geschlecht"] = geschlechter[zufall.Next(10) switch { < 6 => 0, < 9 => 1, _ => zufall.Next(2, 4) }],
                ["altersgruppe"] = alter[zufall.Next(alter.Length)], ["integrationskurs"] = zufall.Next(8) == 0 ? "ja" : "nein",
            };
            var wert = k.Schluessel switch
            {
                "unterrichtseinheiten" => zufall.Next(2, 5),
                "umsatz" => Math.Round(zufall.Next(2000, 15000) / 100m, 2),
                _ => 1m,
            };
            liste.Add(new Fakt(k.Personenbezug ? $"P{zufall.Next(400)}" : null, merkmale, wert));
        }

        return liste;
    }

    private async Task ProtokollAsync(string kennung, string kennzahl, bool probe, IReadOnlyList<string> fehler, Statistikergebnis? e, Guid? statistikId,
        CancellationToken abbruch)
    {
        var lauf = Smartstatistiklauf.Neu(kennung, statistikId, kennzahl, probe, fehler.Count > 0 ? string.Join(" ", fehler) : null, e?.Zellen.Count ?? 0,
            e?.Unterdrueckt ?? 0, uhr.GetUtcNow());
        speicher.LaufHinzufuegen(lauf, !probe && e is not null ? e.Grundgesamtheit : []);
        await protokoll.ProtokollierenAsync(probe ? "SmartStatistik.Probelauf" : fehler.Count == 0 ? "SmartStatistik.Ausgefuehrt" : "SmartStatistik.Abgelehnt",
            $"SmartStatistics „{kennzahl}“: {(fehler.Count == 0 ? $"{lauf.Zeilen} Zeilen, {lauf.Unterdrueckt} unterdrückt" : fehler[0])}", nameof(Smartstatistiklauf), lauf.Id,
            erfolgreich: fehler.Count == 0, abbruch: abbruch);
        await speicher.SpeichernAsync(abbruch);
    }

    public async Task<Guid> SpeichernAsync(string titel, Statistikbeschreibung b, bool geteilt, CancellationToken abbruch = default)
    {
        ArgumentNullException.ThrowIfNull(b);
        if (string.IsNullOrWhiteSpace(titel))
        {
            throw new ArgumentException("Bitte einen Titel angeben.", nameof(titel));
        }

        if ((await PruefenAsync(b, abbruch)) is { Count: > 0 } fehler)
        {
            throw new InvalidOperationException(fehler[0]);
        }

        var wer = await benutzer.ErmittelnAsync(abbruch);
        var s = Smartstatistik.Anlegen(wer.Kennung, titel, b.Kennzahl, b.Dimensionen, b.Filter, b.Von, b.Bis, b.Darstellung, geteilt, uhr.GetUtcNow());
        speicher.Hinzufuegen(s);
        await protokoll.ProtokollierenAsync("SmartStatistik.Gespeichert", $"Statistik „{s.Titel}“ gespeichert{(geteilt ? " (geteilt)" : "")}", nameof(Smartstatistik), s.Id,
            abbruch: abbruch);
        await speicher.SpeichernAsync(abbruch);
        return s.Id;
    }

    public async Task<IReadOnlyList<Smartstatistikzeile>> StatistikenAsync(CancellationToken abbruch = default)
    {
        var wer = await benutzer.ErmittelnAsync(abbruch);
        return (await speicher.SichtbareAsync(wer.Kennung, abbruch))
            .Select(s => new Smartstatistikzeile(s.Id, s.Titel, s.Kennzahl, s.Darstellung, s.BesitzerKennung == wer.Kennung, s.Geteilt)).ToList();
    }

    public async Task<Statistikbeschreibung> BeschreibungAsync(Guid id, CancellationToken abbruch = default)
    {
        var wer = await benutzer.ErmittelnAsync(abbruch);
        var s = await speicher.LadenAsync(id, abbruch);
        if (s is null || (s.BesitzerKennung != wer.Kennung && !s.Geteilt))
        {
            throw new InvalidOperationException("Statistik nicht gefunden.");
        }

        return s.Beschreibung;
    }

    public async Task LoeschenAsync(Guid id, CancellationToken abbruch = default)
    {
        var wer = await benutzer.ErmittelnAsync(abbruch);
        var s = await speicher.LadenAsync(id, abbruch);
        if (s is null || s.BesitzerKennung != wer.Kennung)
        {
            throw new InvalidOperationException("Nur eigene Statistiken lassen sich löschen.");
        }

        speicher.Entfernen(s);
        await protokoll.ProtokollierenAsync("SmartStatistik.Geloescht", $"Statistik „{s.Titel}“ gelöscht", nameof(Smartstatistik), s.Id, abbruch: abbruch);
        await speicher.SpeichernAsync(abbruch);
    }

    /// <summary>Beschreibung aus JSON (z. B. von einer KI, die nur den Katalog kennt); Fehler mit verständlichem Text.</summary>
    public static Statistikbeschreibung AusJson(string json)
    {
        try
        {
            using var dok = JsonDocument.Parse(json);
            var w = dok.RootElement.TryGetProperty("beschreibung", out var innen) ? innen : dok.RootElement;
            string Text(string name) => w.TryGetProperty(name, out var e) && e.ValueKind == JsonValueKind.String ? e.GetString()! : "";
            var dims = w.TryGetProperty("dimensionen", out var d) && d.ValueKind == JsonValueKind.Array
                ? d.EnumerateArray().Select(x => x.GetString() ?? "").ToList() : [];
            var filter = new Dictionary<string, IReadOnlyList<string>>();
            if (w.TryGetProperty("filter", out var f) && f.ValueKind == JsonValueKind.Object)
            {
                foreach (var p in f.EnumerateObject())
                {
                    filter[p.Name] = p.Value.ValueKind == JsonValueKind.Array ? p.Value.EnumerateArray().Select(x => x.ToString()).ToList() : [p.Value.ToString()];
                }
            }

            return new Statistikbeschreibung(Text("kennzahl"), dims, filter, DateOnly.Parse(Text("von"), CultureInfo.InvariantCulture),
                DateOnly.Parse(Text("bis"), CultureInfo.InvariantCulture), Text("darstellung") is { Length: > 0 } dar ? dar : "Tabelle");
        }
        catch (Exception ex) when (ex is JsonException or FormatException)
        {
            throw new InvalidOperationException("Die Beschreibung ist kein gültiges JSON nach dem Katalog-Schema (kennzahl, dimensionen, filter, von, bis, darstellung).", ex);
        }
    }

    /// <summary>CSV (Semikolon, deutsch) des Ergebnisses; unterdrückte Zellen als „&lt; k“.</summary>
    public static string Csv(Statistikantwort a)
    {
        ArgumentNullException.ThrowIfNull(a);
        if (a.Ergebnis is not { } e)
        {
            return "";
        }

        var sb = new StringBuilder();
        sb.AppendLine(string.Join(';', e.Dimensionen.Append(a.Kennzahl?.Einheit ?? "Wert")));
        foreach (var z in e.Zellen)
        {
            sb.AppendLine(string.Join(';', z.Schluessel.Append(z.Unterdrueckt ? $"< {a.Mindestzellgroesse}" : z.Wert?.ToString(De) ?? "")));
        }

        sb.AppendLine(string.Join(';', e.Dimensionen.Select((_, i) => i == 0 ? "Summe" : "").Append(e.GesamtUnterdrueckt ? $"< {a.Mindestzellgroesse}" : e.Gesamt?.ToString(De) ?? "")));
        return sb.ToString();
    }
}

/// <summary>Mindestzellgrößen (Abschnitt „Statistik“): 5, bei besonderen Daten 10.</summary>
public sealed record SmartStatistikOptionen(int Mindestzellgroesse = 5, int MindestzellgroesseBesondere = 10);
