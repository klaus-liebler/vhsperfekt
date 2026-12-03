using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using VhsPerfekt.Application.Aufgaben;
using VhsPerfekt.Application.Betrieb;
using VhsPerfekt.Application.Finanzen;
using VhsPerfekt.Application.Integration;
using VhsPerfekt.Application.Programm;
using VhsPerfekt.Application.Sicherheit;
using VhsPerfekt.Domain.Aufgaben;
using VhsPerfekt.Domain.Finanzen;
using VhsPerfekt.Infrastructure.Datenbank;
using VhsPerfekt.Web.Betrieb;
using VhsPerfekt.Web.Entwicklung;
using VhsPerfekt.Web.Sicherheit;

namespace VhsPerfekt.Web.Tests;

/// <summary>
/// Drehbuch der Schulungswoche (QA-72): Die Datei im Repository passt zu den Demodaten, und jedes Ereignis kommt über seinen echten Eingang an –
/// an jeder Sprungmarke liegt die erwartete Arbeit in den Körben.
/// </summary>
public sealed class DrehbuchTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static string Wurzel([System.Runtime.CompilerServices.CallerFilePath] string quelle = "")
    {
        var verzeichnis = new DirectoryInfo(Path.GetDirectoryName(quelle)!);
        while (verzeichnis is not null && !File.Exists(Path.Combine(verzeichnis.FullName, "VhsPerfekt.slnx")))
        {
            verzeichnis = verzeichnis.Parent;
        }

        return verzeichnis?.FullName ?? throw new InvalidOperationException("Repository nicht gefunden");
    }

    private static Drehbuch Datei() => Drehbuch.Lesen(File.ReadAllText(Path.Combine(Wurzel(), "tools", "Testdaten", "schulungsdrehbuch.json")));

    [Fact]
    public void Drehbuch_im_Repository_ist_lesbar_und_vollstaendig()
    {
        var buch = Datei();
        buch.Ereignisse.Count.ShouldBeGreaterThanOrEqualTo(10);
        foreach (var e in buch.Ereignisse)
        {
            e.Titel.ShouldNotBeNullOrWhiteSpace(e.Id);
            e.Erwartet.ShouldNotBeNullOrWhiteSpace($"{e.Id}: Die Kursleitung braucht die erwartete Reaktion");
        }

        // Jede Art kommt vor, und zwischen zwei Sprungmarken passiert etwas von außen.
        buch.Ereignisse.Select(e => e.Art).Distinct().Order().ShouldBe(Drehbuch.Arten.Order());
        foreach (var (von, bis) in Schulungswoche.Marken.Zip(Schulungswoche.Marken.Skip(1)))
        {
            buch.Ereignisse.ShouldContain(e => e.Versatz > von.Versatz && e.Versatz <= bis.Versatz, $"zwischen {von.Id} und {bis.Id}");
        }

        var letzte = Schulungswoche.Marken[^1].Versatz;
        buch.Ereignisse.ShouldContain(e => e.Versatz > letzte, "nach der letzten Marke (live)");
    }

    [Fact]
    public async Task Drehbuch_spielt_ueber_die_echten_Eingaenge_und_fuellt_die_Koerbe()
    {
        var zone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Berlin");
        var bezug = Demozeit.Bezugstag; // Bezugswoche der Demodaten: keine Verschiebung, Ergebnis hängt nie vom echten Datum ab
        var start = Zeitpunkt(bezug, Schulungswoche.Marken[0].Versatz, zone);
        await using var h = await ShopTestHost.StartenAsync(jetzt: start);
        await SeedenAsync(h);

        var buch = Datei();
        var protokoll = new List<string>();
        var marken = new Queue<Sprungmarke>(Schulungswoche.Marken.Skip(1));
        var auszuegeVorher = 0;
        foreach (var e in buch.Ereignisse)
        {
            var zeit = Drehbuch.Zeitpunkt(e, bezug, zone);
            while (marken.TryPeek(out var m) && Zeitpunkt(bezug, m.Versatz, zone) < zeit)
            {
                auszuegeVorher = await MarkePruefenAsync(h, marken.Dequeue(), auszuegeVorher);
            }

            h.Uhr.SetUtcNow(zeit);
            await using var bereich = h.App.Services.CreateAsyncScope();
            var ergebnis = await Drehbuchspieler.EreignisEinspielenAsync(bereich.ServiceProvider, e, Ct);
            protokoll.Add($"{e.Id}: {ergebnis}");
        }

        while (marken.TryDequeue(out var m))
        {
            auszuegeVorher = await MarkePruefenAsync(h, m, auszuegeVorher);
        }

        TestContext.Current.TestOutputHelper?.WriteLine(string.Join(Environment.NewLine, protokoll));
        protokoll.ShouldContain(z => z.StartsWith("mo-0925-shop", StringComparison.Ordinal) && z.Contains("lastschrift", StringComparison.Ordinal));
    }

    /// <summary>Was an einer Marke in den Körben liegen muss (Ereignisse bis dahin, ohne die Automatik).</summary>
    private static async Task<int> MarkePruefenAsync(ShopTestHost h, Sprungmarke marke, int auszuegeVorher)
    {
        await using var bereich = h.App.Services.CreateAsyncScope();
        var db = bereich.ServiceProvider.GetRequiredService<VhsPerfektDbContext>();
        var aufgaben = await db.Set<Aufgabe>().AsNoTracking().ToListAsync(Ct);
        var namen = await db.Personen.AsNoTracking().CountAsync(Ct);
        int Anzahl(string typ, string? gruppe = null) => aufgaben.Count(a => a.Typ == typ && a.Offen && (gruppe is null || a.Gruppe == gruppe));
        var auszuege = await db.Set<Kontoauszug>().AsNoTracking().CountAsync(Ct);
        TestContext.Current.TestOutputHelper?.WriteLine(
            $"{marke.Id}: Rückruf {Anzahl(Aufgabentypen.Rueckruf)}, Eingang {Anzahl(Aufgabentypen.Eingang)}, Ausfall {Anzahl(Aufgabentypen.PortalAusfall)}, Auszüge {auszuege}, Personen {namen}");
        switch (marke.Id)
        {
            case "mo-1800":
                Anzahl(Aufgabentypen.Rueckruf, nameof(Rolle.Teilnehmerservice)).ShouldBeGreaterThanOrEqualTo(1);
                aufgaben.ShouldContain(a => a.Typ == Aufgabentypen.Eingang && a.Titel.StartsWith("Mail: Abmeldung", StringComparison.Ordinal) && a.Ziel != null);
                Anzahl(Aufgabentypen.PortalAusfall).ShouldBeGreaterThanOrEqualTo(1, "Krankmeldung der Kursleitung über das Dozierendenportal");
                (await db.Set<VhsPerfekt.Domain.Shop.Shopbuchung>().CountAsync(Ct)).ShouldBeGreaterThanOrEqualTo(2);
                break;
            case "di-0800":
                aufgaben.ShouldContain(a => a.Typ == Aufgabentypen.Eingang && a.Titel.StartsWith("Brief:", StringComparison.Ordinal));
                break;
            case "fr-1300":
                auszuege.ShouldBe(auszuegeVorher + 1, "Kontoauszug vom Mittwoch über den Zahlungsimport");
                Anzahl(Aufgabentypen.Eingang, nameof(Rolle.IntegrationskursTeam)).ShouldBe(1, "Rückmeldung des BAMF");
                Anzahl(Aufgabentypen.Eingang, nameof(Rolle.Buchhaltung)).ShouldBe(1, "Bitte um Ratenzahlung");
                Anzahl(Aufgabentypen.Rueckruf).ShouldBeGreaterThanOrEqualTo(2);
                break;
            case "mo2-0730":
                (await db.Set<VhsPerfekt.Domain.Shop.Shopbuchung>().CountAsync(Ct)).ShouldBeGreaterThanOrEqualTo(4, "auch die Webshop-Buchung vom Sonntagabend");
                break;
        }

        return auszuege;
    }

    private static DateTimeOffset Zeitpunkt(DateOnly bezug, TimeSpan versatz, TimeZoneInfo zone)
    {
        var lokal = bezug.ToDateTime(TimeOnly.MinValue) + versatz;
        return new DateTimeOffset(lokal, zone.GetUtcOffset(lokal));
    }

    private static async Task SeedenAsync(ShopTestHost h)
    {
        await using (var bereich = h.App.Services.CreateAsyncScope())
        {
            var d = bereich.ServiceProvider;
            d.GetRequiredService<BenutzerKontext>().Gesetzt = Benutzer.Automatik;
            await d.GetRequiredService<VhsPerfekt.Application.Datenschutz.DatenschutzDienst>().GrundeinstellungenAsync(Ct);
            await d.GetRequiredService<VhsPerfekt.Application.Anmeldung.VorlagenDienst>().GrundeinstellungenAsync(Ct);
            await d.GetRequiredService<QualifikationsDienst>().GrundeinstellungenAsync(Ct);
        }

        await Demodaten.AllesAnlegenAsync(h.App.Services, 100, Microsoft.Extensions.Logging.Abstractions.NullLogger.Instance);
        await using (var bereich = h.App.Services.CreateAsyncScope())
        {
            var d = bereich.ServiceProvider;
            d.GetRequiredService<BenutzerKontext>().Gesetzt = Benutzer.Automatik;
            await d.GetRequiredService<FinanzRoutinen>().TaeglichAsync(false, Ct);
            await d.GetRequiredService<IntegrationRoutinen>().TaeglichAsync(Ct);
            await d.GetRequiredService<Routinen>().StuendlichAsync(Ct);
        }
    }
}
