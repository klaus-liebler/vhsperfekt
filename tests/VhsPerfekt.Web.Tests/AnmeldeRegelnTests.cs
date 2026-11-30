using System.Security.Claims;
using VhsPerfekt.Web.Zugang;

namespace VhsPerfekt.Web.Tests;

/// <summary>Regeln des Bausteins „Anmeldung“ (gleich in VhsPerfekt und VhsPerfekt): Verfahren je Instanz, zweiter Faktor, Antworten der Identitätsdienste.</summary>
public sealed class AnmeldeRegelnTests
{
    [Fact]
    public void Ohne_Angabe_gelten_Passwort_und_Passkey_und_konfigurierte_SSO_Verfahren()
    {
        new AnmeldeOptionen().Wirksam(false, false).ShouldBe([Anmeldeverfahren.Passwort, Anmeldeverfahren.Passkey], ignoreOrder: true);
        new AnmeldeOptionen().Wirksam(true, true).Count.ShouldBe(4);
        new AnmeldeOptionen { Verfahren = "Saml, Passkey" }.Wirksam(true, false).ShouldBe([Anmeldeverfahren.Saml, Anmeldeverfahren.Passkey], ignoreOrder: true);
        Should.Throw<InvalidOperationException>(() => new AnmeldeOptionen { Verfahren = "Saml" }.Wirksam(false, false)).Message.ShouldContain("IdpEntityId");
        Should.Throw<InvalidOperationException>(() => new AnmeldeOptionen { Verfahren = "Fax" }.Wirksam(true, true));
    }

    [Theory]
    [InlineData(true, false, Anmeldeart.Passwort, false, true)]     // Pflicht: Passwort allein reicht nie
    [InlineData(false, true, Anmeldeart.Passwort, false, true)]     // freiwillig eingerichtet: wird abgefragt
    [InlineData(false, false, Anmeldeart.Passwort, false, false)]
    [InlineData(true, false, Anmeldeart.Passkey, true, false)]      // Passkey mit Nutzerprüfung gilt als zweiter Faktor
    [InlineData(true, false, Anmeldeart.Passkey, false, true)]
    [InlineData(true, false, Anmeldeart.Saml, true, false)]         // MFA-Nachweis des Identitätsdienstes
    [InlineData(true, false, Anmeldeart.Oidc, false, true)]
    [InlineData(true, false, Anmeldeart.Zugangslink, false, true)]
    [InlineData(true, false, Anmeldeart.Test, false, false)]        // Übungszugang
    [InlineData(false, true, Anmeldeart.Portallink, false, false)]  // Mail-Link der Portale (Sitzung nur mit Portalrolle)
    public void Zweiter_Faktor(bool pflicht, bool totp, Anmeldeart art, bool mfa, bool erwartet)
        => Anmelderegeln.BrauchtZweitenFaktor(pflicht, totp, art, mfa, mfaBeiSsoVerlangen: true).ShouldBe(erwartet);

    [Fact]
    public void SSO_ohne_verlangten_Nachweis_braucht_keinen_eigenen_Faktor()
        => Anmelderegeln.BrauchtZweitenFaktor(true, false, Anmeldeart.Oidc, false, mfaBeiSsoVerlangen: false).ShouldBeFalse();

    [Fact]
    public void SAML_Kennung_Rangfolge_und_REFEDS_MFA()
    {
        var claims = new[]
        {
            new Claim(ExterneAntwort.AttrEppn, "Erika@Beispiel.example"),
            new Claim(ExterneAntwort.AttrPairwiseId, "PAIR-1"),
            new Claim(ExterneAntwort.AttrMail, "erika@beispiel.example"),
            new Claim(ExterneAntwort.AttrAffiliation, "employee@beispiel.example"),
            new Claim(ExterneAntwort.SamlAuthnKontext, ExterneAntwort.RefedsMfa),
        };
        var ext = ExterneAntwort.AusSaml(claims)!;
        ext.Schluessel.ShouldBe("pair-1");   // pairwise-id vor eppn, klein geschrieben
        ext.MfaNachgewiesen.ShouldBeTrue();
        Anmelderegeln.ZugehoerigkeitErlaubt(["employee@beispiel.example"], ext.Zugehoerigkeiten).ShouldBeTrue();
        Anmelderegeln.ZugehoerigkeitErlaubt(["student@beispiel.example"], ext.Zugehoerigkeiten).ShouldBeFalse();
        Anmelderegeln.ZugehoerigkeitErlaubt([], ext.Zugehoerigkeiten).ShouldBeTrue();
        ExterneAntwort.AusSaml([new Claim(ExterneAntwort.AttrMail, "x@y")]).ShouldBeNull();
    }

    [Fact]
    public void OIDC_sub_und_amr()
    {
        var ext = ExterneAntwort.AusOidc([new Claim("sub", "abc"), new Claim("amr", "pwd"), new Claim("amr", "mfa"), new Claim("email", "a@b")])!;
        ext.Schluessel.ShouldBe("abc");
        ext.MfaNachgewiesen.ShouldBeTrue();
        ExterneAntwort.AusOidc([new Claim("sub", "abc"), new Claim("acr", "stark")], ["stark"])!.MfaNachgewiesen.ShouldBeTrue();
        ExterneAntwort.AusOidc([new Claim("sub", "abc"), new Claim("amr", "pwd")])!.MfaNachgewiesen.ShouldBeFalse();
    }

    [Theory]
    [InlineData("/heute", "/", "heute")]
    [InlineData("/vhsperfekt/heute", "/vhsperfekt/", "heute")]
    [InlineData("//boese.example", "/", "./")]
    [InlineData("https://boese.example", "/", "./")]
    [InlineData("/anmelden?x", "/", "./")]
    [InlineData(null, "/", "./")]
    public void Ruecksprung_nur_innerhalb_der_Anwendung(string? ziel, string basis, string erwartet)
        => Anmeldeabschluss.Lokal(ziel, basis).ShouldBe(erwartet);
}
