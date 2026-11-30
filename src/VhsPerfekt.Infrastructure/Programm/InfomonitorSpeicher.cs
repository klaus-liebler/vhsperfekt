using Microsoft.EntityFrameworkCore;
using VhsPerfekt.Application.Programm;
using VhsPerfekt.Domain.Programm;
using VhsPerfekt.Infrastructure.Datenbank;

namespace VhsPerfekt.Infrastructure.Programm;

internal sealed class InfomonitorSpeicher(VhsPerfektDbContext db) : IInfomonitorSpeicher
{
    public async Task<IReadOnlyList<Infomonitor>> AlleAsync(CancellationToken abbruch = default)
        => await db.Infomonitore.OrderBy(m => m.Name).ThenBy(m => m.Id).ToListAsync(abbruch);

    public Task<Infomonitor?> LadenAsync(Guid id, CancellationToken abbruch = default)
        => db.Infomonitore.FirstOrDefaultAsync(m => m.Id == id, abbruch);

    public Task<Infomonitor?> ZumPruefwertAsync(string pruefwert, CancellationToken abbruch = default)
        => db.Infomonitore.FirstOrDefaultAsync(m => m.Pruefwert == pruefwert || m.VorschauPruefwert == pruefwert, abbruch);

    public void Hinzufuegen(Infomonitor monitor) => db.Infomonitore.Add(monitor);

    public Task SpeichernAsync(CancellationToken abbruch = default) => db.SaveChangesAsync(abbruch);
}
