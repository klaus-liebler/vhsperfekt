using VhsPerfekt.Domain.Gemeinsam;
using VhsPerfekt.Domain.Programm;
using CorePerfect.Kalender;

namespace VhsPerfekt.Application.Anmeldung;

/// <summary>Kalenderdateien mit Kursterminen; geschrieben werden sie vom Baustein <see cref="Kalenderausgabe"/>.</summary>
public static class Kalenderdatei
{
    /// <summary>Termine eines Kurses als Anhang; Ausgefallenes fehlt.</summary>
    /// <param name="namen">Orte und Lehrkräfte zur Laufzeit (siehe <see cref="Programm.Namen"/>).</param>
    public static string Erzeugen(Kurs kurs, IEnumerable<Veranstaltung> termine, string einrichtung, DateTimeOffset jetzt, Programm.Namen namen)
    {
        ArgumentNullException.ThrowIfNull(kurs);
        return Kalenderausgabe.Erzeugen(new("-//VhsPerfekt//Kursanmeldung//DE", $"{kurs.Kursnummer} {kurs.Titel}"),
            termine.Where(v => !v.Ausgefallen).OrderBy(v => v.Beginn).Select(v =>
            {
                var dozent = namen.Dozent(v);
                return Termin(kurs, v, namen, $"{einrichtung}{(string.IsNullOrEmpty(dozent) ? "" : $", Leitung: {dozent}")}");
            }), jetzt);
    }

    /// <summary>Kalender über mehrere Kurse (Kalender-Abo der Kursleitung); ausgefallene Termine erscheinen als abgesagt.</summary>
    public static string Erzeugen(string name, IEnumerable<(Kurs Kurs, Veranstaltung Termin, string? Hinweis)> termine, string einrichtung, DateTimeOffset jetzt,
        Programm.Namen namen) =>
        Kalenderausgabe.Erzeugen(new("-//VhsPerfekt//Dozierendenportal//DE", name, Abrufabstand: TimeSpan.FromHours(4)),
            termine.OrderBy(t => t.Termin.Beginn).Select(t => Termin(t.Kurs, t.Termin, namen, t.Hinweis is null ? einrichtung : einrichtung + "\n" + t.Hinweis)), jetzt);

    private static Kalendertermin Termin(Kurs kurs, Veranstaltung v, Programm.Namen namen, string beschreibung) =>
        Kalendertermin.Um($"{v.Id:N}@vhsperfekt", $"{(v.Ausgefallen ? "ENTFÄLLT: " : "")}{kurs.Titel} ({kurs.Kursnummer}), Termin {v.Nummer}",
            Zeitzone.NachUtc(v.Beginn), Zeitzone.NachUtc(v.Ende)) with
        {
            Ort = namen.Orte(v.Orte), Beschreibung = beschreibung, Abgesagt = v.Ausgefallen,
        };
}
