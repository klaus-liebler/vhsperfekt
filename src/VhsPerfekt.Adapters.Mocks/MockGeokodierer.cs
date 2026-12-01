using VhsPerfekt.Application.Programm;

namespace VhsPerfekt.Adapters.Mocks;

/// <summary>
/// Mock-Geokodierer: Ortsmittelpunkte der erfundenen Postleitzahlen der Demodaten (fiktiver Kreis Auental).
/// Unbekannte Postleitzahlen liefern nichts – dann rechnet das Honorarmodell mit der Pauschale aus dem Vertrag.
/// </summary>
public sealed class MockGeokodierer : IGeokodierer
{
    private static readonly Dictionary<string, (double, double)> Tabelle = new()
    {
        ["00110"] = (52.173, 7.527), // Wiesenau
        ["00120"] = (52.092, 7.609), // Brückenhain
        ["00130"] = (52.175, 7.633), // Lehmbeck
        ["00140"] = (52.280, 7.440), // Kalkbrügge
    };

    public (double Breite, double Laenge)? Postleitzahl(string? plz)
        => plz is not null && Tabelle.TryGetValue(plz.Trim(), out var k) ? k : null;
}
