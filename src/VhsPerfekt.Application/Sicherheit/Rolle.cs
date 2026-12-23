using CorePerfect.Sprache;

namespace VhsPerfekt.Application.Sicherheit;

/// <summary>
/// Fachliche Rollen. Ein Benutzer kann mehrere haben; nach der Anmeldung wählt er die aktive Rolle.
/// </summary>
public enum Rolle
{
    Leitung,
    Verwaltungsleitung,
    Fachbereichsleitung,
    Teilnehmerservice,
    Buchhaltung,
    IntegrationskursTeam,
    Systemverwaltung,

    /// <summary>Kursleitung: sieht und erfasst die Anwesenheit eigener Veranstaltungen.</summary>
    Dozierende,

    /// <summary>Betriebs- oder Rechnungsprüfung: liest Finanzdaten und Protokoll, exportiert, ändert nichts (FA-132).</summary>
    Pruefung,

    /// <summary>Teilnehmende im Teilnehmendenportal: nur eigene Daten und Buchungen (bzw. per Buchungsvollmacht). Am Ende, damit gespeicherte Werte gleich bleiben.</summary>
    Teilnehmende,
}

public static class RollenExtensions
{
    /// <summary>Deutscher Anzeigename (Schlüssel der Sprachpakete; in der Oberfläche über <c>T[…]</c> anzeigen).</summary>
    public static string Anzeigename(this Rolle rolle) => rolle switch
    {
        Rolle.Leitung => Texte.N("Leitung"),
        Rolle.Verwaltungsleitung => Texte.N("Verwaltungsleitung"),
        Rolle.Fachbereichsleitung => Texte.N("Fachbereichsleitung"),
        Rolle.Teilnehmerservice => Texte.N("Teilnehmerservice"),
        Rolle.Buchhaltung => Texte.N("Buchhaltung"),
        Rolle.IntegrationskursTeam => Texte.N("Integrationskurs-Team"),
        Rolle.Systemverwaltung => Texte.N("Systemverwaltung"),
        Rolle.Dozierende => Texte.N("Dozierende"),
        Rolle.Teilnehmende => Texte.N("Teilnehmende"),
        Rolle.Pruefung => Texte.N("Prüfung (nur lesen)"),
        _ => rolle.ToString(),
    };

    /// <summary>Liest eine Rolle aus ihrem Anzeigenamen ("Integrationskurs-Team") oder technischen Namen.</summary>
    public static bool TryParse(string? text, out Rolle rolle)
    {
        rolle = default;
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        foreach (var r in Enum.GetValues<Rolle>())
        {
            if (string.Equals(r.Anzeigename(), text.Trim(), StringComparison.OrdinalIgnoreCase)
                || string.Equals(r.ToString(), text.Trim(), StringComparison.OrdinalIgnoreCase))
            {
                rolle = r;
                return true;
            }
        }

        return false;
    }
}
