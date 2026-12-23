using VhsPerfekt.Application.Sicherheit;

using CorePerfect.Sprache;

namespace VhsPerfekt.Application.Oberflaeche;

/// <summary>Eine Seite oder Funktion der Verwaltung, die die Alles-Suche findet (QA-61).</summary>
/// <param name="Titel">So heißt die Funktion in der Oberfläche.</param>
/// <param name="Ziel">Seitenpfad (mit Tab oder Anker).</param>
/// <param name="Stichwoerter">Weitere Wörter, unter denen man sie sucht („Mahnung“ → Mahnwesen).</param>
/// <param name="Rollen">Wer sie öffnen darf; leer = alle Verwaltungsrollen.</param>
public sealed record Funktion(string Titel, string Ziel, string Stichwoerter, IReadOnlyList<Rolle> Rollen)
{
    public bool Erlaubt(Rolle? rolle) => Rollen.Count == 0 || rolle is { } r && Rollen.Contains(r);
}

/// <summary>
/// Funktionen der Verwaltung für die Alles-Suche: Navigation und häufige Unterseiten. Die Rollen spiegeln die Rechteprüfung der Dienste;
/// die Suche zeigt nur, was die aktive Rolle auch öffnen darf. Titel und Stichwörter sind für die Sprachpakete markiert (<c>Texte.N</c>).
/// </summary>
public static class Funktionskatalog
{
    private static readonly Rolle[] Finanzen = Application.Finanzen.Finanzrollen.Lesen;
    private static readonly Rolle[] Buchen = Application.Finanzen.Finanzrollen.Buchen;

    public static IReadOnlyList<Funktion> Alle { get; } =
    [
        new(Texte.N("Startseite"), "", Texte.N("Stichwörter", "start übersicht was steht an"), []),
        new(Texte.N("Aufgaben"), "aufgaben", Texte.N("Stichwörter", "wiedervorlage korb erledigen"), []),
        new(Texte.N("Dashboard"), "dashboard", Texte.N("Stichwörter", "kennzahlen übersicht"), []),
        new(Texte.N("Hilfe"), "hilfe", Texte.N("Stichwörter", "bedienung anleitung tour tastenkürzel"), []),
        new(Texte.N("Kurse"), "kurse", Texte.N("Stichwörter", "programm kursliste veranstaltung"), []),
        new(Texte.N("Kurs anlegen"), "kurse/neu", Texte.N("Stichwörter", "neuer kurs"), []),
        new(Texte.N("Raumplan"), "raumplan", Texte.N("Stichwörter", "belegung räume woche"), []),
        new(Texte.N("Orte und Räume"), "orte", Texte.N("Stichwörter", "raum gebäude außenstelle"), []),
        new(Texte.N("Schlüssel"), "schluessel", Texte.N("Stichwörter", "transponder schließanlage ausgabe rückgabe"), Programm.SchluesselDienst.Rollen),
        new(Texte.N("Info-Monitore"), "monitore", Texte.N("Stichwörter", "bildschirm foyer heute im haus aushang"), Programm.InfomonitorDienst.PflegeRollen),
        new(Texte.N("Qualifikationen"), "qualifikationen", Texte.N("Stichwörter", "nachweis zulassung kursleitung"), []),
        new(Texte.N("Ferien und Feiertage"), "ferien", Texte.N("Stichwörter", "schulferien feiertag"), []),
        new(Texte.N("Anmeldung"), "anmeldung", Texte.N("Stichwörter", "buchen tresen anmelden warteliste"), []),
        new(Texte.N("Personen"), "personen", Texte.N("Stichwörter", "teilnehmende kursleitung kunden adresse"), []),
        new(Texte.N("Person anlegen"), "personen?neu=1", Texte.N("Stichwörter", "neue person"), []),
        new(Texte.N("Dubletten"), "personen/dubletten", Texte.N("Stichwörter", "doppelt zusammenführen"), []),
        new(Texte.N("Anwesenheit"), "anwesenheit", Texte.N("Stichwörter", "check-in liste anwesend"), []),
        new(Texte.N("Unterrichts-Apps"), "unterrichts-apps", Texte.N("Stichwörter", "podium quiz abstimmung lern-app h5p werkzeug"), []),
        new(Texte.N("Integrationskurse"), "integration", Texte.N("Stichwörter", "bamf integration lichtbild fahrtkosten"), []),
        new(Texte.N("Anliegen der Kursleitungen"), "portal-anliegen", Texte.N("Stichwörter", "portal verfügbarkeit kursvorschlag"), []),
        new(Texte.N("Finanzen"), "finanzen", Texte.N("Stichwörter", "rechnung beleg buchhaltung"), Finanzen),
        new(Texte.N("GoBD-Prüfung"), "finanzen?tab=pruefung", Texte.N("Stichwörter", "gobd export prüfer kette"), Application.Finanzen.GobdDienst.PruefRollen),
        new(Texte.N("Belege"), "finanzen?tab=belege", Texte.N("Stichwörter", "rechnung gutschrift storno"), Finanzen),
        new(Texte.N("Mahnwesen"), "finanzen?tab=mahnwesen", Texte.N("Stichwörter", "mahnung mahnlauf zahlungserinnerung"), Buchen),
        new(Texte.N("Zahlungsläufe"), "finanzen?tab=zahlungen", Texte.N("Stichwörter", "lastschrift sepa einzug"), Buchen),
        new(Texte.N("Kontoauszüge"), "finanzen?tab=konto", Texte.N("Stichwörter", "zahlungseingang camt bank"), Buchen),
        new(Texte.N("Honorare"), "finanzen?tab=honorare", Texte.N("Stichwörter", "honorar abrechnung kursleitung"), Buchen),
        new(Texte.N("Postausgang"), "postausgang", Texte.N("Stichwörter", "mail brief versand"), []),
        new(Texte.N("Rundschreiben"), "personen", Texte.N("Stichwörter", "serienmail newsletter rundmail"), []),
        new(Texte.N("Vorlagen"), "vorlagen", Texte.N("Stichwörter", "textvorlage mail brief"), []),
        new(Texte.N("Protokoll"), "protokoll", Texte.N("Stichwörter", "audit änderungen wer"), []),
        new(Texte.N("Datenschutz"), "datenschutz", Texte.N("Stichwörter", "löschen auskunft sperre aufbewahrung"), []),
        new(Texte.N("Auswertungen"), "auswertungen", Texte.N("Stichwörter", "statistik export excel"), Betrieb.Auswertungsrollen.Lesen),
        new(Texte.N("Import"), "import", Texte.N("Stichwörter", "kufer altdaten csv"), Betrieb.Betriebsrollen.Import),
        new(Texte.N("Betrieb und Sicherung"), "betrieb", Texte.N("Stichwörter", "sicherung backup wiederherstellung"), Betrieb.Betriebsrollen.Sicherung),
        new(Texte.N("Einstellungen"), "einstellungen", Texte.N("Stichwörter", "logo website benutzer konto"), []),
        new(Texte.N("Meine Einstellungen"), "meine-einstellungen", Texte.N("Stichwörter", "ansprache du sie"), []),
        new(Texte.N("Dokumentation"), "dokumentation", Texte.N("Stichwörter", "spezifikation kommentare"), Dokumentation.KommentarDienst.Rollen),
    ];
}
