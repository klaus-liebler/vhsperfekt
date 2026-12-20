using System.Text;
using Microsoft.EntityFrameworkCore;
using VhsPerfekt.Application.Programm;
using VhsPerfekt.Application.Sicherheit;
using VhsPerfekt.Domain.Gemeinsam;
using VhsPerfekt.Domain.Programm;
using VhsPerfekt.Infrastructure.Datenbank;
using VhsPerfekt.Infrastructure.Personen;
using VhsPerfekt.Infrastructure.Programm;

namespace VhsPerfekt.Infrastructure.Tests;

/// <summary>Schulferien aus Kalenderdateien: Vorschau, Wiederholung ohne Dubletten, Rechte, Wirkung auf Serien.</summary>
public class FerienimportTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private sealed class TestBenutzer(Rolle rolle) : IAktuellerBenutzer
    {
        public ValueTask<Benutzer> ErmittelnAsync(CancellationToken abbruch = default) => ValueTask.FromResult(new Benutzer("test", "Test", rolle));
    }

    private static async Task<T> MitDienstAsync<T>(TestDatenbank t, Func<ProgrammDienst, Task<T>> arbeit, Rolle rolle = Rolle.Verwaltungsleitung)
    {
        await using var db = t.NeuerKontext();
        var benutzer = new TestBenutzer(rolle);
        var protokoll = new AuditProtokoll(db, benutzer, t.Uhr);
        var speicher = new ProgrammSpeicher(db, Landesregeln.Nrw);
        var aufgaben = new Application.Aufgaben.AufgabenDienst(new Aufgaben.AufgabenSpeicher(db), new StammdatenSpeicher(db), protokoll, benutzer, t.Uhr);
        var einsatz = new QualifikationsDienst(new QualifikationsSpeicher(db), speicher, new PersonenSpeicher(db),
            new PersonenAbfrage(db, new DublettenSuche(db)), protokoll, benutzer, t.Uhr, aufgaben);
        return await arbeit(new ProgrammDienst(speicher, protokoll, benutzer, t.Uhr, einsatz, aufgaben, Landesregeln.Nrw));
    }

    /// <summary>Kalenderdatei wie von der KMK: das Ende ist der Tag nach dem letzten Ferientag.</summary>
    private static byte[] Datei(params (string? Uid, string Name, DateOnly Von, DateOnly Bis)[] zeiten)
    {
        var sb = new StringBuilder("BEGIN:VCALENDAR\r\nVERSION:2.0\r\n");
        foreach (var (uid, name, von, bis) in zeiten)
        {
            sb.Append("BEGIN:VEVENT\r\n").Append(uid is null ? "" : $"UID:{uid}\r\n")
                .Append($"DTSTART;VALUE=DATE:{von:yyyyMMdd}\r\nDTEND;VALUE=DATE:{bis.AddDays(1):yyyyMMdd}\r\nSUMMARY:{name}\r\nEND:VEVENT\r\n");
        }

        return Encoding.UTF8.GetBytes(sb.Append("END:VCALENDAR\r\n").ToString());
    }

    private static readonly (string?, string, DateOnly, DateOnly) Herbst = ("herbst@test", "Herbstferien", new(2026, 10, 17), new(2026, 10, 31));

    private static readonly (string?, string, DateOnly, DateOnly) Weihnachten = ("weihnachten@test", "Weihnachtsferien", new(2026, 12, 23), new(2027, 1, 6));

    private static async Task<List<Ferienzeitraum>> FerienAsync(TestDatenbank t)
    {
        await using var db = t.NeuerKontext();
        return await db.Ferien.AsNoTracking().OrderBy(f => f.Von).ToListAsync(Ct);
    }

    [Fact]
    public async Task Vorschau_schreibt_nichts_und_Uebernehmen_traegt_ein_und_protokolliert()
    {
        await using var t = await TestDatenbank.ErzeugenAsync();
        var datei = Datei(Herbst, Weihnachten);

        var vorschau = await MitDienstAsync(t, d => d.FerienVorschauAsync(datei, Ct));
        vorschau.Zeilen.Select(z => (z.Name, z.Art)).ShouldBe([("Herbstferien", Ferienimportart.Neu), ("Weihnachtsferien", Ferienimportart.Neu)]);
        (await FerienAsync(t)).ShouldBeEmpty();

        await MitDienstAsync(t, d => d.FerienUebernehmenAsync("nrw.ics", datei, Ct));
        var ferien = await FerienAsync(t);
        ferien.Select(f => (f.Name, f.Von, f.Bis, f.Bundesland, f.Herkunftskennung)).ShouldBe(
        [
            ("Herbstferien", new DateOnly(2026, 10, 17), new DateOnly(2026, 10, 31), "NRW", "herbst@test"),
            ("Weihnachtsferien", new DateOnly(2026, 12, 23), new DateOnly(2027, 1, 6), "NRW", "weihnachten@test"),
        ]);
        ferien[0].Quelle!.ShouldContain("nrw.ics");
        await using var db = t.NeuerKontext();
        (await db.Protokoll.SingleAsync(e => e.Aktion == "Programm.Ferienimport", Ct)).Beschreibung.ShouldContain("2 neu");
    }

    [Fact]
    public async Task Erneuter_Import_erzeugt_keine_Dubletten_und_uebernimmt_verschobene_Tage()
    {
        await using var t = await TestDatenbank.ErzeugenAsync();
        await MitDienstAsync(t, d => d.FerienUebernehmenAsync("nrw.ics", Datei(Herbst, Weihnachten), Ct));

        var gleich = await MitDienstAsync(t, d => d.FerienUebernehmenAsync("nrw.ics", Datei(Herbst, Weihnachten), Ct));
        (gleich.Neu, gleich.Geaendert, gleich.Vorhanden).ShouldBe((0, 0, 2));

        var verschoben = await MitDienstAsync(t, d => d.FerienUebernehmenAsync("nrw-neu.ics", Datei(Herbst with { Item4 = new(2026, 11, 2) }, Weihnachten), Ct));
        (verschoben.Neu, verschoben.Geaendert, verschoben.Vorhanden).ShouldBe((0, 1, 1));
        verschoben.Zeilen[0].Hinweis.ShouldBe("bisher 17.10.2026–31.10.2026");
        var ferien = await FerienAsync(t);
        ferien.Count.ShouldBe(2);
        ferien[0].Bis.ShouldBe(new DateOnly(2026, 11, 2));
    }

    [Fact]
    public async Task Von_Hand_eingetragene_Ferien_werden_an_den_Tagen_erkannt_auch_ohne_Kennung_in_der_Datei()
    {
        await using var t = await TestDatenbank.ErzeugenAsync();
        await MitDienstAsync(t, async d =>
        {
            await d.FerienHinzufuegenAsync("Herbstferien 2026", new(2026, 10, 17), new(2026, 10, 31), Ct);
            await d.FerienHinzufuegenAsync("Beweglicher Ferientag", new(2026, 12, 23), new(2026, 12, 23), Ct);
            return 0;
        });

        var ohneKennung = await MitDienstAsync(t, d => d.FerienVorschauAsync(Datei(Herbst with { Item1 = null }), Ct));
        ohneKennung.Zeilen.ShouldHaveSingleItem().Art.ShouldBe(Ferienimportart.Vorhanden);

        var ergebnis = await MitDienstAsync(t, d => d.FerienUebernehmenAsync("nrw.ics", Datei(Herbst, Weihnachten), Ct));
        ergebnis.Zeilen[0].ShouldBe(new("Herbstferien", new(2026, 10, 17), new(2026, 10, 31), Ferienimportart.Vorhanden, "eingetragen als „Herbstferien 2026“"));
        ergebnis.Zeilen[1].Art.ShouldBe(Ferienimportart.Neu);
        ergebnis.Zeilen[1].Hinweis!.ShouldContain("überschneidet sich mit „Beweglicher Ferientag“");
        var ferien = await FerienAsync(t);
        ferien.Count.ShouldBe(3);
        ferien[0].Name.ShouldBe("Herbstferien 2026");
        ferien[0].Herkunftskennung.ShouldBe("herbst@test"); // ab jetzt auch nach einer Verschiebung wiedererkannt
    }

    [Fact]
    public async Task Wiederverwendete_Kennung_im_naechsten_Jahr_ueberschreibt_die_alten_Ferien_nicht()
    {
        await using var t = await TestDatenbank.ErzeugenAsync();
        await MitDienstAsync(t, d => d.FerienUebernehmenAsync("2026.ics", Datei(Herbst), Ct));
        var naechstes = Datei(("herbst@test", "Herbstferien", new(2027, 10, 23), new(2027, 11, 6)));

        (await MitDienstAsync(t, d => d.FerienUebernehmenAsync("2027.ics", naechstes, Ct))).Neu.ShouldBe(1);
        (await MitDienstAsync(t, d => d.FerienUebernehmenAsync("2027.ics", naechstes, Ct))).Vorhanden.ShouldBe(1);
        (await FerienAsync(t)).Select(f => f.Von).ShouldBe([new DateOnly(2026, 10, 17), new DateOnly(2027, 10, 23)]);
    }

    [Fact]
    public async Task Uebersprungene_Eintraege_und_unlesbare_Dateien_werden_verstaendlich_gemeldet()
    {
        await using var t = await TestDatenbank.ErzeugenAsync();
        var datei = Encoding.UTF8.GetBytes("BEGIN:VCALENDAR\nBEGIN:VEVENT\nDTSTART;VALUE=DATE:20261017\nRRULE:FREQ=YEARLY\nSUMMARY:Herbstferien\nEND:VEVENT\nEND:VCALENDAR");
        var vorschau = await MitDienstAsync(t, d => d.FerienVorschauAsync(datei, Ct));
        vorschau.Zeilen.ShouldBeEmpty();
        vorschau.Uebersprungen.ShouldHaveSingleItem().ShouldContain("Herbstferien");

        var ex = await Should.ThrowAsync<InvalidOperationException>(() => MitDienstAsync(t, d => d.FerienVorschauAsync("kein Kalender"u8.ToArray(), Ct)));
        ex.Message.ShouldContain("keine Kalenderdatei");
    }

    [Theory]
    [InlineData(Rolle.Verwaltungsleitung, true)]
    [InlineData(Rolle.Leitung, true)]
    [InlineData(Rolle.Systemverwaltung, true)]
    [InlineData(Rolle.Fachbereichsleitung, false)]
    [InlineData(Rolle.Teilnehmerservice, false)]
    [InlineData(Rolle.Buchhaltung, false)]
    public async Task Rechte_werden_im_Dienst_geprueft(Rolle rolle, bool erlaubt)
    {
        await using var t = await TestDatenbank.ErzeugenAsync();
        Func<Task>[] aktionen =
        [
            () => MitDienstAsync(t, d => d.FerienVorschauAsync(Datei(Herbst), Ct), rolle),
            () => MitDienstAsync(t, d => d.FerienUebernehmenAsync("nrw.ics", Datei(Herbst), Ct), rolle),
            () => MitDienstAsync(t, async d => { await d.FerienHinzufuegenAsync("Frei", new(2027, 2, 8), new(2027, 2, 8), Ct); return 0; }, rolle),
        ];
        foreach (var aktion in aktionen)
        {
            if (erlaubt)
            {
                await aktion();
            }
            else
            {
                (await Should.ThrowAsync<InvalidOperationException>(aktion)).Message.ShouldContain("Nur für die Rolle");
            }
        }

        (await FerienAsync(t)).Count.ShouldBe(erlaubt ? 2 : 0);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Importierte_Ferien_werden_in_der_Serienvorschau_ausgelassen(bool ferienAuslassen)
    {
        await using var t = await TestDatenbank.ErzeugenAsync();
        var semester = new Semester("Herbst 2026", "26H", new DateOnly(2026, 8, 24), new DateOnly(2027, 1, 31));
        var art = new Kursart("Sprachkurs", Nutzungsart.Seminar, [], Buchungsrichtlinie.Oeffentlich, ferienAuslassen: true);
        await using (var db = t.NeuerKontext())
        {
            db.Semester.Add(semester);
            db.Kursarten.Add(art);
            await db.SaveChangesAsync(Ct);
        }

        await MitDienstAsync(t, d => d.FerienUebernehmenAsync("nrw.ics", Datei(Herbst, Weihnachten), Ct));
        var serie = new Serienregel
        {
            Start = new DateOnly(2026, 10, 14), Anzahl = 3, Wochentage = [DayOfWeek.Wednesday], Beginn = new TimeOnly(18, 0), DauerMinuten = 90,
            FerienAuslassen = ferienAuslassen,
        };
        var vorschau = await MitDienstAsync(t, d => d.VorschauAsync(new KursEntwurf("Englisch A2", semester.Id, 5, art.Id, serie, [], 6, 14, Geld.Euro(90), null), Ct));

        vorschau.Termine.Where(x => !x.Findet).Select(x => (x.Datum, x.AusgelassenWeil)).ShouldBe(ferienAuslassen
            ? [(new DateOnly(2026, 10, 21), "Ferien: Herbstferien"), (new DateOnly(2026, 10, 28), "Ferien: Herbstferien")]
            : []);
        vorschau.Termine.Count(x => x.Findet).ShouldBe(3);
    }

    [Fact]
    public async Task Ferien_mit_KMK_Titel_erscheinen_gekuerzt_und_mit_Land_in_Vorschau_und_Serie()
    {
        await using var t = await TestDatenbank.ErzeugenAsync();
        var datei = Datei(("kmk@test", "Herbst - Nordrhein-Westfalen - Ferien im Schuljahr 2026/2027", new(2026, 10, 17), new(2026, 10, 31)));

        var ergebnis = await MitDienstAsync(t, d => d.FerienUebernehmenAsync("nrw.ics", datei, Ct));
        ergebnis.Zeilen.ShouldHaveSingleItem().Name.ShouldBe("Ferien Herbst (Nordrhein-Westfalen)");

        await using var db = t.NeuerKontext();
        var kalender = await new ProgrammSpeicher(db, Landesregeln.Nrw).KalenderAsync(Ct);
        Seriengenerator.Erzeugen(new Serienregel
        {
            Start = new DateOnly(2026, 10, 21), Anzahl = 1, Wochentage = [DayOfWeek.Wednesday], Beginn = new TimeOnly(18, 0), DauerMinuten = 90, FerienAuslassen = true,
        }, kalender)[0].AusgelassenWeil.ShouldBe("Ferien: Ferien Herbst (Nordrhein-Westfalen)");
    }
}
