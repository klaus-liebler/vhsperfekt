// Testdaten-Generator für VhsPerfekt (fiktive Personen mit Rollen, Status, Fachbereichen, Kontaktdaten, Dubletten).
// Aufruf:  dotnet run --project tools/Testdaten -- [Anzahl] [Datenbankdatei]
// Standard: 3000 Personen in src/VhsPerfekt.Web/data/vhsperfekt.db. Die Anwendung erzeugt diese Daten in der
// Entwicklungsumgebung beim ersten Start auch selbst (Demodaten:Massendaten).

using System.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using VhsPerfekt.Adapters.Mocks.Testdaten;
using VhsPerfekt.Application.Protokoll;
using VhsPerfekt.Application.Sicherheit;
using VhsPerfekt.Infrastructure;
using VhsPerfekt.Infrastructure.Datenbank;

var anzahl = args.Length > 0 && int.TryParse(args[0], out var a) ? a : 3000;
var datei = args.Length > 1 ? args[1] : Path.Combine("src", "VhsPerfekt.Web", "data", "vhsperfekt.db");

var konfiguration = new ConfigurationBuilder()
    .AddInMemoryCollection(new Dictionary<string, string?>
    {
        ["ConnectionStrings:VhsPerfekt"] = $"Data Source={Path.GetFullPath(datei)}",
    })
    .Build();

var dienste = new ServiceCollection()
    .AddLogging(l => l.AddSimpleConsole().AddFilter("Microsoft.EntityFrameworkCore", LogLevel.Warning))
    .AddSingleton(TimeProvider.System)
    .AddSingleton<IAktuellerBenutzer, Testdatenbenutzer>()
    .AddVhsPerfektInfrastruktur(konfiguration, Directory.GetCurrentDirectory())
    .BuildServiceProvider();

await DatenbankInitialisierung.InitialisierenAsync(dienste);

var uhr = Stopwatch.StartNew();
await using (var bereich = dienste.CreateAsyncScope())
{
    var db = bereich.ServiceProvider.GetRequiredService<VhsPerfektDbContext>();
    var daten = new Massendaten().Erzeugen(anzahl, TimeProvider.System.GetLocalNow());
    db.Organisationen.AddRange(daten.Organisationen);
    db.Personen.AddRange(daten.Personen);
    await bereich.ServiceProvider.GetRequiredService<IAuditProtokoll>()
        .ProtokollierenAsync("Testdaten.Erzeugt", $"Testdaten-Generator: {daten.Personen.Count} Personen ({daten.GeplanteDubletten} geplante Dubletten), {daten.Organisationen.Count} Organisationen");
    await db.SaveChangesAsync();
    Console.WriteLine($"{daten.Personen.Count} Testpersonen in {Path.GetFullPath(datei)} angelegt ({uhr.ElapsedMilliseconds} ms).");
}

internal sealed class Testdatenbenutzer : IAktuellerBenutzer
{
    public ValueTask<Benutzer> ErmittelnAsync(CancellationToken abbruch = default)
        => ValueTask.FromResult(new Benutzer("testdaten", "Testdaten-Generator", null));
}
