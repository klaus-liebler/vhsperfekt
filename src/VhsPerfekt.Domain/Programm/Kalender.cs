using VhsPerfekt.Domain.Gemeinsam;

namespace VhsPerfekt.Domain.Programm;

/// <summary>Schulferien (pflegbare Tabelle; Quelle: Schulministerium des Landes).</summary>
public sealed class Ferienzeitraum
{
    private Ferienzeitraum()
    {
        Name = string.Empty;
        Bundesland = "NRW";
    }

    public Ferienzeitraum(string name, DateOnly von, DateOnly bisEinschliesslich, string bundesland = "NRW", string? quelle = null, string? herkunftskennung = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        if (bisEinschliesslich < von)
        {
            throw new ArgumentException("Das Ende der Ferien liegt vor dem Beginn.", nameof(bisEinschliesslich));
        }

        Id = Ids.Neu();
        Name = name.Trim();
        Von = von;
        Bis = bisEinschliesslich;
        Bundesland = bundesland;
        Quelle = string.IsNullOrWhiteSpace(quelle) ? null : quelle.Trim();
        Herkunftskennung = string.IsNullOrWhiteSpace(herkunftskennung) ? null : herkunftskennung.Trim();
    }

    public Guid Id { get; private set; }

    public string Name { get; private set; }

    public DateOnly Von { get; private set; }

    /// <summary>Letzter Ferientag (einschließlich).</summary>
    public DateOnly Bis { get; private set; }

    public string Bundesland { get; private set; }

    /// <summary>Woher die Angabe stammt, z. B. die amtliche Ferienordnung.</summary>
    public string? Quelle { get; private set; }

    /// <summary>Kennung des Eintrags in der Kalenderdatei (UID), damit ein erneuter Import ihn wiedererkennt; leer bei Eingabe von Hand.</summary>
    public string? Herkunftskennung { get; private set; }

    /// <summary>Verknüpft einen schon vorhandenen Zeitraum mit seinem Eintrag in der Kalenderdatei.</summary>
    public void KennungSetzen(string herkunftskennung)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(herkunftskennung);
        Herkunftskennung = herkunftskennung.Trim();
    }

    /// <summary>Übernimmt geänderte Tage aus einer neueren Kalenderdatei; der Name bleibt.</summary>
    public void ZeitraumAendern(DateOnly von, DateOnly bisEinschliesslich, string quelle)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(quelle);
        if (bisEinschliesslich < von)
        {
            throw new ArgumentException("Das Ende der Ferien liegt vor dem Beginn.", nameof(bisEinschliesslich));
        }

        Von = von;
        Bis = bisEinschliesslich;
        Quelle = quelle.Trim();
    }

    public bool Enthaelt(DateOnly tag) => Von <= tag && tag <= Bis;
}

/// <summary>
/// Länderkonfiguration (NFA-13): was vom Bundesland abhängt. Die Feiertagsberechnung selbst kommt aus coreperfect und wird in der
/// Anwendungsschicht angebunden, damit der Fachkern ohne Abhängigkeiten bleibt.
/// </summary>
public interface ILandesregeln
{
    /// <summary>Kürzel, wie es am Ferienzeitraum gespeichert wird, z. B. „NRW“.</summary>
    string Kuerzel { get; }

    /// <summary>Amtlicher Name für die Oberfläche, z. B. „Nordrhein-Westfalen“.</summary>
    string Land { get; }

    /// <summary>Erstes und letztes Jahr, für das Feiertage berechnet werden.</summary>
    (int Von, int Bis) Feiertagsjahre { get; }

    /// <summary>Landesweite gesetzliche Feiertage des Jahres, nach Datum.</summary>
    IReadOnlyList<(DateOnly Datum, string Name)> Feiertage(int jahr);

    /// <summary>Name des Feiertags an diesem Tag; <c>null</c>, wenn keiner ist.</summary>
    string? Feiertag(DateOnly tag);

    DateOnly Ostersonntag(int jahr);
}

/// <summary>Kalender für die Planung: Feiertage des Bundeslands und Schulferien.</summary>
public sealed class Kalender(IEnumerable<Ferienzeitraum> ferien, ILandesregeln regeln)
{
    private readonly IReadOnlyList<Ferienzeitraum> _ferien = ferien.ToList();

    public string? Feiertag(DateOnly tag) => regeln.Feiertag(tag);

    public string? Ferien(DateOnly tag) => _ferien.FirstOrDefault(f => f.Enthaelt(tag))?.Name;
}
