using VhsPerfekt.Adapters.Mocks;
using VhsPerfekt.Application.Oberflaeche;
using VhsPerfekt.Application.Sicherheit;
using VhsPerfekt.Web.Components.Layout;

using CorePerfect.Oberflaeche.Befehle;

namespace VhsPerfekt.Web;

/// <summary>
/// Befehle für die Alles-Suche (Gruppe „Befehle“, QA-71) und die Tastaturbefehle (coreperfect): alle Menüpunkte und alle Funktionen aus dem
/// <see cref="Funktionskatalog"/> mit denselben Rechten wie bisher (aktive Rolle), dazu weitere Seiten. Jede Seite hat eine feste Nummer
/// für Alt+Nummer (Menü in <see cref="Hauptmenue"/>, weitere in <see cref="Zusatznummern"/>); Strg+K springt in die Alles-Suche, F8 öffnet
/// wie bisher die Schnellauswahl.
/// </summary>
public static class VhsPerfektBefehle
{
    public const string Suchfeld = "#vhs-allessuche";

    /// <summary>Feste Nummern der Funktionen ohne eigenen Menüpunkt (nach Titel im Funktionskatalog).</summary>
    public static readonly IReadOnlyDictionary<string, int> Zusatznummern = new Dictionary<string, int>(StringComparer.Ordinal)
    {
        ["Kurs anlegen"] = 12,
        ["Person anlegen"] = 27,
        ["Dubletten"] = 28,
        ["Rundschreiben"] = 29,
        ["GoBD-Prüfung"] = 32,
        ["Belege"] = 33,
        ["Mahnwesen"] = 34,
        ["Zahlungsläufe"] = 35,
        ["Kontoauszüge"] = 36,
        ["Honorare"] = 37,
        ["Meine Einstellungen"] = 71,
    };

    public static void Registrieren(BefehlsBauer b)
    {
        ArgumentNullException.ThrowIfNull(b);
        b.Suchfeld(Suchfeld, "Strg+K");
        b.Hinweis("F8", "Schnellauswahl für Anrufe und Anliegen am Tresen; darin 1 … 9 wählen");

        // Menüpunkte: Stichwörter und Rechte aus dem Funktionskatalog (gleiches Ziel)
        foreach (var p in Hauptmenue.Punkte)
        {
            var f = Funktionskatalog.Alle.FirstOrDefault(f => f.Ziel == p.Ziel);
            b.Ansicht(p.Titel, p.Ziel, f?.Stichwoerter, p.Gruppe, pruefung: f is null ? null : Recht(f), nummer: p.Nummer);
        }

        // Funktionen ohne eigenen Menüpunkt (Unterseiten, Reiter, Neuanlage)
        foreach (var f in Funktionskatalog.Alle.Where(f => Hauptmenue.Punkte.All(p => p.Ziel != f.Ziel) || Zusatznummern.ContainsKey(f.Titel)))
        {
            if (Hauptmenue.Punkte.Any(p => p.Ziel == f.Ziel && p.Titel == f.Titel))
            {
                continue;
            }

            var formular = f.Ziel.Contains("neu", StringComparison.Ordinal);
            var bereich = f.Ziel.StartsWith("finanzen", StringComparison.Ordinal) ? "Finanzen"
                : f.Ziel.StartsWith("personen", StringComparison.Ordinal) ? "Teilnahme"
                : f.Ziel.StartsWith("kurse", StringComparison.Ordinal) ? "Programm" : "Persönlich";
            var nummer = Zusatznummern.TryGetValue(f.Titel, out var n) ? n : (int?)null;
            if (formular)
            {
                b.Formular(f.Titel, f.Ziel, f.Stichwoerter, bereich, pruefung: Recht(f), nummer: nummer);
            }
            else
            {
                b.Ansicht(f.Titel, f.Ziel, f.Stichwoerter, bereich, pruefung: Recht(f), nummer: nummer);
            }
        }

        b.Bereich("Persönlich", g => g
            .Ansicht("Anmeldung und Sicherheit", "konto/sicherheit", "passwort zweiter faktor passkey", nummer: 72)
            .Ansicht("Zugänge verwalten", "verwaltung/zugaenge", "zugangslink sperren zweiter faktor", nummer: 73,
                pruefung: k => ValueTask.FromResult(MockAnmeldung.AlsBenutzer(k.Benutzer)?.Rolle == Rolle.Systemverwaltung))
            .Ansicht("Impressum", "impressum", "anbieter kontakt", nummer: 79, oeffentlich: true));
        b.Aktion("Tastenkürzel anzeigen", "coreperfect:kuerzel", "hilfe tastatur kürzel tastenkürzel", "Übersicht");

        b.Ausnehmen("/anmelden", "Anmeldeseite")
            .Ausnehmen("/anmelden/zweiter-faktor", "Schritt innerhalb der Anmeldung")
            .Ausnehmen("/zugang", "nur über den Zugangslink mit Token")
            .Ausnehmen("/Error", "Fehlerseite")
            .Ausnehmen("/not-found", "Seite für unbekannte Adressen")
            .Ausnehmen("/spielzeit", "Schulungsbetrieb, erreichbar über die Spielzeitleiste");
        foreach (var portal in new[]
                 {
                     "/portal/dozierende", "/portal/dozierende/anmelden", "/portal/dozierende/daten", "/portal/dozierende/honorar",
                     "/portal/dozierende/kurse", "/portal/dozierende/planung", "/portal/teilnehmende", "/portal/teilnehmende/anmelden",
                     "/portal/teilnehmende/buchen", "/portal/teilnehmende/buchungen", "/portal/teilnehmende/daten",
                     "/portal/teilnehmende/hilfe", "/portal/teilnehmende/unterlagen",
                 })
        {
            b.Ausnehmen(portal, "Portal für Kursleitungen bzw. Teilnehmende mit eigener Navigation; die Befehle gelten für die Verwaltung");
        }
    }

    private static Func<BefehlsKontext, ValueTask<bool>> Recht(Funktion f)
        => k => ValueTask.FromResult(MockAnmeldung.AlsBenutzer(k.Benutzer) is { } wer && f.Erlaubt(wer.Rolle));
}
