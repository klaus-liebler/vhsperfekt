using VhsPerfekt.Application.Programm;
using VhsPerfekt.Domain.Programm;

namespace VhsPerfekt.Tests.Gemeinsam;

internal static class Testkalender
{
    /// <summary>Nur die Feiertage in NRW, keine Schulferien.</summary>
    public static Kalender OhneFerien { get; } = Mit();

    public static Kalender Mit(params Ferienzeitraum[] ferien) => new(ferien, Landesregeln.Nrw);
}
