using VhsPerfekt.Domain.Gemeinsam;

namespace VhsPerfekt.Domain.Statistik;

/// <summary>Gespeicherte SmartStatistik (QA-70): Beschreibung aus Katalogschlüsseln; Dimensionen und Filter in eigenen Tabellen (normalisiert).</summary>
public sealed class Smartstatistik
{
    private readonly List<Smartstatistikdimension> _dimensionen = [];
    private readonly List<Smartstatistikfilter> _filter = [];

    private Smartstatistik()
    {
        BesitzerKennung = Titel = Kennzahl = Darstellung = string.Empty;
    }

    public Guid Id { get; private set; }

    /// <summary>Kennung (Login) der Person, die sie angelegt hat.</summary>
    public string BesitzerKennung { get; private set; }

    public string Titel { get; private set; }

    public string Kennzahl { get; private set; }

    public DateOnly Von { get; private set; }

    public DateOnly Bis { get; private set; }

    public string Darstellung { get; private set; }

    /// <summary>Auch für andere sichtbar; jeder Lauf wird für die ausführende Person neu geprüft (Rolle, Mindestzellgröße).</summary>
    public bool Geteilt { get; private set; }

    public DateTimeOffset Angelegt { get; private set; }

    public IReadOnlyList<Smartstatistikdimension> Dimensionen => _dimensionen;

    public IReadOnlyList<Smartstatistikfilter> Filter => _filter;

    public Statistikbeschreibung Beschreibung => new(Kennzahl, _dimensionen.OrderBy(d => d.Reihenfolge).Select(d => d.Dimension).ToList(),
        _filter.GroupBy(f => f.Dimension).ToDictionary(g => g.Key, g => (IReadOnlyList<string>)g.Select(f => f.Wert).ToList()), Von, Bis, Darstellung);

    public static Smartstatistik Anlegen(string besitzer, string titel, string kennzahl, IReadOnlyList<string> dimensionen,
        IReadOnlyDictionary<string, IReadOnlyList<string>> filter, DateOnly von, DateOnly bis, string darstellung, bool geteilt, DateTimeOffset jetzt)
    {
        ArgumentNullException.ThrowIfNull(dimensionen);
        ArgumentNullException.ThrowIfNull(filter);
        var s = new Smartstatistik
        {
            Id = Ids.Neu(), BesitzerKennung = besitzer, Titel = titel.Trim(), Kennzahl = kennzahl, Von = von, Bis = bis, Darstellung = darstellung, Geteilt = geteilt,
            Angelegt = jetzt,
        };
        s._dimensionen.AddRange(dimensionen.Select((d, i) => new Smartstatistikdimension(s.Id, i, d)));
        s._filter.AddRange(filter.SelectMany(f => f.Value.Select(w => new Smartstatistikfilter(s.Id, f.Key, w))));
        return s;
    }
}

public sealed class Smartstatistikdimension
{
    private Smartstatistikdimension()
    {
        Dimension = string.Empty;
    }

    internal Smartstatistikdimension(Guid statistik, int reihenfolge, string dimension)
    {
        Id = Ids.Neu();
        SmartstatistikId = statistik;
        Reihenfolge = reihenfolge;
        Dimension = dimension;
    }

    public Guid Id { get; private set; }

    public Guid SmartstatistikId { get; private set; }

    public int Reihenfolge { get; private set; }

    public string Dimension { get; private set; }
}

public sealed class Smartstatistikfilter
{
    private Smartstatistikfilter()
    {
        Dimension = Wert = string.Empty;
    }

    internal Smartstatistikfilter(Guid statistik, string dimension, string wert)
    {
        Id = Ids.Neu();
        SmartstatistikId = statistik;
        Dimension = dimension;
        Wert = wert;
    }

    public Guid Id { get; private set; }

    public Guid SmartstatistikId { get; private set; }

    public string Dimension { get; private set; }

    public string Wert { get; private set; }
}

/// <summary>Ein Lauf (Ereignis): wer, welche Kennzahl, Probelauf oder echt, angenommen oder abgelehnt (mit Grund), Metadaten des Ergebnisses.</summary>
public sealed class Smartstatistiklauf
{
    private Smartstatistiklauf()
    {
        Kennung = Kennzahl = string.Empty;
    }

    public Guid Id { get; private set; }

    public string Kennung { get; private set; }

    public Guid? SmartstatistikId { get; private set; }

    public string Kennzahl { get; private set; }

    public bool Probelauf { get; private set; }

    public bool Abgelehnt => Grund is not null;

    public string? Grund { get; private set; }

    public int Zeilen { get; private set; }

    public int Unterdrueckt { get; private set; }

    public DateTimeOffset Zeitpunkt { get; private set; }

    public static Smartstatistiklauf Neu(string kennung, Guid? statistik, string kennzahl, bool probelauf, string? grund, int zeilen, int unterdrueckt, DateTimeOffset jetzt)
        => new()
        {
            Id = Ids.Neu(), Kennung = kennung, SmartstatistikId = statistik, Kennzahl = kennzahl, Probelauf = probelauf, Grund = grund, Zeilen = zeilen,
            Unterdrueckt = unterdrueckt, Zeitpunkt = jetzt,
        };
}

/// <summary>Grundgesamtheit eines echten Laufs als Pseudonyme – nur für den Differenzschutz, keine Rückverfolgung ohne die Datenbank.</summary>
public sealed class Smartstatistiklaufperson
{
    private Smartstatistiklaufperson()
    {
        Pseudonym = string.Empty;
    }

    public Smartstatistiklaufperson(Guid lauf, string pseudonym)
    {
        Id = Ids.Neu();
        SmartstatistiklaufId = lauf;
        Pseudonym = pseudonym;
    }

    public Guid Id { get; private set; }

    public Guid SmartstatistiklaufId { get; private set; }

    public string Pseudonym { get; private set; }
}
