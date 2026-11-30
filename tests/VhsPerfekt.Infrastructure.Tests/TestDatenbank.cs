using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using Npgsql;
using VhsPerfekt.Application.Protokoll;
using VhsPerfekt.Application.Sicherheit;
using VhsPerfekt.Infrastructure.Datenbank;
using VhsPerfekt.Infrastructure.Startdaten;
using VhsPerfekt.Tests.Gemeinsam;

namespace VhsPerfekt.Infrastructure.Tests;

/// <summary>
/// Wegwerf-Datenbank je Test im lokalen PostgreSQL-Container (deploy/docker-compose.yml), Schema wie im Betrieb. Jede Datenbank ist eine
/// Kopie der Vorlage <c>vhsperfekt_testvorlage_&lt;Schemaversion&gt;</c> (<c>CREATE DATABASE … TEMPLATE</c>, wenige Millisekunden), die
/// Vorlage entsteht einmal je Schemaversion. Verbindung über VHSPERFEKT_TEST_DB, Standard ist der Entwicklungscontainer.
/// </summary>
internal sealed class TestDatenbank : IAsyncDisposable
{
    private TestDatenbank(string verbindung) => Verbindung = verbindung;

    public string Verbindung { get; }

    public string Name => new NpgsqlConnectionStringBuilder(Verbindung).Database!;

    public FakeTimeProvider Uhr { get; } = new(new DateTimeOffset(2026, 11, 15, 8, 0, 0, TimeSpan.FromHours(1)));

    /// <summary>Neue, leere Datenbank mit Schema (Kopie der Vorlage).</summary>
    public static async Task<TestDatenbank> ErzeugenAsync()
        => new(await Wegwerfdatenbanken.NeuAsync("vhsperfekt_test"));

    public VhsPerfektDbContext NeuerKontext()
        => new(Wegwerfdatenbanken.Optionen(Verbindung).Konfigurieren(streng: true).AddInterceptors(StichzeitBeimLaden.Instanz).Options, Uhr);

    public StartdatenLader Lader(VhsPerfektDbContext db)
        => new(db, new AuditProtokoll(db, new Automatik(), Uhr), Uhr, NullLogger<StartdatenLader>.Instance);

    public ValueTask DisposeAsync() => new(Wegwerfdatenbanken.LoeschenAsync(Verbindung));

    private sealed class Automatik : IAktuellerBenutzer
    {
        public ValueTask<Benutzer> ErmittelnAsync(CancellationToken abbruch = default) => ValueTask.FromResult(Benutzer.Automatik);
    }
}
