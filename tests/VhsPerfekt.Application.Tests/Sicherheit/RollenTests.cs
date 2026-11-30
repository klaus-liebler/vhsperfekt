using Microsoft.Extensions.Options;
using VhsPerfekt.Adapters.Mocks;
using VhsPerfekt.Application.Sicherheit;

namespace VhsPerfekt.Application.Tests.Sicherheit;

public class RollenTests
{
    private static Benutzerkonto Hufnagel() => new("natalia.hufnagel", "Dr. Natalia Hufnagel", "Fachbereichsleitung",
        [Rolle.Fachbereichsleitung, Rolle.IntegrationskursTeam], [5, 4], Guid.NewGuid());

    [Theory]
    [InlineData("Integrationskurs-Team", Rolle.IntegrationskursTeam)]
    [InlineData("Leitung", Rolle.Leitung)]
    [InlineData("verwaltungsleitung", Rolle.Verwaltungsleitung)]
    [InlineData("Systemverwaltung", Rolle.Systemverwaltung)]
    [InlineData("IntegrationskursTeam", Rolle.IntegrationskursTeam)]
    public void Rollen_werden_aus_Anzeigenamen_gelesen(string text, Rolle erwartet)
    {
        RollenExtensions.TryParse(text, out var rolle).ShouldBeTrue();
        rolle.ShouldBe(erwartet);
    }

    [Fact]
    public void Unbekannte_Rolle_wird_nicht_erkannt()
    {
        RollenExtensions.TryParse("Hausmeister", out _).ShouldBeFalse();
    }

    [Fact]
    public void Nach_der_Anmeldung_ist_die_erste_Rolle_aktiv_und_alle_bleiben_verfuegbar()
    {
        var principal = MockAnmeldung.Anmelden(Hufnagel().AlsBenutzer(), "Test");

        var benutzer = MockAnmeldung.AlsBenutzer(principal)!;
        benutzer.Rolle.ShouldBe(Rolle.Fachbereichsleitung);
        benutzer.Rollen.ShouldBe([Rolle.Fachbereichsleitung, Rolle.IntegrationskursTeam]);
        benutzer.ZustaendigeFachbereiche.ShouldBe([4, 5]);
        benutzer.Name.ShouldBe("Dr. Natalia Hufnagel");
    }

    [Fact]
    public void Rollenwechsel_nur_zu_eigenen_Rollen()
    {
        var principal = MockAnmeldung.Anmelden(Hufnagel().AlsBenutzer(), "Test");

        var gewechselt = MockAnmeldung.RolleWechseln(principal, Rolle.IntegrationskursTeam, "Test");
        MockAnmeldung.AlsBenutzer(gewechselt)!.Rolle.ShouldBe(Rolle.IntegrationskursTeam);
        MockAnmeldung.AlsBenutzer(gewechselt)!.ZustaendigeFachbereiche.ShouldBe([4, 5]);

        MockAnmeldung.RolleWechseln(principal, Rolle.Buchhaltung, "Test").ShouldBeNull();
    }

    [Fact]
    public void Konto_ohne_Rolle_ist_unzulaessig()
    {
        Should.Throw<ArgumentException>(() => new Benutzerkonto("x", "X Y", null, [], [], null));
    }
}
