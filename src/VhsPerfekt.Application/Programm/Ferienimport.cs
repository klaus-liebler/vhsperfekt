using VhsPerfekt.Domain.Programm;
using Kalendereintrag = CorePerfect.Kalender.Ferienzeitraum;

namespace VhsPerfekt.Application.Programm;

/// <summary>Was beim Übernehmen mit einem Eintrag der Kalenderdatei geschieht.</summary>
public enum Ferienimportart
{
    /// <summary>Wird neu eingetragen.</summary>
    Neu,

    /// <summary>Schon eingetragen, aber mit anderen Tagen: Die Tage werden übernommen.</summary>
    Geaendert,

    /// <summary>Schon eingetragen, nichts zu tun.</summary>
    Vorhanden,
}

/// <param name="Hinweis">Bisherige Tage, abweichender Name oder Überschneidung; leer, wenn nichts zu beachten ist.</param>
public sealed record Ferienimportzeile(string Name, DateOnly Von, DateOnly Bis, Ferienimportart Art, string? Hinweis = null);

/// <param name="Uebersprungen">Nicht lesbare Einträge der Datei, mit Grund.</param>
public sealed record Ferienimportvorschau(IReadOnlyList<Ferienimportzeile> Zeilen, IReadOnlyList<string> Uebersprungen)
{
    public int Neu => Zeilen.Count(z => z.Art == Ferienimportart.Neu);

    public int Geaendert => Zeilen.Count(z => z.Art == Ferienimportart.Geaendert);

    public int Vorhanden => Zeilen.Count(z => z.Art == Ferienimportart.Vorhanden);
}

/// <summary>Abgleich einer Kalenderdatei mit den eingetragenen Schulferien; Vorschau und Übernehmen rechnen dasselbe.</summary>
internal static class Ferienimport
{
    /// <summary>Weiter liegt eine Verschiebung derselben Ferien nie; sonst hat die Quelle die Kennung in einem anderen Jahr wiederverwendet.</summary>
    private const int HoechstensVerschoben = 180;

    internal sealed record Schritt(Kalendereintrag Eintrag, Ferienzeitraum? Vorhanden, Ferienimportzeile Zeile);

    public static IReadOnlyList<Schritt> Planen(IReadOnlyList<Kalendereintrag> eintraege, IReadOnlyList<Ferienzeitraum> eingetragen)
    {
        // Erst alle Kennungen, dann gleiche Tage: So nimmt kein Eintrag einem anderen seinen wiedererkannten Zeitraum weg.
        var zuordnung = new Dictionary<Kalendereintrag, Ferienzeitraum>();
        foreach (var e in eintraege.Where(e => e.Kennung is not null))
        {
            var treffer = eingetragen.Where(f => f.Herkunftskennung == e.Kennung && Abstand(f, e) <= HoechstensVerschoben && !zuordnung.ContainsValue(f))
                .OrderBy(f => Abstand(f, e)).ThenBy(f => f.Id).FirstOrDefault();
            if (treffer is not null)
            {
                zuordnung[e] = treffer;
            }
        }

        foreach (var e in eintraege.Where(e => !zuordnung.ContainsKey(e)))
        {
            var treffer = eingetragen.Where(f => f.Von == e.Von && f.Bis == e.Bis && !zuordnung.ContainsValue(f)).OrderBy(f => f.Id).FirstOrDefault();
            if (treffer is not null)
            {
                zuordnung[e] = treffer;
            }
        }

        return eintraege.Select(e =>
        {
            var f = zuordnung.GetValueOrDefault(e);
            var art = f is null ? Ferienimportart.Neu : f.Von == e.Von && f.Bis == e.Bis ? Ferienimportart.Vorhanden : Ferienimportart.Geaendert;
            var hinweise = new List<string>();
            if (f is not null && art == Ferienimportart.Geaendert)
            {
                hinweise.Add($"bisher {f.Von:dd.MM.yyyy}–{f.Bis:dd.MM.yyyy}");
            }

            if (f is not null && f.Name != e.Name)
            {
                hinweise.Add($"eingetragen als „{f.Name}“");
            }

            if (art != Ferienimportart.Vorhanden
                && eingetragen.Where(x => !zuordnung.ContainsValue(x) && x.Von <= e.Bis && e.Von <= x.Bis).OrderBy(x => x.Von).ThenBy(x => x.Id).FirstOrDefault() is { } x)
            {
                hinweise.Add($"überschneidet sich mit „{x.Name}“ ({x.Von:dd.MM.yyyy}–{x.Bis:dd.MM.yyyy})");
            }

            return new Schritt(e, f, new(e.Name, e.Von, e.Bis, art, hinweise.Count == 0 ? null : string.Join("; ", hinweise)));
        }).ToList();
    }

    private static int Abstand(Ferienzeitraum f, Kalendereintrag e) => Math.Abs(f.Von.DayNumber - e.Von.DayNumber);
}
