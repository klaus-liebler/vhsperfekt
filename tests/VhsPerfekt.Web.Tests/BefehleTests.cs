using System.Security.Claims;

using Microsoft.Extensions.DependencyInjection;

using VhsPerfekt.Adapters.Mocks;
using VhsPerfekt.Application.Oberflaeche;
using VhsPerfekt.Application.Sicherheit;
using VhsPerfekt.Web.Components;
using VhsPerfekt.Web.Components.Layout;

using CorePerfect.Oberflaeche;
using CorePerfect.Oberflaeche.Befehle;
using CorePerfect.Oberflaeche.Suche;

namespace VhsPerfekt.Web.Tests;

/// <summary>Befehle und Tastaturbefehle (QA-71): Gruppe „Befehle“ der Alles-Suche, feste Nummern, Rechte nach aktiver Rolle.</summary>
public sealed class BefehleTests
{
    private static readonly Befehlsregister Register = Befehlsregister.Erstellen(VhsPerfektBefehle.Registrieren);

    private static ClaimsPrincipal Als(Rolle rolle) => MockAnmeldung.Anmelden(new Benutzer("test", "Test Person", rolle), "Test");

    private static async Task<IReadOnlyList<string?>> Ziele(string eingabe, Rolle rolle)
    {
        var suche = new ServiceCollection().AddAuthorizationCore().AddLogging().AddBefehle(VhsPerfektBefehle.Registrieren)
            .BuildServiceProvider().CreateScope().ServiceProvider.GetRequiredService<BefehlsSuche>();
        return (await suche.SuchenAsync(eingabe, Als(rolle), 5, TestContext.Current.CancellationToken)).Select(t => t.Befehl.Ziel).ToList();
    }

    [Fact]
    public void Jede_Seite_hat_einen_Befehl_mit_Nummer_oder_ist_ausgenommen()
    {
        Routenabdeckung.Fehlende(Register, typeof(App).Assembly, CorePerfect.Sicherheit.AnmeldeOberflaeche.Seiten).ShouldBeEmpty();
        Routenabdeckung.OhneNummer(Register, typeof(App).Assembly, CorePerfect.Sicherheit.AnmeldeOberflaeche.Seiten).ShouldBeEmpty();
        Routenabdeckung.VerwaisteAusnahmen(Register, typeof(App).Assembly, CorePerfect.Sicherheit.AnmeldeOberflaeche.Seiten).ShouldBeEmpty();
    }

    [Fact]
    public void Feste_Nummern_1_bis_10_sind_die_ersten_zehn_Menuepunkte()
    {
        Enumerable.Range(1, 10).Select(n => Register.MitNummer(n)?.Ziel).ShouldBe(Hauptmenue.Punkte.Take(10).Select(p => (string?)p.Ziel));
        Register.MitNummer(34)!.Titel.ShouldBe("Mahnwesen");
        Register.Tooltip("personen").ShouldBe("Personen öffnen (Alt+22: Alt halten, 2 und 2 tippen)");
        Register.Aria("kurse").ShouldBe("Alt+5");
        Register.Suchfeld!.Selektor.ShouldBe("#vhs-allessuche");
    }

    [Fact]
    public void Jede_Funktion_der_Alles_Suche_ist_ein_Befehl()
        => Funktionskatalog.Alle.ShouldAllBe(f => Register.Befehle.Any(b => b.Ziel == f.Ziel));

    [Fact]
    public async Task Funktionen_nur_mit_Recht_der_aktiven_Rolle()
    {
        // „Mahnwesen“: Buchhaltung darf, die Fachbereichsleitung nicht – dann erscheint es gar nicht.
        (await Ziele("Mahnwesen", Rolle.Buchhaltung)).First().ShouldBe("finanzen?tab=mahnwesen");
        (await Ziele("Mahnwesen", Rolle.Fachbereichsleitung)).ShouldNotContain("finanzen?tab=mahnwesen");
        (await Ziele("zugaenge", Rolle.Teilnehmerservice)).ShouldBeEmpty();
        (await Ziele("zugaenge", Rolle.Systemverwaltung)).First().ShouldBe("verwaltung/zugaenge");
    }

    [Theory]
    [InlineData("lastschrft", "finanzen?tab=zahlungen")]   // Stichwort statt Titel, mit Tippfehler
    [InlineData("raumplan", "raumplan")]
    [InlineData("schluessel", "schluessel")]
    [InlineData("dubleten", "personen/dubletten")]
    public async Task Unscharf_ohne_Umlaute_und_Tippfehler(string eingabe, string ziel)
        => (await Ziele(eingabe, Rolle.Leitung)).First().ShouldBe(ziel);
}
