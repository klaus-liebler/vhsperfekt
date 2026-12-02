using Shouldly;
using VhsPerfekt.Application.Aufgaben;
using VhsPerfekt.Application.Sicherheit;

namespace VhsPerfekt.Application.Tests.Aufgaben;

/// <summary>QA-47: Die Startseite zeigt je Rolle nur die automatischen Schritte, die sie angehen.</summary>
public class AutomatikRelevanzTests
{
    [Theory]
    [InlineData(Rolle.Buchhaltung, true)]
    [InlineData(Rolle.Verwaltungsleitung, true)]
    [InlineData(Rolle.Leitung, true)]
    [InlineData(Rolle.Teilnehmerservice, false)]
    [InlineData(Rolle.Fachbereichsleitung, false)]
    [InlineData(Rolle.IntegrationskursTeam, false)]
    public void Finanzschritte_nur_fuer_Finanzrollen(Rolle rolle, bool sichtbar)
    {
        AutomatikRelevanz.FuerRolle(rolle, "Finanzen.Mahnvorschlag").ShouldBe(sichtbar);
        AutomatikRelevanz.FuerRolle(rolle, "Finanzen.Lastschriftvorschlag").ShouldBe(sichtbar);
    }

    [Theory]
    [InlineData(Rolle.IntegrationskursTeam, true)]
    [InlineData(Rolle.Leitung, true)]
    [InlineData(Rolle.Teilnehmerservice, false)]
    [InlineData(Rolle.Buchhaltung, false)]
    public void Integrationskursschritte_nur_fuer_das_Team_und_die_Leitungen(Rolle rolle, bool sichtbar)
        => AutomatikRelevanz.FuerRolle(rolle, "Integration.Berechtigung").ShouldBe(sichtbar);

    [Theory]
    [InlineData(Rolle.Teilnehmerservice)]
    [InlineData(Rolle.Buchhaltung)]
    [InlineData(Rolle.Systemverwaltung)]
    public void Kurs_und_Anmeldeschritte_sehen_alle(Rolle rolle)
    {
        AutomatikRelevanz.FuerRolle(rolle, "Kurs.Erinnerung").ShouldBeTrue();
        AutomatikRelevanz.FuerRolle(rolle, "Anmeldung.Nachrueckangebot").ShouldBeTrue();
        AutomatikRelevanz.FuerRolle(rolle, "Dokument.Erstellt").ShouldBeTrue();
    }

    [Fact]
    public void Einrichtungsschritte_erscheinen_nicht_und_ohne_Rolle_keine_Finanzen()
    {
        AutomatikRelevanz.FuerRolle(Rolle.Leitung, "Demodaten.Finanzen").ShouldBeFalse();
        AutomatikRelevanz.FuerRolle(Rolle.Leitung, "Startdaten.Geladen").ShouldBeFalse();
        AutomatikRelevanz.FuerRolle(null, "Finanzen.Beleg").ShouldBeFalse();
        AutomatikRelevanz.FuerRolle(null, "Kurs.Erinnerung").ShouldBeTrue();
    }
}
