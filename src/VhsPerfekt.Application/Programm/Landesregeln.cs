using VhsPerfekt.Domain.Programm;
using CorePerfect.Kalender;

namespace VhsPerfekt.Application.Programm;

/// <summary>Länderkonfiguration über dem Baustein CorePerfect.Kalender. Stufe 1: nur Nordrhein-Westfalen (NFA-13).</summary>
public sealed class Landesregeln : ILandesregeln
{
    private readonly Bundesland land;

    private Landesregeln(Bundesland land, string kuerzel) => (this.land, Kuerzel) = (land, kuerzel);

    public static ILandesregeln Nrw { get; } = new Landesregeln(Bundesland.NordrheinWestfalen, "NRW");

    public string Kuerzel { get; }

    public string Land => land.Name();

    public (int Von, int Bis) Feiertagsjahre => (CorePerfect.Kalender.Feiertage.ErstesJahr, CorePerfect.Kalender.Feiertage.LetztesJahr);

    public IReadOnlyList<(DateOnly Datum, string Name)> Feiertage(int jahr)
        => CorePerfect.Kalender.Feiertage.Fuer(jahr, land).Where(f => f.Landesweit).Select(f => (f.Datum, f.Name)).ToList();

    public string? Feiertag(DateOnly tag) => CorePerfect.Kalender.Feiertage.Am(tag, land) is { Landesweit: true } f ? f.Name : null;

    public DateOnly Ostersonntag(int jahr) => CorePerfect.Kalender.Feiertage.Ostersonntag(jahr);
}
