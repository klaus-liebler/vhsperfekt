namespace VhsPerfekt.Web.Components.Layout;

/// <summary>Ein Punkt des Hauptmenüs mit fester Nummer für Alt+Nummer.</summary>
public sealed record Navigationspunkt(string Gruppe, string Titel, string Ziel, int Nummer, string? Gesperrt = null);

/// <summary>
/// Hauptmenü (eine Quelle für <see cref="MainLayout"/> und die Befehlssuche, <see cref="VhsPerfektBefehle"/>). Jeder Punkt hat eine feste
/// Nummer für Alt+Nummer (Alt halten, Ziffern tippen, loslassen) – fest vergeben, nicht aus der Reihenfolge errechnet: 1–10 die ersten
/// zehn Menüpunkte (Übersicht, Programm), 11–19 weiteres Programm, 21–29 Teilnahme, 31–39 Finanzen, 40–49 Verwaltung, 71–79 Persönlich.
/// Nummern nie umnummerieren, nur neue vergeben. Rechte: wie in der Alles-Suche aus dem <see cref="Application.Oberflaeche.Funktionskatalog"/>.
/// </summary>
public static class Hauptmenue
{
    public static IReadOnlyList<Navigationspunkt> Punkte { get; } =
    [
        new("Übersicht", "Start", "", 1),
        new("Übersicht", "Aufgaben", "aufgaben", 2),
        new("Übersicht", "Dashboard", "dashboard", 3),
        new("Übersicht", "Hilfe", "hilfe", 4),
        new("Programm", "Kurse", "kurse", 5),
        new("Programm", "Raumplan", "raumplan", 6),
        new("Programm", "Orte", "orte", 7),
        new("Programm", "Info-Monitore", "monitore", 8),
        new("Programm", "Schlüssel", "schluessel", 9),
        new("Programm", "Qualifikationen", "qualifikationen", 10),
        new("Programm", "Ferien und Feiertage", "ferien", 11),
        new("Teilnahme", "Anmeldung", "anmeldung", 21),
        new("Teilnahme", "Personen", "personen", 22),
        new("Teilnahme", "Anwesenheit", "anwesenheit", 23),
        new("Teilnahme", "Unterrichts-Apps", "unterrichts-apps", 24),
        new("Teilnahme", "Integrationskurse", "integration", 25),
        new("Teilnahme", "Anliegen Kursleitungen", "portal-anliegen", 26),
        new("Verwaltung", "Finanzen", "finanzen", 31),
        new("Verwaltung", "Postausgang", "postausgang", 40),
        new("Verwaltung", "Vorlagen", "vorlagen", 41),
        new("Verwaltung", "Protokoll", "protokoll", 42),
        new("Verwaltung", "Datenschutz", "datenschutz", 43),
        new("Verwaltung", "Auswertungen", "auswertungen", 44),
        new("Verwaltung", "SmartStatistics", "statistik", 45),
        new("Verwaltung", "Import", "import", 46),
        new("Verwaltung", "Betrieb", "betrieb", 47),
        new("Verwaltung", "Einstellungen", "einstellungen", 48),
        new("Verwaltung", "Dokumentation", "dokumentation", 49),
    ];
}
