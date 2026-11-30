using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using VhsPerfekt.Application.Postausgang;

namespace VhsPerfekt.Adapters.Mocks;

public static class Registrierung
{
    /// <summary>Registriert Testanmeldung und simulierte Zustellkanäle. Echte Adapter ersetzen sie später je Kanal.</summary>
    public static IServiceCollection AddVhsPerfektMocks(this IServiceCollection dienste, IConfiguration konfiguration)
    {
        dienste.AddSingleton<IZustellKanal, MockMailKanal>();
        dienste.AddSingleton<IZustellKanal, MockSchnittstellenKanal>();
        dienste.AddSingleton<VhsPerfekt.Application.Dokumente.IUebersetzer, MockUebersetzer>();
        dienste.AddSingleton<VhsPerfekt.Application.Programm.IGeokodierer, MockGeokodierer>();
        dienste.AddScoped<VhsPerfekt.Application.Integration.IBamfSchnittstelle, MockBamf>();
        dienste.AddSingleton<VhsPerfekt.Application.Portal.IVirenpruefung, MockVirenpruefung>();
        return dienste;
    }
}
