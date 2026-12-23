using VhsPerfekt.Application.Programm;

namespace VhsPerfekt.Application.Tests.Programm;

/// <summary>Anbindung des Bausteins CorePerfect.Kalender; die Berechnung selbst ist dort getestet.</summary>
public class LandesregelnTests
{
    [Fact]
    public void Nrw_hat_elf_landesweite_Feiertage()
    {
        var feiertage = Landesregeln.Nrw.Feiertage(2026);

        feiertage.Count.ShouldBe(11);
        feiertage.ShouldContain((new DateOnly(2026, 6, 4), "Fronleichnam"));
        feiertage.ShouldContain((new DateOnly(2026, 11, 1), "Allerheiligen"));
        Landesregeln.Nrw.Feiertag(new DateOnly(2026, 4, 3)).ShouldBe("Karfreitag");
        Landesregeln.Nrw.Feiertag(new DateOnly(2026, 11, 2)).ShouldBeNull();
        Landesregeln.Nrw.Land.ShouldBe("Nordrhein-Westfalen");
    }

    [Fact]
    public void Ausserhalb_der_berechneten_Jahre_gibt_es_keinen_Feiertag_statt_eines_Fehlers()
        => Landesregeln.Nrw.Feiertag(new DateOnly(Landesregeln.Nrw.Feiertagsjahre.Von - 1, 12, 25)).ShouldBeNull();
}
