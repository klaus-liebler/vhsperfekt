using VhsPerfekt.Domain.Programm;
using Webkern.Kalender;

namespace VhsPerfekt.Application.Programm;

/// <summary>Länderkonfiguration über dem Baustein Webkern.Kalender. Stufe 1: nur Nordrhein-Westfalen (NFA-13).</summary>
public sealed class Landesregeln : ILandesregeln
{
    private readonly Bundesland land;

    private Landesregeln(Bundesland land, string kuerzel) => (this.land, Kuerzel) = (land, kuerzel);

    public static ILandesregeln Nrw { get; } = new Landesregeln(Bundesland.NordrheinWestfalen, "NRW");

    public string Kuerzel { get; }

    public string Land => land.Name();

    public (int Von, int Bis) Feiertagsjahre => (Webkern.Kalender.Feiertage.ErstesJahr, Webkern.Kalender.Feiertage.LetztesJahr);

    public IReadOnlyList<(DateOnly Datum, string Name)> Feiertage(int jahr)
        => Webkern.Kalender.Feiertage.Fuer(jahr, land).Where(f => f.Landesweit).Select(f => (f.Datum, f.Name)).ToList();

    public string? Feiertag(DateOnly tag) => Webkern.Kalender.Feiertage.Am(tag, land) is { Landesweit: true } f ? f.Name : null;

    public DateOnly Ostersonntag(int jahr) => Webkern.Kalender.Feiertage.Ostersonntag(jahr);
}
