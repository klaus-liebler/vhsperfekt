using System.Security.Claims;
using VhsPerfekt.Adapters.Mocks;
using VhsPerfekt.Application.Protokoll;
using VhsPerfekt.Application.Sicherheit;
using VhsPerfekt.Infrastructure.Datenbank;
using CorePerfect.Sicherheit;

namespace VhsPerfekt.Web.Zugang;

/// <summary>
/// Brücke des Bausteins „Anmeldung“ zu VhsPerfekt (systemeigen): Konten sind die Benutzerkonten der Benutzerverwaltung (Verwaltung,
/// Kursleitungen, Teilnehmende der Portale); die Sitzung trägt dieselben Claims wie bisher (Login, Name, aktive und verfügbare Rollen,
/// Fachbereiche), sodass Rechte, Rollenwechsel und Protokoll unverändert bleiben.
/// </summary>
internal sealed class VhsPerfektBruecke(IBenutzerkontenPflege konten, IAuditProtokoll protokoll, VhsPerfektDbContext db, IServiceProvider dienste,
    IWebHostEnvironment umgebung, IConfiguration k) : IAnmeldeBruecke
{
    /// <summary>Rollen mit Leitungs-, Verwaltungs- oder Finanzrechten: zweiter Faktor Pflicht.</summary>
    public static readonly IReadOnlySet<Rolle> PflichtZumZweitenFaktor = new HashSet<Rolle>
    {
        Rolle.Leitung, Rolle.Verwaltungsleitung, Rolle.Buchhaltung, Rolle.Systemverwaltung, Rolle.Pruefung,
    };

    public string Produkt => "VhsPerfekt";

    /// <summary>Klick-Anmeldung: im Schulungsbetrieb, in einer Lerninstanz (Instanz:Art = Lernen) und in der Entwicklung.</summary>
    public bool TestanmeldungErlaubt =>
        dienste.GetService<VhsPerfekt.Infrastructure.Betrieb.Schulungsoptionen>() is { Aktiv: true }
        || string.Equals(k["Instanz:Art"], "Lernen", StringComparison.OrdinalIgnoreCase)
        || (umgebung.IsDevelopment() && k.GetValue("Anmeldung:TestanmeldungErlaubt", false));

    // Zuletzt gelesenes Konto (je Anfrage): Claims() folgt in der Anmeldung immer direkt auf KontoAsync()
    private Benutzerkonto? zuletzt;

    public async Task<Fachkonto?> KontoAsync(Guid id, CancellationToken abbruch = default)
    {
        zuletzt = await konten.ZumAendernAsync(id, abbruch);
        return zuletzt is null ? null : Fach(zuletzt);
    }

    public async Task<Fachkonto?> KontoNachKennungAsync(string kennung, CancellationToken abbruch = default)
        => (await konten.AlleMitInaktivenAsync(abbruch)).FirstOrDefault(b => b.Login == kennung.Trim().ToLowerInvariant()) is { } b ? Fach(b) : null;

    /// <summary>Benutzerkonten tragen keine Mailadresse (die steht an der Person) – keine Zuordnung über die Mail.</summary>
    public Task<Fachkonto?> KontoNachMailAsync(string email, CancellationToken abbruch = default) => Task.FromResult<Fachkonto?>(null);

    /// <summary>Konten der Verwaltung und Kursleitungen; Portal-Konten von Teilnehmenden nur das Demokonto (wie die frühere Testanmeldung).</summary>
    public async Task<IReadOnlyList<Fachkonto>> KontenAsync(CancellationToken abbruch = default)
        => (await konten.AlleMitInaktivenAsync(abbruch))
            .Where(b => !(b.Rollen.Count == 1 && b.Rollen[0] == Rolle.Teilnehmende) || (b.Hinweis?.Contains("Demo", StringComparison.Ordinal) ?? false))
            .OrderBy(b => b.Rollen.Min()).ThenBy(b => b.Name, StringComparer.CurrentCulture)
            .Select(Fach).ToList();

    public IEnumerable<Claim> Claims(Fachkonto konto)
    {
        ArgumentNullException.ThrowIfNull(konto);
        var b = zuletzt?.Id == konto.Id ? zuletzt : konten.ZumAendernAsync(konto.Id).GetAwaiter().GetResult();
        return b is null
            ? []
            : MockAnmeldung.Anmelden(b.AlsBenutzer(), "anmeldung").Claims.Select(c => new Claim(c.Type, c.Value)).ToList();
    }

    /// <summary>Rollen, die eine Anmeldung per Portallink (Mail) tragen darf.</summary>
    public static readonly IReadOnlySet<Rolle> Portalrollen = new HashSet<Rolle> { Rolle.Dozierende, Rolle.Teilnehmende };

    /// <summary>
    /// Sitzung neu gebildet (Rollen geändert, Stempelprüfung): aktive Rolle der bisherigen Sitzung behalten, solange das Konto sie noch hat.
    /// Wer per Portallink kam, behält nur die Portalrolle – sonst würde der Mail-Link den zweiten Faktor der Verwaltungsrollen umgehen.
    /// </summary>
    public static void AktiveRolleUebernehmen(ClaimsPrincipal alt, ClaimsIdentity neu)
    {
        ArgumentNullException.ThrowIfNull(alt);
        ArgumentNullException.ThrowIfNull(neu);
        var aktiv = alt.FindFirst(MockAnmeldung.RollenClaim)?.Value;
        if (neu.HasClaim(ClaimTypes.AuthenticationMethod, nameof(Anmeldeart.Portallink)) && Enum.TryParse<Rolle>(aktiv, out var portal))
        {
            NurPortalrolle(portal)(neu);
            return;
        }

        if (aktiv is null || !neu.FindAll(MockAnmeldung.VerfuegbareRolleClaim).Any(c => c.Value == aktiv))
        {
            return;
        }

        foreach (var c in neu.FindAll(MockAnmeldung.RollenClaim).ToList())
        {
            neu.RemoveClaim(c);
        }

        neu.AddClaim(new Claim(MockAnmeldung.RollenClaim, aktiv));
    }

    /// <summary>Sitzung auf eine Portalrolle beschränken (aktive und einzige verfügbare Rolle); ohne diese Rolle bleibt keine.</summary>
    public static Action<ClaimsIdentity> NurPortalrolle(Rolle portal) => neu =>
    {
        var hat = Portalrollen.Contains(portal) && neu.HasClaim(MockAnmeldung.VerfuegbareRolleClaim, portal.ToString());
        foreach (var c in neu.Claims.Where(c => c.Type is MockAnmeldung.RollenClaim or MockAnmeldung.VerfuegbareRolleClaim).ToList())
        {
            neu.RemoveClaim(c);
        }

        if (hat)
        {
            neu.AddClaim(new Claim(MockAnmeldung.RollenClaim, portal.ToString()));
            neu.AddClaim(new Claim(MockAnmeldung.VerfuegbareRolleClaim, portal.ToString()));
        }
    };

    public bool IstVerwaltung(ClaimsPrincipal benutzer) => MockAnmeldung.AlsBenutzer(benutzer)?.Rollen.Contains(Rolle.Systemverwaltung) == true;

    public async Task ProtokollierenAsync(string art, Guid? konto, string text, CancellationToken abbruch = default)
    {
        await protokoll.ProtokollierenAsync(art, text, konto is null ? null : "Benutzerkonto", konto,
            erfolgreich: !art.EndsWith("Fehlversuch", StringComparison.Ordinal) && !art.EndsWith("Abgelehnt", StringComparison.Ordinal)
                         && !art.EndsWith("Sperre", StringComparison.Ordinal), abbruch: abbruch);
        await db.SaveChangesAsync(abbruch);
    }

    private static Fachkonto Fach(Benutzerkonto b)
        => new(b.Id, b.Login, b.Name, null, b.Rollen.Order().Select(r => r.Anzeigename()).ToList(), b.Aktiv && b.Rollen.Count > 0,
            b.Rollen.Any(PflichtZumZweitenFaktor.Contains));
}
