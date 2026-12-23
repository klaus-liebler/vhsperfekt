using System.Globalization;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection.Extensions;
using VhsPerfekt.Application.Personen;
using VhsPerfekt.Application.Protokoll;
using VhsPerfekt.Domain.Personen;
using VhsPerfekt.Infrastructure.Startdaten;
using Radzen;
using Serilog;
using VhsPerfekt.Adapters.Mocks;
using VhsPerfekt.Web.Zugang;
using CorePerfect.Sicherheit;
using VhsPerfekt.Application;
using VhsPerfekt.Application.Sicherheit;
using VhsPerfekt.Infrastructure;
using VhsPerfekt.Infrastructure.Datenbank;
using VhsPerfekt.Web.Components;
using VhsPerfekt.Web.Entwicklung;
using VhsPerfekt.Web.Shop;
using VhsPerfekt.Web.Sicherheit;

var deutsch = CultureInfo.GetCultureInfo("de-DE");
CultureInfo.DefaultThreadCurrentCulture = deutsch;
CultureInfo.DefaultThreadCurrentUICulture = deutsch;

// Healthcheck im Container (das aspnet-Image hat kein curl): „dotnet VhsPerfekt.Web.dll --gesundheit“ fragt /gesund ab.
if (args.Contains("--gesundheit"))
{
    return await VhsPerfekt.Web.Betrieb.Gesundheit.PruefenAsync(Environment.GetEnvironmentVariable("GESUNDHEIT_URL") ?? "http://127.0.0.1:8080/gesund");
}

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSerilog((dienste, log) => log
    .ReadFrom.Configuration(builder.Configuration)
    .ReadFrom.Services(dienste)
    .Enrich.FromLogContext()
    .WriteTo.Console(formatProvider: deutsch)
    .WriteTo.File(Path.Combine(builder.Environment.ContentRootPath, builder.Configuration["Speicher:Logs"] ?? "logs", "vhsperfekt-.log"),
        rollingInterval: RollingInterval.Day, retainedFileCountLimit: 30, formatProvider: deutsch));

// Schulungsbetrieb (QA-68): eigene Instanz mit Spielzeit, Sprungmarken und Vorlagen; arbeitet nur mit erfundenen Daten.
var schulung = VhsPerfekt.Infrastructure.Betrieb.Schulungsoptionen.Aus(builder.Configuration);

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();
builder.Services.AddRadzenComponents();

// Anmeldung (ASP.NET Core Identity, Baustein Zugang): Passwort + zweiter Faktor, Passkeys, auf Wunsch SAML/OIDC; Klick-Anmeldung nur im
// Schulungsbetrieb, in einer Lerninstanz und in der Entwicklung. Portale melden per Einmal-Link aus der Mail an (nur Portalrolle).
var oeffentlicheAdresse = new Uri(builder.Configuration["OeffentlicheAdresse"] ?? "http://localhost:5189/");
var schluesselOrdner = Path.Combine(builder.Environment.ContentRootPath, builder.Configuration["Speicher:Schluessel"] ?? "data/schluessel");
builder.Services.AddAnmeldeOberflaeche<VhsPerfekt.Web.Components.Layout.LeeresLayout, VhsPerfekt.Web.Components.Zugang.AnmeldeKopf>();
builder.Services.AddAnmeldung<VhsPerfektDbContext, VhsPerfektBruecke>(builder.Configuration, schluesselOrdner,
    schulung.Aktiv ? $"vhsperfekt.{schulung.Instanz}" : "vhsperfekt", oeffentlicheAdresse.ToString(), VhsPerfektBruecke.AktiveRolleUebernehmen, o =>
    {
        o.ExpireTimeSpan = TimeSpan.FromHours(10);
        // Portale: eigene, schlanke Anmeldeseite (Link per Mail)
        o.Events.OnRedirectToLogin = k =>
        {
            var portal = k.Request.Path.StartsWithSegments("/portal/dozierende") ? "/portal/dozierende"
                : k.Request.Path.StartsWithSegments("/portal/teilnehmende") ? "/portal/teilnehmende" : null;
            var ziel = portal is not null
                ? $"{k.Request.PathBase}{portal}/anmelden?ReturnUrl={Uri.EscapeDataString(k.Request.PathBase + k.Request.Path + k.Request.QueryString)}"
                : k.RedirectUri;
            k.Response.Redirect(ziel);
            return Task.CompletedTask;
        };
    });
// Mehrsprachige Oberfläche (coreperfect, WK-701 ff.): Sprachpakete dieses Systems vor denen von coreperfect.
CorePerfect.Oberflaeche.Sprache.SprachenErweiterungen.AddCorePerfectSprachen(builder.Services, builder.Configuration, typeof(App).Assembly);
builder.Services.AddAuthorization();
builder.Services.AddCascadingAuthenticationState();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<BenutzerKontext>();
builder.Services.AddScoped<IAktuellerBenutzer, AktuellerBenutzer>();
builder.Services.AddScoped<Vorgang>();
CorePerfect.Oberflaeche.BefehleErweiterungen.AddBefehle(builder.Services, VhsPerfekt.Web.VhsPerfektBefehle.Registrieren);   // Befehlssuche, Tastaturbefehle (coreperfect, QA-71)
// Hilfe, Spezifikation und Doku (docs/**/*.md, beim Bauen nach Dokumentation/ kopiert).
builder.Services.AddSingleton<VhsPerfekt.Web.Dokumentation.Dokumentkatalog>(_ => new());

// Handy-Test im lokalen Netz (Profil "lan"): HTTPS auf allen Schnittstellen, öffentliche Adresse = LAN-IP.
VhsPerfekt.Web.LanBetrieb.Einrichten(builder);

builder.Services
    .AddVhsPerfektAnwendung(oeffentlicheAdresse)
    .AddVhsPerfektInfrastruktur(builder.Configuration, builder.Environment.ContentRootPath, builder.Environment.IsDevelopment())
    .AddVhsPerfektMocks(builder.Configuration);

if (schulung.Aktiv)
{
    var spielzeit = new VhsPerfekt.Application.Betrieb.Spielzeit(DateTimeOffset.Now, 0, zone: VhsPerfekt.Domain.Gemeinsam.Zeitzone.Aktuell);
    builder.Services.AddSingleton(spielzeit);
    builder.Services.Replace(ServiceDescriptor.Singleton<TimeProvider>(spielzeit));
    builder.Services.AddSingleton(schulung);
    builder.Services.AddSingleton<VhsPerfekt.Infrastructure.Betrieb.Schulungsbetrieb>();
    // Drehbuch (QA-72): Ereignisse von außen (Webshop, Krankmeldung, Mail, Brief, Telefon, Kontoauszug) zu festen Spielzeiten.
    var drehbuchDatei = builder.Configuration["Schulung:Drehbuch"] ?? Path.Combine(AppContext.BaseDirectory, "Startdaten", "schulungsdrehbuch.json");
    builder.Services.AddSingleton(d => VhsPerfekt.Web.Betrieb.Drehbuchspieler.Laden(drehbuchDatei,
        d.GetRequiredService<ILoggerFactory>().CreateLogger<VhsPerfekt.Web.Betrieb.Drehbuchspieler>()));
    builder.Services.AddSingleton<VhsPerfekt.Web.Betrieb.Drehbuchspieler>();
    builder.Services.AddSingleton<VhsPerfekt.Application.Betrieb.IDrehbuchEinspieler>(d => d.GetRequiredService<VhsPerfekt.Web.Betrieb.Drehbuchspieler>());
}

// Webschutz aus coreperfect: Sicherheitsheader und Rate-Limits je IP für die öffentlichen Pfade
builder.Services.AddWebschutz(builder.Configuration, o =>
{
    foreach (var p in new[] { "/checkin", "/brief", "/uebersetzen", "/k", "/u", "/portal/dozierende/anmelden", "/portal/dozierende/link",
                 "/portal/dozierende/kalender", "/portal/teilnehmende/anmelden", "/portal/teilnehmende/link", "/portal/teilnehmende/kalender",
                 "/portal/teilnehmende/email" })
    {
        o.OeffentlichePfade.Add(p);
    }

    // Personen- und Finanzdaten nicht im Browser- oder Proxy-Cache ablegen
    foreach (var p in new[] { "/dokumente", "/finanzen", "/personen", "/auswertungen" })
    {
        o.OhneCache.Add(p);
    }

    o.Csp["media-src"] = "'self' blob: mediastream:";   // QR-Scanner (Kamera)
    o.Csp["worker-src"] = "'self' blob:";
    o.Csp.Remove("manifest-src");
    o.PermissionsPolicy = "camera=(self), microphone=(), geolocation=(), payment=(), usb=()";
    o.Ergaenzen = (kontext, h) =>
    {
        if (kontext.Request.Path.Equals("/shop/shop.js", StringComparison.OrdinalIgnoreCase))
        {
            // Die Web-Komponente wird als ES-Modul von fremden Websites (z. B. TYPO3) geladen; Module brauchen CORS.
            // Unbedenklich: öffentliche, statische Datei ohne Zugangsdaten.
            h["Access-Control-Allow-Origin"] = "*";
            h["Cross-Origin-Resource-Policy"] = "cross-origin";
        }
    };
});
// Öffentliche Buchungs-API (Webshop, TYPO3): CORS, Proof-of-Work, Rate-Limits, Test-Identitätsdienst.
builder.Services.AddShopApi(builder.Configuration, builder.Environment);
builder.Services.AddSingleton(new VhsPerfekt.Application.Integration.IntegrationOptionen(builder.Configuration.GetValue("Integration:LichtbildFristTage", 14)));

// Zusätzliche Honorarmodelle (Plugins): je DLL im Ordner „plugins/honorare“ (Erweiterungspunkt, I6).
var honorarPlugins = VhsPerfekt.Application.Finanzen.Honorare.HonorarPlugins.Laden(builder.Services,
    Path.Combine(builder.Environment.ContentRootPath, builder.Configuration["Finanzen:HonorarPlugins"] ?? "plugins/honorare"));

// Schlüssel für Anmelde-Cookies dauerhaft im Datenverzeichnis halten, damit ein Neustart niemanden abmeldet.
builder.Services.AddDataProtection()
    .SetApplicationName("VhsPerfekt")
    .PersistKeysToFileSystem(new DirectoryInfo(schluesselOrdner));

// Betrieb hinter einem Reverse Proxy (nginx/Apache), der TLS übernimmt.
var hinterProxy = builder.Configuration.GetValue("ReverseProxy:Aktiv", false);
if (hinterProxy)
{
    // Vertraut werden nur Proxys aus Loopback und den konfigurierten Netzen (Docker: Netz des Proxy-Containers).
    var netze = builder.Configuration.GetSection("ReverseProxy:VertrauteNetze").Get<string[]>() ?? [];
    builder.Services.Configure<ForwardedHeadersOptions>(o =>
    {
        o.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto | ForwardedHeaders.XForwardedHost;
        foreach (var netz in netze)
        {
            o.KnownIPNetworks.Add(System.Net.IPNetwork.Parse(netz));
        }

        // Nur der eigene Hostname wird als X-Forwarded-Host übernommen.
        if (builder.Configuration["ReverseProxy:Host"] is { Length: > 0 } host)
        {
            o.AllowedHosts = [host];
        }
    });
}

var app = builder.Build();

if (args.Contains("--datenbankstand"))
{
    // Vorabprüfung beim Ausrollen (ausrollen.sh): Was würde DIESE Version mit den vorhandenen Datenbanken tun? Ändert nichts.
    // Eine Zeile je Datenbank „DATENBANKSTAND|Rolle|Datenbank|Stand|ist|soll|Hinweis“, Exitcode siehe Datenbankstand.Exitcode.
    var zustaende = await Datenbankstand.PruefenAsync(app.Services);
    foreach (var z in zustaende)
    {
        Console.WriteLine($"DATENBANKSTAND|{z.Rolle}|{z.Datenbank}|{z.Stand}|{z.Ist ?? "-"}|{z.Soll}|{z.Hinweis.ReplaceLineEndings(" ")}");
    }

    return Datenbankstand.Exitcode(zustaende);
}

foreach (var plugin in honorarPlugins)
{
    app.Logger.LogInformation("Honorarmodell-Plugin geladen: {Plugin}", plugin);
}

if (schulung.Aktiv && schulung.VorlagenBauen)
{
    // Schulungsbetrieb: Vorlagen aller Sprungmarken bauen und beenden (tools/instanzen.ps1 vorlagen).
    await app.Services.GetRequiredService<VhsPerfekt.Infrastructure.Betrieb.Schulungsbetrieb>().VorlagenBauenAsync(_ => DatenFuellenAsync(app));
    return 0;
}

try
{
    if (schulung.Aktiv)
    {
        await app.Services.GetRequiredService<VhsPerfekt.Infrastructure.Betrieb.Schulungsbetrieb>().VorbereitenAsync();
    }

    await DatenbankInitialisierung.InitialisierenAsync(app.Services);
}
catch (DatenbankschemaVeraltetException fehler)
{
    // Entwicklungsphase ohne Migrationen: klare Meldung statt Absturz mit unverständlichen SQL-Fehlern.
    app.Logger.LogCritical("{Meldung}", fehler.Message);
    Console.Error.WriteLine(fehler.Message);
    return 2;
}
catch (VhsPerfekt.Infrastructure.Dokumentation.KommentarSchemaException fehler)
{
    app.Logger.LogCritical("{Meldung}", fehler.Message);
    Console.Error.WriteLine(fehler.Message);
    return 2;
}

await DatenFuellenAsync(app);

if (Array.IndexOf(args, "--zugangslink") is var stelle and >= 0)
{
    // Ersten Zugang auf einem neuen Server erzeugen (ohne Oberfläche): Link zum Passwort-Setzen für eine Benutzerkennung.
    await using var bereich = app.Services.CreateAsyncScope();
    var kennung = stelle + 1 < args.Length ? args[stelle + 1] : "";
    if (await bereich.ServiceProvider.GetRequiredService<IAnmeldeBruecke>().KontoNachKennungAsync(kennung) is not { Aktiv: true } fach)
    {
        Console.Error.WriteLine($"Kein aktives Benutzerkonto mit der Kennung „{kennung}“ und einer Rolle.");
        return 2;
    }

    var link = await bereich.ServiceProvider.GetRequiredService<Zugaenge>().ZugangslinkAsync(fach.Id);
    Console.WriteLine(new Uri(oeffentlicheAdresse, link));
    return 0;
}

if (hinterProxy)
{
    app.UseForwardedHeaders();
}

if (app.Configuration["PathBase"] is { Length: > 1 } pfad)
{
    app.UsePathBase(pfad);
}

// Routing ausdrücklich NACH der Pfad-Basis: sonst ordnet das automatisch vorangestellte Routing den Pfad mit „/vhsperfekt“ zu und beantwortet
// POST-Formulare (z. B. die Anmeldeseite) mit 405
app.UseRouting();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseSicherheitsheader();
app.UseCors();
app.UseRateLimiter();
VhsPerfekt.Web.Betrieb.SchulungApi.UseSchulungWartung(app);

app.UseSerilogRequestLogging();
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseAnmeldung();
app.UseAuthentication();
CorePerfect.Oberflaeche.Sprache.SprachenErweiterungen.UseCorePerfectSprachen(app);   // Sprache je Anfrage (Konto, Cookie, Browser); Formate bleiben deutsch
app.UseAuthorization();
VhsPerfekt.Web.Sicherheit.DozierendenBereich.UseDozierendenBereich(app);
app.UseAntiforgery();

app.MapStaticAssets();
// Lebenszeichen für Container-Healthcheck und Proxy: Datenbank erreichbar? Ohne Anmeldung, ohne Inhalte.
app.MapGet("/gesund", async (VhsPerfektDbContext db) => await db.Database.CanConnectAsync()
    ? Results.Text("ok")
    : Results.Text("Datenbank nicht erreichbar", statusCode: StatusCodes.Status503ServiceUnavailable)).DisableRateLimiting();
app.MapAnmeldung();
CorePerfect.Oberflaeche.Sprache.SprachenErweiterungen.MapCorePerfectSprachen(app);
app.MapPost("/rolle-wechseln", async (HttpContext http, [FromForm] string rolle, [FromForm] string? zurueck,
    IAuditProtokoll protokoll, VhsPerfektDbContext db) =>
{
    if (!Enum.TryParse<Rolle>(rolle, out var neueRolle) || MockAnmeldung.AlsBenutzer(http.User)?.Rollen.Contains(neueRolle) != true)
    {
        return Results.Forbid();
    }

    await protokoll.ProtokollierenAsync("Anmeldung.RolleGewechselt", $"Aktive Rolle gewechselt zu {neueRolle.Anzeigename()}");
    await db.SaveChangesAsync();
    await AnmeldeEndpunkte.ClaimsErsetzenAsync(http, MockAnmeldung.RollenClaim, [neueRolle.ToString()]);

    var ziel = zurueck ?? string.Empty;
    var lokal = !ziel.Contains("//", StringComparison.Ordinal) && !ziel.Contains('\\') && !ziel.Contains(':');
    return Results.LocalRedirect("~/" + (lokal ? ziel.TrimStart('/') : string.Empty));
}).RequireAuthorization();
// Auskunft nach Art. 15 DSGVO als JSON oder PDF (jede Auskunft wird protokolliert).
app.MapGet("/personen/{id:guid}/auskunft.{format}", async (Guid id, string format, HttpContext http,
    VhsPerfekt.Application.Datenschutz.DatenschutzDienst datenschutz, VhsPerfekt.Application.Datenschutz.IAuskunftPdf pdf) =>
{
    var rolle = MockAnmeldung.AlsBenutzer(http.User)?.Rolle;
    if (rolle is null or Rolle.Fachbereichsleitung)
    {
        return Results.Forbid();
    }

    var auskunft = await datenschutz.AuskunftAsync(id);
    var datei = $"auskunft-{Pseudonym.Kurz(id)}-{DateTime.Today:yyyy-MM-dd}";
    return format switch
    {
        // Als Brief archiviert (PDF, Datenstand, SHA-256) und mit QR-Code „Translate this letter in your language“.
        "pdf" => Results.File((await http.RequestServices.GetRequiredService<VhsPerfekt.Application.Dokumente.DokumentDienst>()
            .AuskunftArchivierenAsync(auskunft, link => pdf.Erzeugen(auskunft, link))).Pdf, "application/pdf", datei + ".pdf"),
        "json" => Results.File(System.Text.Json.JsonSerializer.SerializeToUtf8Bytes(auskunft, new System.Text.Json.JsonSerializerOptions
        {
            WriteIndented = true,
            Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
            Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() },
        }), "application/json", datei + ".json"),
        _ => Results.NotFound(),
    };
}).RequireAuthorization();

// Kalenderdatei (ICS) einer Belegung: alle Termine bzw. bei Kontingenten die eingebuchten.
app.MapGet("/belegungen/{id:guid}/termine.ics", async (Guid id, VhsPerfekt.Application.Anmeldung.AnmeldungDienst anmeldung) =>
{
    var (datei, inhalt) = await anmeldung.KalenderdateiAsync(id);
    return Results.File(System.Text.Encoding.UTF8.GetBytes(inhalt), "text/calendar", datei);
}).RequireAuthorization();

// Weitere Anhänge; Binärdateien (z. B. Rechnungs-PDF) liegen als Base64 mit dem Typzusatz „;base64“ vor.
app.MapGet("/postausgang/{id:guid}/anhang/{nr:int}", async (Guid id, int nr, VhsPerfekt.Application.Postausgang.INachrichtenSpeicher speicher) =>
{
    if (await speicher.LadenAsync(id) is not { } n || nr < 0 || nr >= n.WeitereAnhaenge.Count)
    {
        return Results.NotFound();
    }

    var a = n.WeitereAnhaenge[nr];
    return a.Typ.EndsWith(";base64", StringComparison.Ordinal)
        ? Results.File(Convert.FromBase64String(a.Inhalt), a.Typ[..^7], a.Name)
        : Results.File(System.Text.Encoding.UTF8.GetBytes(a.Inhalt), a.Typ, a.Name);
}).RequireAuthorization();

// Finanzen: XRechnung, SEPA-Datei, Prüfexport, Verfahrensdoku, Buchungsstapel. Rechte prüfen die Dienste.
app.MapGet("/finanzen/belege/{id:guid}/xrechnung.xml", async (Guid id, VhsPerfekt.Application.Finanzen.IFinanzSpeicher speicher, HttpContext http) =>
    MockAnmeldung.AlsBenutzer(http.User)?.Rolle is { } r && VhsPerfekt.Application.Finanzen.Finanzrollen.Lesen.Contains(r)
    && await speicher.BelegAsync(id) is { Xml: { } xml } b
        ? Results.File(System.Text.Encoding.UTF8.GetBytes(xml), "application/xml", $"{b.Nummer}-xrechnung.xml")
        : Results.NotFound()).RequireAuthorization();
app.MapGet("/finanzen/laeufe/{id:guid}/sepa.xml", async (Guid id, VhsPerfekt.Application.Finanzen.IFinanzSpeicher speicher, HttpContext http) =>
    MockAnmeldung.AlsBenutzer(http.User)?.Rolle is { } r && VhsPerfekt.Application.Finanzen.Finanzrollen.Lesen.Contains(r)
    && await speicher.ZahlungslaufAsync(id) is { Xml: { } xml } lauf
        ? Results.File(System.Text.Encoding.UTF8.GetBytes(xml), "application/xml", VhsPerfekt.Application.Finanzen.ZahlungsDienst.Dateiname(lauf))
        : Results.NotFound()).RequireAuthorization();
app.MapGet("/finanzen/uebergaben/{id:guid}.csv", async (Guid id, VhsPerfekt.Application.Finanzen.IFinanzSpeicher speicher, HttpContext http) =>
    MockAnmeldung.AlsBenutzer(http.User)?.Rolle is { } r && VhsPerfekt.Application.Finanzen.GobdDienst.PruefRollen.Contains(r)
    && await speicher.UebergabeAsync(id) is { } u
        ? Results.File(System.Text.Encoding.UTF8.GetBytes(u.Inhalt), "text/csv", u.Datei)
        : Results.NotFound()).RequireAuthorization();
app.MapGet("/finanzen/pruefexport", async (DateOnly von, DateOnly bis, VhsPerfekt.Application.Finanzen.GobdDienst gobd) =>
{
    try
    {
        var (datei, zip) = await gobd.PruefexportAsync(von, bis);
        return Results.File(zip, "application/zip", datei);
    }
    catch (InvalidOperationException ex)
    {
        return Results.Problem(ex.Message, statusCode: StatusCodes.Status403Forbidden);
    }
}).RequireAuthorization();
// Auswertungen als XLSX oder CSV (Rechte und Fachbereichsfilter im Dienst; jeder Export wird protokolliert).
app.MapGet("/auswertungen/{bericht}.{format}", async (string bericht, string format, Guid? semester, int? fb, int? jahr,
    VhsPerfekt.Application.Betrieb.AuswertungsDienst dienst, VhsPerfekt.Application.Betrieb.ITabellenExport export) =>
{
    try
    {
        var t = await dienst.TabelleAsync(bericht, new VhsPerfekt.Application.Betrieb.Auswertungsfilter(semester, fb, jahr));
        await dienst.ExportProtokollierenAsync(bericht, format);
        var datei = $"{bericht}-{DateTime.Today:yyyy-MM-dd}.{format}";
        return format switch
        {
            "xlsx" => Results.File(export.Xlsx(t), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", datei),
            "csv" => Results.File(t.Csv(), "text/csv; charset=utf-8", datei),
            _ => Results.NotFound(),
        };
    }
    catch (InvalidOperationException ex)
    {
        return Results.Problem(ex.Message, statusCode: StatusCodes.Status403Forbidden);
    }
}).RequireAuthorization();
app.MapGet("/finanzen/verfahrensdokumentation.md", async (VhsPerfekt.Application.Finanzen.GobdDienst gobd) =>
    Results.File(System.Text.Encoding.UTF8.GetBytes(await gobd.VerfahrensdokuAsync()), "text/markdown", "verfahrensdokumentation-finanzen.md")).RequireAuthorization();

// Nachdruck aus dem Dokumentarchiv: immer das Original, nach Prüfung des SHA-256-Hashs (protokolliert).
app.MapGet("/dokumente/{id:guid}.pdf", async (Guid id, VhsPerfekt.Application.Dokumente.DokumentDienst dokumente) =>
{
    try
    {
        var (datei, inhalt) = await dokumente.NachdruckAsync(id);
        return Results.File(inhalt, "application/pdf", datei);
    }
    catch (InvalidOperationException ex)
    {
        return Results.Problem(ex.Message, statusCode: StatusCodes.Status409Conflict);
    }
}).RequireAuthorization();

// Anhang einer Nachricht im Postausgang (z. B. Kalenderdatei der Anmeldebestätigung).
app.MapGet("/postausgang/{id:guid}/anhang", async (Guid id, VhsPerfekt.Application.Postausgang.INachrichtenSpeicher speicher) =>
    await speicher.LadenAsync(id) is { AnhangName: { } name, AnhangInhalt: { } inhalt } n
        ? Results.File(System.Text.Encoding.UTF8.GetBytes(inhalt), n.AnhangTyp ?? "application/octet-stream", name)
        : Results.NotFound()).RequireAuthorization();

// Kommentare zu Spezifikation und Doku als Markdown (zum Einarbeiten); Rechte prüft der Dienst.
app.MapGet("/dokumentation/kommentare.md", async (VhsPerfekt.Application.Dokumentation.KommentarDienst kommentare) =>
{
    try
    {
        return Results.File(System.Text.Encoding.UTF8.GetBytes(await kommentare.AlsMarkdownAsync()), "text/markdown; charset=utf-8", "kommentare-vhsperfekt.md");
    }
    catch (InvalidOperationException)
    {
        return Results.StatusCode(StatusCodes.Status403Forbidden);
    }
}).RequireAuthorization();

// Excel-Export der Personenliste mit den aktuellen Filtern. Jeder Export wird protokolliert (DSGVO).
app.MapGet("/personen/export", async (string? suche, string? rolle, string? status, int? fb, bool? dubletten,
    IPersonenExport export, IAuditProtokoll protokoll, VhsPerfektDbContext db, TimeProvider uhr) =>
{
    var filter = new PersonenFilter(
        suche,
        Enum.TryParse<Personenrolle>(rolle, out var r) ? r : null,
        Enum.TryParse<Personenstatus>(status, out var s) ? s : null,
        fb,
        dubletten == true);
    var datei = await export.ExcelAsync(filter);
    await protokoll.ProtokollierenAsync("Personen.Export",
        $"Personenliste als Excel exportiert (Suche: {suche ?? "–"}, Rolle: {rolle ?? "–"}, Status: {status ?? "–"}, Fachbereich: {fb?.ToString() ?? "–"})");
    await db.SaveChangesAsync();
    return Results.File(datei, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
        $"personen-{uhr.GetLocalNow():yyyy-MM-dd-HHmm}.xlsx");
}).RequireAuthorization();
app.MapShopApi();
VhsPerfekt.Web.Betrieb.SchulungApi.MapSchulungApi(app);
VhsPerfekt.Web.Portal.PortalApi.MapPortalApi(app);
app.MapRazorComponents<App>()
    .AddAdditionalAssemblies(AnmeldeOberflaeche.Seiten)
    .AddInteractiveServerRenderMode();

await app.RunAsync();
return 0;

// Start- und Grunddaten, im Entwicklungs- und Testsystem Demodaten (auch für den Vorlagenbau des Schulungsbetriebs).
static async Task DatenFuellenAsync(WebApplication app)
{
    // Startdaten der VHS (Briefkopf, Fachbereiche, Benutzerkonten). Idempotent: lädt nur, was noch fehlt.
    var startdaten = app.Configuration["Startdaten:Datei"] ?? Path.Combine("Startdaten", "testbenutzer-vhs-auental.json");
    startdaten = Path.IsPathRooted(startdaten) ? startdaten : Path.Combine(AppContext.BaseDirectory, startdaten);
    if (File.Exists(startdaten))
    {
        await using var bereich = app.Services.CreateAsyncScope();
        await bereich.ServiceProvider.GetRequiredService<StartdatenLader>().AusDateiLadenAsync(startdaten);
    }
    else
    {
        app.Logger.LogWarning("Startdaten {Datei} nicht gefunden; es gibt keine Benutzerkonten", startdaten);
    }

    // Logo und Website für Briefe und Aushänge (Einstellungen → Einrichtung).
    await using (var bereich = app.Services.CreateAsyncScope())
    {
        app.Services.GetRequiredService<VhsPerfekt.Application.Stammdaten.Briefkopf>()
            .Uebernehmen(await bereich.ServiceProvider.GetRequiredService<VhsPerfekt.Application.Stammdaten.IStammdaten>().EinrichtungAsync());
    }

    // Aufbewahrungsfristen (Vorschläge) anlegen, falls die Tabelle leer ist.
    await using (var bereich = app.Services.CreateAsyncScope())
    {
        await bereich.ServiceProvider.GetRequiredService<VhsPerfekt.Application.Datenschutz.DatenschutzDienst>().GrundeinstellungenAsync();
        await bereich.ServiceProvider.GetRequiredService<VhsPerfekt.Application.Anmeldung.VorlagenDienst>().GrundeinstellungenAsync();
        await bereich.ServiceProvider.GetRequiredService<VhsPerfekt.Application.Programm.QualifikationsDienst>().GrundeinstellungenAsync();
        await bereich.ServiceProvider.GetRequiredService<VhsPerfekt.Application.Durchfuehrung.UnterrichtsappDienst>().GrundeinstellungenAsync();
    }

    if (app.Configuration.GetValue("Demodaten:Anlegen", false))
    {
        await Demodaten.AllesAnlegenAsync(app.Services, app.Configuration.GetValue("Demodaten:Massendaten", 0), app.Logger);
    }
}
