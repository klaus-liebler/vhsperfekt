using VhsPerfekt.Domain.Datenschutz;
using VhsPerfekt.Domain.Gemeinsam;

namespace VhsPerfekt.Domain.Tests.Gemeinsam;

public class PseudonymTests
{
    [Fact]
    public void Pseudonyme_unterscheiden_sich_auch_bei_Ids_aus_derselben_Millisekunde()
    {
        // UUIDv7: Der Anfang ist der Zeitstempel. Früher bestand das Pseudonym nur daraus – alle Personen eines Imports hießen gleich.
        var ids = Enumerable.Range(0, 200).Select(_ => Ids.Neu()).ToList();
        ids.Select(id => id.ToString("N")[..8]).Distinct().Count().ShouldBeLessThanOrEqualTo(2); // der Anfang der Id: fast immer nur einer

        var pseudonyme = ids.Select(Pseudonym.Kurz).ToList();

        pseudonyme.Distinct().Count().ShouldBe(200);
        pseudonyme.ShouldAllBe(p => p.Length == 10 && p.All(char.IsAsciiHexDigitLower));
        Pseudonym.Person(ids[0]).ShouldBe($"Person {pseudonyme[0]}");
    }
}
