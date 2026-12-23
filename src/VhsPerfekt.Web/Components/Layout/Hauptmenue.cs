using CorePerfect.Sprache;

namespace VhsPerfekt.Web.Components.Layout;

/// <summary>Ein Punkt des Hauptmenüs mit fester Nummer für Alt+Nummer.</summary>
public sealed record Navigationspunkt(string Gruppe, string Titel, string Ziel, int Nummer, string? Gesperrt = null);

/// <summary>
/// Hauptmenü (eine Quelle für <see cref="MainLayout"/> und die Befehlssuche, <see cref="VhsPerfektBefehle"/>). Jeder Punkt hat eine feste
/// Nummer für Alt+Nummer (Alt halten, Ziffern tippen, loslassen) – fest vergeben, nicht aus der Reihenfolge errechnet: 1–10 die ersten
/// zehn Menüpunkte (Übersicht, Programm), 11–19 weiteres Programm, 21–29 Teilnahme, 31–39 Finanzen, 40–49 Verwaltung, 71–79 Persönlich.
/// Nummern nie umnummerieren, nur neue vergeben. Gruppe und Titel sind deutsch (Schlüssel der Sprachpakete); angezeigt über <c>T[…]</c>. Rechte: wie in der Alles-Suche aus dem <see cref="Application.Oberflaeche.Funktionskatalog"/>.
/// </summary>
public static class Hauptmenue
{
    public static IReadOnlyList<Navigationspunkt> Punkte { get; } =
    [
        new(Texte.N("Übersicht"), Texte.N("Start"), "", 1),
        new(Texte.N("Übersicht"), Texte.N("Aufgaben"), "aufgaben", 2),
        new(Texte.N("Übersicht"), Texte.N("Dashboard"), "dashboard", 3),
        new(Texte.N("Übersicht"), Texte.N("Hilfe"), "hilfe", 4),
        new(Texte.N("Programm"), Texte.N("Kurse"), "kurse", 5),
        new(Texte.N("Programm"), Texte.N("Raumplan"), "raumplan", 6),
        new(Texte.N("Programm"), Texte.N("Orte"), "orte", 7),
        new(Texte.N("Programm"), Texte.N("Info-Monitore"), "monitore", 8),
        new(Texte.N("Programm"), Texte.N("Schlüssel"), "schluessel", 9),
        new(Texte.N("Programm"), Texte.N("Qualifikationen"), "qualifikationen", 10),
        new(Texte.N("Programm"), Texte.N("Ferien und Feiertage"), "ferien", 11),
        new(Texte.N("Teilnahme"), Texte.N("Anmeldung"), "anmeldung", 21),
        new(Texte.N("Teilnahme"), Texte.N("Personen"), "personen", 22),
        new(Texte.N("Teilnahme"), Texte.N("Anwesenheit"), "anwesenheit", 23),
        new(Texte.N("Teilnahme"), Texte.N("Unterrichts-Apps"), "unterrichts-apps", 24),
        new(Texte.N("Teilnahme"), Texte.N("Integrationskurse"), "integration", 25),
        new(Texte.N("Teilnahme"), Texte.N("Anliegen Kursleitungen"), "portal-anliegen", 26),
        new(Texte.N("Verwaltung"), Texte.N("Finanzen"), "finanzen", 31),
        new(Texte.N("Verwaltung"), Texte.N("Postausgang"), "postausgang", 40),
        new(Texte.N("Verwaltung"), Texte.N("Vorlagen"), "vorlagen", 41),
        new(Texte.N("Verwaltung"), Texte.N("Protokoll"), "protokoll", 42),
        new(Texte.N("Verwaltung"), Texte.N("Datenschutz"), "datenschutz", 43),
        new(Texte.N("Verwaltung"), Texte.N("Auswertungen"), "auswertungen", 44),
        new(Texte.N("Verwaltung"), Texte.N("SmartStatistics"), "statistik", 45),
        new(Texte.N("Verwaltung"), Texte.N("Import"), "import", 46),
        new(Texte.N("Verwaltung"), Texte.N("Betrieb"), "betrieb", 47),
        new(Texte.N("Verwaltung"), Texte.N("Einstellungen"), "einstellungen", 48),
        new(Texte.N("Verwaltung"), Texte.N("Dokumentation"), "dokumentation", 49),
    ];
}
