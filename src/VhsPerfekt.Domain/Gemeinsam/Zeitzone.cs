namespace VhsPerfekt.Domain.Gemeinsam;

/// <summary>
/// Zentrale Anzeige- und Eingabezeitzone. In der Datenbank stehen alle Zeitpunkte in UTC (Millisekunden seit 1970); Termine werden als
/// Ortszeit („dienstags 18:00“) geplant und je Termin über diese Zeitzone nach UTC umgerechnet – so bleiben sie nach der Zeitumstellung
/// um 18:00 Ortszeit. Einstellung „Zeitzone“ (z. B. Europe/Berlin); ohne Einstellung gilt die Systemzeitzone des Servers.
/// Später je Mandant (siehe docs/mandanten.md).
/// </summary>
public static class Zeitzone
{
    private static CorePerfect.Kalender.Ortszeit _ort = new(TimeZoneInfo.Local);

    public static TimeZoneInfo Aktuell => _ort.Zone;

    /// <summary>Beim Start aus der Einstellung setzen (IANA- oder Windows-Kennung); leer = Systemzeitzone.</summary>
    public static void Festlegen(string? kennung) => _ort = CorePerfect.Kalender.Ortszeit.Finden(kennung);

    /// <summary>Ortszeit (Wanduhr) → UTC. In der Lücke der Sommerzeitumstellung (02:00–03:00) zählt die Zeit nach der Umstellung.</summary>
    public static DateTime NachUtc(DateTime ortszeit) => _ort.Zeitpunkt(ortszeit).UtcDateTime;

    /// <summary>UTC → Ortszeit (Wanduhr, ohne Kennzeichen).</summary>
    public static DateTime AusUtc(DateTime utc) => _ort.Lokal(new DateTimeOffset(DateTime.SpecifyKind(utc, DateTimeKind.Utc)));

    /// <summary>Zeitpunkt in der Anzeigezeitzone (für Datum, Uhrzeit, „heute“).</summary>
    public static DateTimeOffset Ortszeit(DateTimeOffset zeitpunkt) => TimeZoneInfo.ConvertTime(zeitpunkt, _ort.Zone);
}
