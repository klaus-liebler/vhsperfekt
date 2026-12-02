using VhsPerfekt.Application.Sicherheit;

namespace VhsPerfekt.Application.Aufgaben;

/// <summary>
/// Welche automatischen Schritte die Startseite („Heute automatisch erledigt“) der aktiven Rolle zeigt (QA-47).
/// Finanzschritte (Lastschrift, Mahnvorschläge, Honorare …) sehen Buchhaltung, Verwaltungsleitung und Leitung,
/// Integrationskursschritte das Integrationskurs-Team, Verwaltungsleitung und Leitung; alles andere sehen alle.
/// Einrichtungsschritte (Start- und Demodaten) erscheinen nicht – sie stehen weiter im Protokoll.
/// </summary>
public static class AutomatikRelevanz
{
    private static readonly Rolle[] Finanzen = [Rolle.Buchhaltung, Rolle.Verwaltungsleitung, Rolle.Leitung];
    private static readonly Rolle[] Integration = [Rolle.IntegrationskursTeam, Rolle.Verwaltungsleitung, Rolle.Leitung];

    public static bool FuerRolle(Rolle? rolle, string aktion)
    {
        if (Bereich(aktion, "Demodaten") || Bereich(aktion, "Startdaten") || Bereich(aktion, "Testdaten"))
        {
            return false;
        }

        if (Bereich(aktion, "Finanzen"))
        {
            return rolle is { } r && Finanzen.Contains(r);
        }

        if (Bereich(aktion, "Integration"))
        {
            return rolle is { } r && Integration.Contains(r);
        }

        return true;
    }

    private static bool Bereich(string aktion, string bereich)
        => aktion.StartsWith(bereich + ".", StringComparison.Ordinal);
}
