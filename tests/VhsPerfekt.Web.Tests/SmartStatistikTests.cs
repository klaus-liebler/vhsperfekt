using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using VhsPerfekt.Application.Sicherheit;
using VhsPerfekt.Application.Statistik;
using VhsPerfekt.Domain.Statistik;
using VhsPerfekt.Infrastructure.Datenbank;
using VhsPerfekt.Web.Sicherheit;

namespace VhsPerfekt.Web.Tests;

/// <summary>SmartStatistics (QA-70): Katalog nach Rolle, Ausführung gegen echte Daten, Probelauf mit erfundenen Daten, Protokoll, gespeicherte Statistiken.</summary>
public sealed class SmartStatistikTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static readonly Benutzer Leitung = new("leitung", "Lea Leitung", Rolle.Leitung, [Rolle.Leitung]);
    private static readonly Benutzer Service = new("service", "Sam Service", Rolle.Teilnehmerservice, [Rolle.Teilnehmerservice]);

    private static async Task<T> AlsAsync<T>(ShopTestHost h, Benutzer wer, Func<SmartStatistikDienst, Task<T>> arbeit)
    {
        await using var bereich = h.App.Services.CreateAsyncScope();
        bereich.ServiceProvider.GetRequiredService<BenutzerKontext>().Gesetzt = wer;
        return await arbeit(bereich.ServiceProvider.GetRequiredService<SmartStatistikDienst>());
    }

    private static Statistikbeschreibung B(string kennzahl, DateOnly von, params string[] dims)
        => new(kennzahl, dims, new Dictionary<string, IReadOnlyList<string>>(), von, von.AddDays(200));

    [Fact]
    public async Task Katalog_richtet_sich_nach_der_Rolle_und_die_Ausfuehrung_rechnet_mit_echten_Daten()
    {
        await using var h = await ShopTestHost.StartenAsync();
        var kurs = await h.KursAsync("26H-981", 10);
        var heute = DateOnly.FromDateTime(h.Uhr.GetLocalNow().Date);

        (await AlsAsync(h, Leitung, d => d.KatalogAsync(Ct))).Select(k => k.Schluessel).ShouldContain("teilnahmen");
        (await AlsAsync(h, Service, d => d.KatalogAsync(Ct))).Select(k => k.Schluessel).ShouldNotContain("teilnahmen");

        var abgelehnt = await AlsAsync(h, Service, d => d.AusfuehrenAsync(B("teilnahmen", heute), abbruch: Ct));
        abgelehnt.Gueltig.ShouldBeFalse();
        abgelehnt.Fehler.Single().ShouldContain("Leserecht");

        var ue = await AlsAsync(h, Leitung, d => d.AusfuehrenAsync(B("unterrichtseinheiten", heute, "integrationskurs"), abbruch: Ct));
        ue.Gueltig.ShouldBeTrue();
        ue.Ergebnis!.Gesamt.ShouldBe(12m);   // 6 Termine à 90 Minuten = 12 UE
        var kurse = await AlsAsync(h, Leitung, d => d.AusfuehrenAsync(B("kurse", heute, "wochentag"), abbruch: Ct));
        kurse.Ergebnis!.Zellen.Single().Wert.ShouldBe(1m);

        await using var bereich = h.App.Services.CreateAsyncScope();
        var db = bereich.ServiceProvider.GetRequiredService<VhsPerfektDbContext>();
        var laeufe = await db.Set<Smartstatistiklauf>().OrderBy(l => l.Zeitpunkt).ThenBy(l => l.Id).ToListAsync(Ct);
        laeufe.Count.ShouldBe(3);
        laeufe.Count(l => l.Grund is not null).ShouldBe(1);
        kurs.Kursnummer.ShouldBe("26H-981");
    }

    [Fact]
    public async Task Probelauf_zeigt_erfundene_Werte_und_gespeicherte_Statistiken_lassen_sich_oeffnen_und_loeschen()
    {
        await using var h = await ShopTestHost.StartenAsync();
        var heute = DateOnly.FromDateTime(h.Uhr.GetLocalNow().Date);
        var probe = await AlsAsync(h, Service, d => d.ProbelaufAsync(B("teilnahmen", heute, "geschlecht"), Ct));
        probe.Probelauf.ShouldBeTrue();
        probe.Ergebnis!.Zellen.Count.ShouldBeGreaterThan(1);

        var id = await AlsAsync(h, Leitung, d => d.SpeichernAsync("Kurse je Wochentag", B("kurse", heute, "wochentag"), geteilt: true, Ct));
        (await AlsAsync(h, Service, d => d.StatistikenAsync(Ct))).Single().Eigen.ShouldBeFalse();
        (await AlsAsync(h, Service, d => d.BeschreibungAsync(id, Ct))).Dimensionen.ShouldBe(["wochentag"]);
        await Should.ThrowAsync<InvalidOperationException>(() => AlsAsync(h, Service, async d => { await d.LoeschenAsync(id, Ct); return 0; }));
        await AlsAsync(h, Leitung, async d => { await d.LoeschenAsync(id, Ct); return 0; });
        (await AlsAsync(h, Leitung, d => d.StatistikenAsync(Ct))).ShouldBeEmpty();
    }

    [Fact]
    public void Beschreibung_einer_KI_wird_gelesen_und_Unsinn_verstaendlich_abgelehnt()
    {
        var b = SmartStatistikDienst.AusJson("""{"beschreibung":{"kennzahl":"teilnahmen","dimensionen":["fachbereich"],"filter":{"integrationskurs":["nein"]},"von":"2026-01-01","bis":"2026-12-31"}}""");
        (b.Kennzahl, b.Dimensionen.Single(), b.Filter["integrationskurs"].Single(), b.Darstellung).ShouldBe(("teilnahmen", "fachbereich", "nein", "Tabelle"));
        Should.Throw<InvalidOperationException>(() => SmartStatistikDienst.AusJson("SELECT * FROM Personen")).Message.ShouldContain("kein gültiges JSON");
        Smartkatalog.AlsJson(Smartkatalog.Kennzahlen).ShouldNotContain("Personen\"");
    }
}
