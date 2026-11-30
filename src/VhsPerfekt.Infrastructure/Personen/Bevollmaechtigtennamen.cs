using VhsPerfekt.Domain.Anmeldung;
using VhsPerfekt.Domain.Personen;
using VhsPerfekt.Infrastructure.Datenbank;

namespace VhsPerfekt.Infrastructure.Personen;

/// <summary>
/// Namen der Bevollmächtigten (Person oder Organisation) zur Laufzeit – gebündelt in einer Abfrage je Art, keine Kopie in Vollmachten
/// oder Belegungen.
/// </summary>
internal static class Bevollmaechtigtennamen
{
    public static async Task ErgaenzenAsync(VhsPerfektDbContext db, IEnumerable<Person> personen, CancellationToken abbruch)
    {
        var vollmachten = personen.SelectMany(p => p.Vollmachten).ToList();
        if (vollmachten.Count == 0)
        {
            return;
        }

        var ids = vollmachten.Select(v => v.BevollmaechtigterId).Distinct().ToList();
        var namen = await new Namensquelle(db).LadenAsync(ids, [], ids, abbruch);
        foreach (var v in vollmachten.Where(v => v.BevollmaechtigterName is not "–"))
        {
            v.NameSetzen(namen.PersonOderOrganisation(v.BevollmaechtigterId));
        }
    }

    public static async Task<T> ErgaenzenAsync<T>(VhsPerfektDbContext db, T belegungen, CancellationToken abbruch)
        where T : IEnumerable<Belegung>
    {
        var liste = belegungen.Where(b => b.BevollmaechtigterId is not null).ToList();
        if (liste.Count > 0)
        {
            var ids = liste.Select(b => b.BevollmaechtigterId!.Value).Distinct().ToList();
            var namen = await new Namensquelle(db).LadenAsync(ids, [], ids, abbruch);
            foreach (var b in liste)
            {
                b.NameSetzen(namen.PersonOderOrganisation(b.BevollmaechtigterId!.Value));
            }
        }

        return belegungen;
    }
}
