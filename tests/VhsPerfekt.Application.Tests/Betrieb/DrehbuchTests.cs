using VhsPerfekt.Application.Betrieb;

namespace VhsPerfekt.Application.Tests.Betrieb;

/// <summary>Drehbuch des Schulungsbetriebs (QA-72): Zeitangaben, Reihenfolge, fällige Ereignisse je Zeitraum, Prüfung der Datei.</summary>
public class DrehbuchTests
{
    private static readonly TimeZoneInfo Zone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Berlin");
    private static readonly DateOnly Bezug = new(2026, 11, 30);

    private static Drehbuchereignis E(string id, string zeit, string art = "telefon") => new(id, zeit, art, id, "", new Dictionary<string, string>());

    [Theory]
    [InlineData("mo 09:10", 0, 9, 10)]
    [InlineData("so 19:00", 6, 19, 0)]
    [InlineData("mo2 07:00", 7, 7, 0)]
    [InlineData("FR2 13:30", 11, 13, 30)]
    public void Zeit_ist_Wochentag_und_Uhrzeit_relativ_zum_Bezugstag(string zeit, int tage, int stunden, int minuten)
        => Drehbuchereignis.Versatzzeit(zeit).ShouldBe(new TimeSpan(tage, stunden, minuten, 0));

    [Theory]
    [InlineData("montag 09:10")]
    [InlineData("mo 9 Uhr")]
    [InlineData("mo3 09:00")]
    [InlineData("")]
    public void Ungueltige_Zeit_wird_abgelehnt(string zeit) => Should.Throw<FormatException>(() => Drehbuchereignis.Versatzzeit(zeit));

    [Fact]
    public void Faellig_sind_Ereignisse_im_halboffenen_Zeitraum_in_zeitlicher_Reihenfolge()
    {
        var buch = new Drehbuch([E("b", "mo 10:00"), E("a", "mo 09:00"), E("c", "di 08:00")]);
        buch.Ereignisse.Select(e => e.Id).ShouldBe(["a", "b", "c"]);

        var neun = Drehbuch.Zeitpunkt(buch.Ereignisse[0], Bezug, Zone);
        neun.ShouldBe(new DateTimeOffset(2026, 11, 30, 9, 0, 0, TimeSpan.FromHours(1)));

        // (von, bis]: ein Ereignis genau auf „von“ ist schon gelaufen, eines genau auf „bis“ ist fällig – so läuft jedes genau einmal.
        buch.Faellig(neun, neun.AddHours(1), Bezug, Zone).Select(e => e.Id).ShouldBe(["b"]);
        buch.Faellig(neun.AddMinutes(-1), neun.AddDays(2), Bezug, Zone).Select(e => e.Id).ShouldBe(["a", "b", "c"]);
        buch.Faellig(neun.AddDays(2), neun.AddDays(3), Bezug, Zone).ShouldBeEmpty();
    }

    [Fact]
    public void Doppelte_Id_und_unbekannte_Art_werden_abgelehnt()
    {
        Should.Throw<FormatException>(() => new Drehbuch([E("x", "mo 09:00"), E("x", "di 09:00")])).Message.ShouldContain("mehrfach");
        Should.Throw<FormatException>(() => new Drehbuch([E("x", "mo 09:00", "fax")])).Message.ShouldContain("unbekannte Art");
    }

    [Fact]
    public void Datei_mit_Kommentaren_wird_gelesen()
    {
        var buch = Drehbuch.Lesen("""
            // Kommentar
            { "ereignisse": [ { "id": "mo-1", "zeit": "mo 08:00", "art": "eingang", "titel": "Mail", "daten": { "kanal": "Brief", "absender": "X" } }, ] }
            """);
        var e = buch.Ereignisse.ShouldHaveSingleItem();
        e.Wert("kanal").ShouldBe("Brief");
        e.Wert("fehlt").ShouldBeNull();
        e.Erwartet.ShouldBe(string.Empty);
        Should.Throw<InvalidOperationException>(() => e.Pflicht("betreff")).Message.ShouldContain("betreff");
    }
}
