using System.Security.Claims;
using VhsPerfekt.Adapters.Mocks;
using VhsPerfekt.Application.Sicherheit;
using VhsPerfekt.Web.Zugang;
using CorePerfect.Sicherheit;

namespace VhsPerfekt.Web.Tests;

/// <summary>
/// Sitzungen aus dem Portallink (Mail) tragen nur die Portalrolle – auch nach dem Neubilden der Sitzung durch Identity. Sonst könnte eine
/// Kursleitung, die zugleich Leitung ist, per Mail-Link ohne zweiten Faktor in die Verwaltung wechseln.
/// </summary>
public sealed class PortalSitzungTests
{
    private static ClaimsIdentity Identitaet(Rolle aktiv, params Rolle[] rollen)
        => (ClaimsIdentity)MockAnmeldung.Anmelden(new Benutzer("hgarbe", "Helga Garbe", aktiv, rollen, []), "test").Identity!;

    [Fact]
    public void Portallink_schraenkt_auf_die_Portalrolle_ein()
    {
        var id = Identitaet(Rolle.Leitung, Rolle.Leitung, Rolle.Dozierende);
        VhsPerfektBruecke.NurPortalrolle(Rolle.Dozierende)(id);
        var b = MockAnmeldung.AlsBenutzer(new ClaimsPrincipal(id))!;
        b.Rolle.ShouldBe(Rolle.Dozierende);
        b.Rollen.ShouldBe([Rolle.Dozierende]);
    }

    [Fact]
    public void Ohne_Portalrolle_bleibt_keine_Rolle()
    {
        var id = Identitaet(Rolle.Leitung, Rolle.Leitung);
        VhsPerfektBruecke.NurPortalrolle(Rolle.Dozierende)(id);
        id.FindAll(MockAnmeldung.VerfuegbareRolleClaim).ShouldBeEmpty();
        id.FindFirst(MockAnmeldung.RollenClaim).ShouldBeNull();
    }

    [Fact]
    public void Neubildung_behaelt_Einschraenkung_und_aktive_Rolle()
    {
        // bisherige Portalsitzung
        var alt = Identitaet(Rolle.Dozierende, Rolle.Leitung, Rolle.Dozierende);
        VhsPerfektBruecke.NurPortalrolle(Rolle.Dozierende)(alt);
        alt.AddClaim(new Claim(ClaimTypes.AuthenticationMethod, nameof(Anmeldeart.Portallink)));

        // Identity bildet neu (alle Rollen des Kontos), der Baustein übernimmt die Anmeldeart
        var neu = Identitaet(Rolle.Leitung, Rolle.Leitung, Rolle.Dozierende);
        neu.AddClaim(new Claim(ClaimTypes.AuthenticationMethod, nameof(Anmeldeart.Portallink)));
        VhsPerfektBruecke.AktiveRolleUebernehmen(new ClaimsPrincipal(alt), neu);
        MockAnmeldung.AlsBenutzer(new ClaimsPrincipal(neu))!.Rollen.ShouldBe([Rolle.Dozierende]);

        // reguläre Anmeldung: aktive Rolle der Person bleibt, alle Rollen verfügbar
        var regulaer = Identitaet(Rolle.Leitung, Rolle.Leitung, Rolle.Dozierende);
        VhsPerfektBruecke.AktiveRolleUebernehmen(new ClaimsPrincipal(Identitaet(Rolle.Dozierende, Rolle.Leitung, Rolle.Dozierende)), regulaer);
        var b = MockAnmeldung.AlsBenutzer(new ClaimsPrincipal(regulaer))!;
        b.Rolle.ShouldBe(Rolle.Dozierende);
        b.Rollen.Count.ShouldBe(2);
    }
}
