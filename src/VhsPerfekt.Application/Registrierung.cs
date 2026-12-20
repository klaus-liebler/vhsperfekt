using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using VhsPerfekt.Application.Personen;
using VhsPerfekt.Application.Postausgang;

namespace VhsPerfekt.Application;

public static class Registrierung
{
    public static IServiceCollection AddVhsPerfektAnwendung(this IServiceCollection dienste, Uri oeffentlicheAdresse)
    {
        dienste.AddSingleton(TimeProvider.System);
        dienste.AddSingleton<IUebersetzungslinks>(new Uebersetzungslinks(oeffentlicheAdresse));
        dienste.AddScoped<PostausgangDienst>();
        dienste.AddScoped<Zustellung>();
        dienste.AddScoped<PersonenDienst>();
        dienste.AddScoped<AnspracheDienst>();
        dienste.AddScoped<Personen.PersonenrollenDienst>();
        dienste.AddScoped<Personen.Stammdatenaenderung>();
        dienste.AddScoped<Rundschreiben>();
        dienste.AddSingleton(Programm.Landesregeln.Nrw); // Bundesland der Einrichtung: Stufe 1 fest NRW (NFA-13)
        dienste.AddScoped<Programm.ProgrammDienst>();
        dienste.AddScoped<Programm.InfomonitorDienst>();
        dienste.AddScoped<Statistik.SmartStatistikDienst>();
        dienste.AddScoped<Programm.SchluesselDienst>();
        dienste.AddScoped<Durchfuehrung.UnterrichtsappDienst>();
        dienste.AddScoped<Programm.Terminnachricht>();
        dienste.AddScoped<Programm.MerkmalKatalogDienst>();
        dienste.AddScoped<Programm.QualifikationsDienst>();
        dienste.AddScoped<Programm.IDozenteneinsatz>(d => d.GetRequiredService<Programm.QualifikationsDienst>());
        dienste.AddScoped<Datenschutz.DatenschutzDienst>();
        dienste.AddSingleton<Stammdaten.Briefkopf>();
        dienste.AddScoped<Stammdaten.EinrichtungDienst>();
        dienste.AddScoped<Dokumentation.KommentarDienst>();
        dienste.AddScoped<Sicherheit.Benutzerverwaltung>();
        dienste.AddScoped<Anmeldung.AnmeldungDienst>();
        dienste.AddScoped<Durchfuehrung.Termincodes>();
        dienste.AddSingleton(new Durchfuehrung.OeffentlicheAdresse(oeffentlicheAdresse));
        dienste.AddScoped<Durchfuehrung.CheckinZugang>();
        dienste.AddScoped<Durchfuehrung.AnwesenheitDienst>();
        dienste.AddScoped<Dokumente.DokumentDienst>();
        dienste.AddScoped<Anmeldung.VorlagenDienst>();
        dienste.AddScoped<Aufgaben.AufgabenDienst>();
        dienste.AddScoped<Aufgaben.Routinen>();
        dienste.AddScoped<Programm.Entfernungen>();
        dienste.TryAddSingleton(new Integration.IntegrationOptionen());
        dienste.AddScoped<Integration.IntegrationDienst>();
        dienste.AddScoped<Betrieb.AuswertungsDienst>();
        dienste.AddScoped<Betrieb.ImportDienst>();
        dienste.AddScoped<Betrieb.AltdatenImportDienst>();
        dienste.AddScoped<Integration.IntegrationRoutinen>();
        dienste.AddScoped<Finanzen.FinanzDienst>();
        dienste.AddScoped<Finanzen.ZahlungsDienst>();
        dienste.AddScoped<Finanzen.MahnDienst>();
        dienste.AddScoped<Finanzen.GobdDienst>();
        dienste.AddScoped<Finanzen.FinanzRoutinen>();
        dienste.AddScoped<Finanzen.Honorare.HonorarDienst>();
        dienste.AddSingleton<Finanzen.Honorare.IHonorarModell, Finanzen.Honorare.HonorarProUe>();
        dienste.AddSingleton<Finanzen.Honorare.IHonorarModell, Finanzen.Honorare.HonorarBasisUeTeilnehmende>();
        dienste.AddSingleton<Finanzen.Honorare.HonorarModelle>();
        dienste.TryAddSingleton(new Shop.ShopOptionen());
        dienste.AddSingleton<Shop.ShopZwischenspeicher>();
        dienste.AddScoped<Shop.ShopDienst>();
        dienste.AddScoped<Shop.Schnellanmeldedienst>();
        dienste.AddScoped<Portal.PortalVerwaltung>();
        dienste.AddScoped<Portal.DozentenportalDienst>();
        dienste.AddScoped<Portal.TeilnehmendenportalDienst>();
        return dienste;
    }
}
