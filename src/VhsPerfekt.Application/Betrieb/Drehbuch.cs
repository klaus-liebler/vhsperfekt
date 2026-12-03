using System.Globalization;
using System.Text.Json;

namespace VhsPerfekt.Application.Betrieb;

/// <summary>
/// Ein Ereignis von außen im Drehbuch des Schulungsbetriebs (QA-72): Spielzeit relativ zum Bezugstag, Art (welcher Eingang), Kurzbeschreibung,
/// erwartete Reaktion am Tresen und die Angaben, die der Eingang braucht.
/// </summary>
/// <param name="Id">Eindeutig im Drehbuch, z. B. „mo-0910-shop“.</param>
/// <param name="Zeit">Wochentag und Uhrzeit, z. B. „mo 09:10“ oder „di2 08:00“ (zweite Woche).</param>
/// <param name="Art">shop-buchung, ausfall-kursleitung, eingang, telefon, kontoauszug.</param>
public sealed record Drehbuchereignis(string Id, string Zeit, string Art, string Titel, string Erwartet, IReadOnlyDictionary<string, string> Daten)
{
    private static readonly string[] Tage = ["mo", "di", "mi", "do", "fr", "sa", "so"];

    /// <summary>Abstand vom Bezugstag (Montag 00:00).</summary>
    public TimeSpan Versatz => Versatzzeit(Zeit);

    public string? Wert(string schluessel) => Daten.TryGetValue(schluessel, out var w) && !string.IsNullOrWhiteSpace(w) ? w.Trim() : null;

    public string Pflicht(string schluessel) => Wert(schluessel) ?? throw new InvalidOperationException($"Drehbuch {Id}: Angabe „{schluessel}“ fehlt.");

    /// <summary>„mo 09:10“ → 0 Tage 9:10; „mo2 07:00“ → 7 Tage 7:00.</summary>
    public static TimeSpan Versatzzeit(string zeit)
    {
        var teile = (zeit ?? string.Empty).Trim().ToLowerInvariant().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (teile.Length != 2)
        {
            throw new FormatException($"Drehbuchzeit „{zeit}“: erwartet „Wochentag HH:mm“, z. B. „mo 09:10“.");
        }

        var woche = teile[0].EndsWith('2') ? 1 : 0;
        var tag = Array.IndexOf(Tage, teile[0].TrimEnd('2'));
        if (tag < 0 || !TimeOnly.TryParseExact(teile[1], "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var uhrzeit))
        {
            throw new FormatException($"Drehbuchzeit „{zeit}“: erwartet „Wochentag HH:mm“ (mo … so, mo2 … so2 für die zweite Woche).");
        }

        return TimeSpan.FromDays(woche * 7 + tag) + uhrzeit.ToTimeSpan();
    }
}

/// <summary>Drehbuch der Schulungswoche (QA-72): versionierte Datei im Repository (<c>tools/Testdaten/schulungsdrehbuch.json</c>).</summary>
public sealed class Drehbuch
{
    public static readonly string[] Arten = ["shop-buchung", "ausfall-kursleitung", "eingang", "telefon", "kontoauszug"];

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { ReadCommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };

    public Drehbuch(IEnumerable<Drehbuchereignis> ereignisse)
    {
        Ereignisse = ereignisse.OrderBy(e => e.Versatz).ThenBy(e => e.Id, StringComparer.Ordinal).ToList();
        if (Ereignisse.GroupBy(e => e.Id, StringComparer.Ordinal).FirstOrDefault(g => g.Count() > 1) is { } doppelt)
        {
            throw new FormatException($"Drehbuch: Die Id „{doppelt.Key}“ kommt mehrfach vor.");
        }

        if (Ereignisse.FirstOrDefault(e => !Arten.Contains(e.Art)) is { } fremd)
        {
            throw new FormatException($"Drehbuch {fremd.Id}: unbekannte Art „{fremd.Art}“ (bekannt: {string.Join(", ", Arten)}).");
        }
    }

    public static Drehbuch Leer { get; } = new([]);

    /// <summary>Nach Spielzeit geordnet.</summary>
    public IReadOnlyList<Drehbuchereignis> Ereignisse { get; }

    public static Drehbuch Lesen(string json)
    {
        var datei = JsonSerializer.Deserialize<Datei>(json, Json) ?? throw new FormatException("Drehbuch: leere Datei.");
        return new(datei.Ereignisse.Select(e => new Drehbuchereignis(e.Id, e.Zeit, e.Art, e.Titel, e.Erwartet ?? string.Empty,
            e.Daten ?? new Dictionary<string, string>())));
    }

    /// <summary>Spielzeitpunkt eines Ereignisses (Ortszeit des Bezugstags + Versatz).</summary>
    public static DateTimeOffset Zeitpunkt(Drehbuchereignis e, DateOnly bezugstag, TimeZoneInfo zone)
    {
        var lokal = bezugstag.ToDateTime(TimeOnly.MinValue) + e.Versatz;
        return new DateTimeOffset(lokal, zone.GetUtcOffset(lokal));
    }

    /// <summary>Ereignisse mit Zeitpunkt in (von, bis], in zeitlicher Reihenfolge.</summary>
    public IReadOnlyList<Drehbuchereignis> Faellig(DateTimeOffset von, DateTimeOffset bis, DateOnly bezugstag, TimeZoneInfo zone)
        => Ereignisse.Where(e => Zeitpunkt(e, bezugstag, zone) is var z && z > von && z <= bis).ToList();

    private sealed record Datei(List<Eintrag> Ereignisse);

    private sealed record Eintrag(string Id, string Zeit, string Art, string Titel, string? Erwartet, Dictionary<string, string>? Daten);
}

/// <summary>Spielt Ereignisse des Drehbuchs über die echten Eingänge ein (QA-72). Im Schulungsbetrieb registriert, sonst nicht vorhanden.</summary>
public interface IDrehbuchEinspieler
{
    Drehbuch Drehbuch { get; }

    /// <summary>Zeitpunkte der Ereignisse in (von, bis] – der Vorlagenbau hält dort an, damit jedes Ereignis zu seiner Zeit eintrifft.</summary>
    IReadOnlyList<DateTimeOffset> Zeitpunkte(DateTimeOffset von, DateTimeOffset bis);

    /// <summary>Alle Ereignisse in (von, bis] einspielen (je Ereignis einmal); Fehler stehen im Protokoll und halten die übrigen nicht auf.</summary>
    Task<int> EinspielenAsync(DateTimeOffset von, DateTimeOffset bis, CancellationToken abbruch = default);
}
