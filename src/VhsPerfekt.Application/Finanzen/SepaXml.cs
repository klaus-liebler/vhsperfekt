using System.Text;
using VhsPerfekt.Domain.Finanzen;
using CorePerfect.Zahlungen;

namespace VhsPerfekt.Application.Finanzen;

/// <summary>Macht aus einem Zahlungslauf die SEPA-Datei; geschrieben wird sie vom Baustein <see cref="SepaDatei"/>.</summary>
public static class SepaXml
{
    public static string Lastschrift(Zahlungslauf lauf, Finanzeinstellungen einst, DateTimeOffset erstellt)
    {
        ArgumentNullException.ThrowIfNull(lauf);
        return Encoding.UTF8.GetString(SepaDatei.Lastschrift(lauf.NachrichtId, erstellt, lauf.Ausfuehrung, Konto(einst), lauf.Aktiv.Select(p =>
            new Lastschriftposten(p.EndToEndId, p.BetragCent, p.MandatReferenz ?? "", p.MandatDatum ?? lauf.Ausfuehrung, p.Sequenz == "FRST", p.Name, p.Iban, p.Bic,
                p.Verwendungszweck)).ToList()));
    }

    public static string Ueberweisung(Zahlungslauf lauf, Finanzeinstellungen einst, DateTimeOffset erstellt)
    {
        ArgumentNullException.ThrowIfNull(lauf);
        return Encoding.UTF8.GetString(SepaDatei.Ueberweisung(lauf.NachrichtId, erstellt, lauf.Ausfuehrung, Konto(einst), lauf.Aktiv.Select(p =>
            new Ueberweisungsposten(p.EndToEndId, p.BetragCent, p.Name, p.Iban, p.Bic, p.Verwendungszweck)).ToList()));
    }

    private static Auftraggeber Konto(Finanzeinstellungen einst)
    {
        ArgumentNullException.ThrowIfNull(einst);
        return new(einst.Kontoinhaber, einst.Iban, einst.Bic, einst.GlaeubigerId);
    }
}
