<p align="center">
  <img src="docs/praesentation/logo/vhsperfekt-logo-hell.png" alt="VhsPerfekt" width="320">
</p>

<h3 align="center">Die Verwaltungssoftware, die mitdenkt – für Volkshochschulen, die mehr Zeit für Bildung haben wollen.</h3>

<p align="center">
  <a href="LICENSE"><img alt="Lizenz EUPL-1.2" src="https://img.shields.io/badge/Lizenz-EUPL--1.2-0f6b6b"></a>
</p>

<p align="center">
  <img src="docs/screenshots/held.png" alt="Startseite im Teilnehmerservice am Dienstagmorgen: zwei Rückrufbitten im Gruppenkorb, darunter was die nächtliche Automatik erledigt hat (Erinnerungen vor Kursbeginn, Briefe, Anwesenheitsliste)" width="900">
</p>

---

## Präsentationen

| | |
|---|---|
| **[VhsPerfekt – Funktionsüberblick (PDF)](docs/praesentation/VhsPerfekt-Praesentation.pdf)** | Alle Bereiche mit Bildschirmfotos ([PowerPoint](docs/praesentation/VhsPerfekt-Praesentation.pptx)) |
| **[Eine turbulente Woche an der vhs (PDF)](docs/praesentation/woche/woche.pdf)** | Eine Woche Alltag als Geschichte ([PowerPoint](docs/praesentation/woche/woche.pptx), [Drehbuch](docs/praesentation/woche/drehbuch.md)) |
| **[Sicherheit, Datenschutz und Betrieb (PDF)](https://github.com/klaus-liebler/coreperfect/blob/main/docs/praesentation/sicherheit-datenschutz-betrieb/sicherheit-datenschutz-betrieb.pdf)** | Für IT-Leitung und Datenschutz; gemeinsam für alle Anwendungen auf Basis von coreperfect ([was in VhsPerfekt gilt](docs/sicherheit-und-betrieb.md)) |
| [Kurs-QR: Aushang](docs/muster/kurs-qr-aushang.pdf) · [Programmheft](docs/muster/kurs-qr-programmheft.pdf) | Druckmuster |

---

## Warum VhsPerfekt?

Am Tresen steht jemand mit einem Berechtigungsschein, das Telefon klingelt, der Yoga-Kurs ist voll, und morgen fällt eine
Kursleitung aus. **VhsPerfekt nimmt Ihnen dabei so viel Routine ab wie möglich – und sagt Ihnen immer, was als Nächstes zu tun ist.**

- **Offen, frei und in öffentlicher Hand.** VhsPerfekt steht unter der [Open-Source-Lizenz der EU, EUPL-1.2](https://eupl.eu/1.2/de/)
  ([Lizenztext](LICENSE)). Jede Kommune darf die Software kostenlos nutzen, prüfen, anpassen und selbst oder beim
  Dienstleister betreiben. Verbesserungen bleiben offen und kommen allen Volkshochschulen zugute – keine Lizenzgebühren je
  Arbeitsplatz, keine Abhängigkeit von einem Hersteller.
- **Sie sehen morgens, was ansteht.** Die Startseite zeigt Ihre Aufgaben, den Korb Ihres Teams und was die Software über Nacht
  schon erledigt hat: Rechnungen, Wartelisten, Erinnerungen, Mahnvorschläge.
- **Nichts ist ein Rätsel.** Ist eine Schaltfläche grau, sagt ein Hinweis, warum – und was Sie tun können: „Bitte zuerst den
  Ausweis prüfen“, „Kurs ist ausgebucht – auf die Warteliste setzen?“.
- **Nach jedem Schritt kommt der nächste.** Person angelegt? Dann direkt anmelden, Bescheinigung drucken oder Lastschrift
  erfassen – VhsPerfekt bietet die naheliegenden Folgeschritte an.
- **Die Automatik arbeitet, Sie behalten die Kontrolle.** Wartelisten rücken nach, Mindestteilnehmerzahlen werden geprüft,
  Rechnungen entstehen von selbst. Alles wird protokolliert; heikle Schritte (Lastschrift, Mahnung, Löschlauf) gibt immer ein Mensch frei.
- **Nichts geht verloren.** Ändert sich ein Name, eine Adresse oder eine Rolle, bleibt der alte Stand erhalten. Ein Klick zeigt,
  was wann galt und wer es eingetragen hat.
- **Alle verstehen Sie.** Jede Mail an Teilnehmende enthält einen Link zur Übersetzung in ihre Sprache, jeder Brief einen
  QR-Code „Translate this letter in your language“.
- **Einchecken per QR-Code.** Teilnehmende scannen den Code am Kursraum, Kursleitungen scannen Ausweise – oder haken die Liste ab.
- **Datenschutz ist eingebaut, nicht angeflanscht.** Sperren, Archivieren, Anonymisieren und Auskunft nach DSGVO sind normale
  Abläufe mit Vier-Augen-Prinzip.

VhsPerfekt entsteht gemeinsam mit einer Volkshochschule in NRW als Pilot. Die **Volkshochschule Auental** in den Bildern und
Demodaten ist erfunden, ebenso ihre Orte und alle Namen.

---

## Ein Rundgang

<table>
  <tr>
    <td width="50%"><img src="docs/screenshots/anmeldung.png" alt="Anmeldung am Tresen"><br>
      <b>Anmeldung am Tresen in drei Schritten.</b> Person, Kurs, Zahlung. Jeder Kurs zeigt sofort, ob er buchbar ist – und
      wenn nicht, warum.</td>
    <td width="50%"><img src="docs/screenshots/personen.png" alt="Personenliste mit Suche und Filtern"><br>
      <b>Suchen statt blättern.</b> Name, früherer Name, Geburtsdatum oder Ort; „Yilmaz“ findet auch „Yılmaz“. Filter mit
      Trefferzahlen, Rundschreiben und Excel-Export direkt aus der Liste.</td>
  </tr>
  <tr>
    <td><img src="docs/screenshots/datenhistorie.png" alt="Datenhistorie einer Person"><br>
      <b>Datenhistorie.</b> Heirat, Umzug, neue Rolle: Nichts wird überschrieben. Die Zeitleiste zeigt jede Änderung mit
      Datum, Grund und Bearbeiter, der Stichtag zeigt den Stand von damals.</td>
    <td><img src="docs/screenshots/kurs-neu.png" alt="Kurs anlegen im Schnellweg"><br>
      <b>Kurs anlegen in einer Minute.</b> Wochentag, Uhrzeit, Anzahl – Ferien und Feiertage werden automatisch ausgelassen,
      ungeeignete Räume und Lehrkräfte sind gesperrt und sagen, warum.</td>
  </tr>
  <tr>
    <td><img src="docs/screenshots/raumplan.png" alt="Raumplan mit Konflikt"><br>
      <b>Raumplan.</b> Die Woche je Standort auf einen Blick, Doppelbelegungen rot mit Link zum Kurs.</td>
    <td><img src="docs/screenshots/anwesenheit.png" alt="Anwesenheitsliste mit Check-in per QR-Code"><br>
      <b>Anwesenheit und Check-in.</b> Minuten- und UE-genau, per QR-Code, Ausweis-Scan oder Haken. Nacherfassungen brauchen
      einen Grund.</td>
  </tr>
  <tr>
    <td><img src="docs/screenshots/aufgaben.png" alt="Aufgaben mit Gruppenkörben und Eskalation"><br>
      <b>Aufgaben im Team.</b> Gruppenkörbe je Rolle und Fachbereich, übernehmen, zuweisen, Vertretung im Urlaub;
      Überfälliges geht automatisch an die Leitung.</td>
    <td><img src="docs/screenshots/finanzen.png" alt="Finanzen: offene Forderungen und was zu tun ist"><br>
      <b>Finanzen nach GoBD.</b> Rechnungen, SEPA-Lastschrift, Kontoauszüge, Mahnwesen und Honorare – mit einer Liste
      „Was ist zu tun?“ statt Suchen in Menüs.</td>
  </tr>
  <tr>
    <td><img src="docs/screenshots/integrationskurs.png" alt="Integrationskurse mit BAMF-Abrechnung"><br>
      <b>Integrationskurse.</b> Berechtigungen, Ausweisprüfung ohne Kopie, UE je Modul und BAMF-Abrechnung. Fehlt eine
      Prüfung, ist die Kursbeginnmeldung gesperrt und nennt die Personen.</td>
    <td><img src="docs/screenshots/postausgang.png" alt="Postausgang"><br>
      <b>Postausgang.</b> Jede Mail und jede Meldung an andere Stellen läuft über den Postausgang – nachvollziehbar,
      wiederholbar, protokolliert.</td>
  </tr>
  <tr>
    <td><img src="docs/screenshots/start.png" alt="Startseite „Was steht an?“ mit eigenen Aufgaben, Gruppenkorb und den heute automatisch erledigten Schritten"><br>
      <b>Was steht an?</b> Die Startseite zeigt eigene Aufgaben, den Korb des Teams und was die Automatik heute schon
      erledigt hat – heikle Schritte warten auf Freigabe.</td>
    <td><img src="docs/screenshots/dashboard.png" alt="Dashboard mit Auslastung je Fachbereich, Umsatz je Monat und unterbelegten Kursen"><br>
      <b>Dashboard für die Leitung.</b> Auslastung je Fachbereich, Umsatz, Ausfallquote, offene Aufgaben und die Kurse, die
      demnächst unter der Mindestteilnehmerzahl liegen – Details und Export unter „Auswertungen“.</td>
  </tr>
</table>

### Für Teilnehmende und Kursleitungen – auf dem Handy

<table>
  <tr>
    <td width="33%" align="center"><img src="docs/screenshots/portal-teilnehmende.png" alt="Teilnehmendenportal „Meine vhs“" width="260"><br>
      <b>„Meine vhs“</b> – Termine, Buchungen, Rechnungen, Einchecken, eigene Daten.</td>
    <td width="33%" align="center"><img src="docs/screenshots/portal-dozierende.png" alt="Dozierendenportal" width="260"><br>
      <b>Dozierendenportal</b> – Termine, Anwesenheit, Nachricht an den Kurs, Honorar, Ausfall melden.</td>
    <td width="33%" align="center"><img src="docs/screenshots/kurs-qr-handy.png" alt="Kursseite nach Scan des Kurs-QR-Codes" width="260"><br>
      <b>Kurs-QR</b> – aus dem Programmheft scannen und direkt anmelden.</td>
  </tr>
</table>

---

## Was VhsPerfekt kann

### Personen
- Teilnehmende, Kursleitungen, Mitarbeitende und Organisationen (Firmen, Jobcenter, Behörden) an einem Ort
- Fehlertolerante Suche über Namen, frühere Namen, Geburtsdatum, Ort und E-Mail
- Dublettenprüfung beim Anlegen, Vergleichsansicht und Zusammenführen
- Buchungsvollmachten (Eltern, Betreuung, Arbeitgeber) und Einwilligungen je Kanal und Zweck
- Vollständige Datenhistorie: Änderung ab Datum oder Korrektur, immer mit Grund
- Rundschreiben an gefilterte Gruppen mit Vorlagen, Gestaltung und Vorschau

### Programm und Räume
- Semester, Fachbereiche, Kursarten und Kurse mit Dozierendenteam, Entgelt und Buchungsregeln
- Schnellweg für regelmäßige Kurse, unbefristete Kurse und 10er-Karten, Semesterkopie
- Feiertage NRW und Schulferien automatisch berücksichtigt
- Orte, Gebäude und Räume mit Merkmalen (barrierefrei, EDV, BAMF-Zulassung …), Wegbeschreibung und Raumplan
- Hybride Veranstaltungen (Raum + Online)
- Qualifikationen der Lehrkräfte mit Ablaufdatum; ungeeignete Einsätze werden erkannt
- Schlüssel- und Transponderverwaltung, Info-Monitore „Heute im Haus“ fürs Foyer

### Anmeldung und Durchführung
- Tresen-Assistent, Online-Buchung, Buchung durch Auftraggeber oder Integrationskurs-Team – alle mit derselben Buchungsprüfung
- Warteliste mit automatischem Nachrücken, Storno und Umbuchung nach AGB, Ermäßigungen mit Nachweis
- Bestätigungen mit Kalenderdatei und Übersetzungslink; alle Texte als pflegbare Vorlagen
- Anwesenheit per QR-Check-in, Ausweis-Scan oder Liste
- Teilnahmebescheinigungen und Bildungsurlaub (AWbG) als PDF, revisionssicher archiviert mit Prüfsumme
- Mindestteilnehmerzahl im Blick: rechtzeitig „durchführen oder absagen?“ – Absage informiert alle automatisch

### Aufgaben und Automatik
- „Was steht an?“ auf der Startseite: eigene Aufgaben, Gruppenkorb, Bei Kolleg:innen, heute automatisch erledigt
- Fristen, Eskalation an die Leitung, Abwesenheit und Vertretung
- Zeitgesteuerte Routinen (Erinnerungen, Wartelisten, Rechnungslauf, Qualifikationen) – jede Aktion im Protokoll

### Finanzen
- Rechnungen, Gutschriften und Stornos nach GoBD, lückenlos nummeriert und unveränderbar
- Teilnehmerkonto mit offenen Posten, SEPA-Lastschrift und Überweisung, Kontoauszug einlesen mit Zuordnungsvorschlag
- Mahnwesen mit Freigabe, XRechnung für Firmen und Behörden
- Honorare der Kursleitungen nach flexiblen Modellen, Übergabe an die Finanzsoftware, Export für die Prüfung

### Integrationskurse
- Berechtigungen, Identitätsprüfung am Original, Lichtbild nur zum Sichtvergleich
- UE-genaue Anwesenheit je Modul, Kostenbeitrag, BAMF-Abrechnung und Fahrtkosten
- Prüfungen (DTZ, „Leben in Deutschland“)

### Portale und Webshop
- Teilnehmendenportal „Meine vhs“ und Dozierendenportal, für das Handy gemacht, Anmeldung per Link aus der Mail
- Kurs-QR-Codes fürs Programmheft und für Aushänge
- Webshop-Baustein für die eigene Website (auch als TYPO3-Erweiterung)
- Unterrichts-Apps, die Kursleitungen ihrem Kurs zuordnen

### Auswertungen, Datenschutz und Betrieb
- Dashboard und Auswertungen (Auslastung, Umsatz, unterbelegte Kurse) mit Excel- und CSV-Export, VHS- und WbG-Statistik
- Archivieren, Sperren, Anonymisieren; Löschläufe nach Aufbewahrungsfristen mit Vier-Augen-Freigabe
- Auskunft nach Art. 15 DSGVO als PDF auf Knopfdruck
- Anmeldung mit Passwort und zweitem Faktor oder über die Anmeldung der Kommune (SAML/OIDC)
- Datenübernahme aus Fremdsystemen mit Probelauf, tägliche Sicherung mit Wiederherstellungstest
- Eingebaute Hilfe, geführte Touren für Schulung und Abnahme, Schulungsinstanzen mit eigener „Spielzeit“

---

## Weiterlesen

### Für Mitarbeitende
| | |
|---|---|
| [Hilfe zur Bedienung](docs/hilfe.md) | Grundprinzipien und Abläufe Schritt für Schritt (auch in der Anwendung unter „Hilfe“) |
| [Abnahme-Drehbuch](docs/abnahme-a.md) | Zwölf typische Aufgaben zum Durchklicken – dieselben wie die geführten Touren |
| [Dozierendenportal und Kurs-QR](docs/dozierendenportal.md) | Was Kursleitungen und Teilnehmende auf dem Handy sehen |
| [Webshop](docs/webshop.md) | Online-Buchung auf der vhs-Website |
| [Schulungsbetrieb](docs/schulungsbetrieb.md) | Eigene Übungsinstanzen mit Spielzeit für Schulungen |
| [Handy-Test](docs/handy-test.md) | Check-in mit der Handykamera ausprobieren |

### Spezifikation
| | |
|---|---|
| [Überblick](docs/spezifikation/README.md) | Die Spezifikation ist die maßgebliche Beschreibung von VhsPerfekt |
| [Anforderungen](docs/spezifikation/anforderungen.md) | Fachliche und nichtfunktionale Anforderungen, Use Cases |
| [Architektur](docs/spezifikation/architektur.md) | Aufbau und Fachkonzepte |
| [Fahrplan](docs/spezifikation/fahrplan.md) | Iterationen und Abnahmen |
| [Buchungs-Shop-Plugin](docs/spezifikation/buchungs-shop-plugin.md) | Konzept für die Online-Buchung |
| [Klick-Prototyp](docs/spezifikation/prototyp-verwaltung.html) | Früher Entwurf der Oberfläche (im Browser öffnen) |

### Für IT, Datenschutz und Entwicklung
| | |
|---|---|
| [Funktionen im Detail und Entwicklung](docs/README.md) | Alle Bereiche ausführlich, Starten, Bauen und Testen |
| [Schnittstellen](docs/schnittstellen.md) | Mail, Messaging, VHS-Systeme, Stadtverwaltung, Finanzen, BAMF |
| [Bereitstellung und Betrieb](docs/bereitstellung.md) | Handbuch für Administratorinnen und Administratoren |
| [Sicherung und Wiederherstellung](docs/betrieb.md) | Sicherung, Wiederherstellung, Messwerte |
| [Sicherheit und Betrieb](docs/sicherheit-und-betrieb.md) (Systemprofil und Ist-Stand; Zielbild in coreperfect) · [OWASP-Checkliste](docs/sicherheit.md) | Sicherheitskonzept |
| [Nichtfunktionale Anforderungen](docs/nichtfunktionale-anforderungen.md) | Nachweise im Repository |
| [Datenmodell](docs/datenmodell.md) | Tabellenstrukturen |
| [Mandantenfähigkeit](docs/mandanten.md) | Konzept für mehrere Einrichtungen |
| [Laufzeitmessungen](docs/messungen.md) · [Personenliste](docs/personenliste-ladezeiten.md) | Gemessene Antwortzeiten |

---

## Selbst ausprobieren

Voraussetzungen: [.NET 11 SDK](https://dotnet.microsoft.com/) und Docker Desktop.

```powershell
docker compose -f deploy/docker-compose.yml up -d
dotnet run --project src\VhsPerfekt.Web --launch-profile http
```

Dann <http://localhost:5189> öffnen und beim **Übungszugang** ein Konto wählen. Die Anwendung legt beim ersten Start
Demodaten an: drei Standorte, rund 40 Kurse und 3.000 erfundene Personen. Unter **Hilfe → Abnahme und Schulung** führen
Touren Schritt für Schritt durch die wichtigsten Abläufe.

Technik in einem Satz: ASP.NET Core Blazor Server mit Radzen und PostgreSQL, Oberfläche und Fachcode auf Deutsch.

---

## Lizenz

VhsPerfekt ist freie Software unter der [European Union Public Licence 1.2 (EUPL-1.2)](LICENSE), der Open-Source-Lizenz der
Europäischen Union. Sie gilt in allen Amtssprachen der EU gleichermaßen ([deutsche Fassung](https://eupl.eu/1.2/de/)) und ist mit
gängigen Open-Source-Lizenzen wie GPL, LGPL und MPL verträglich.
