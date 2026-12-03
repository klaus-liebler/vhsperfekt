# Schulungsbetrieb: Instanzen mit Spielzeit

Stand: 03.12.2026 · QA-68, QA-72 (Drehbuch)

Für Schulungen der Verwaltung bekommt jede teilnehmende Person (bis 20) eine **eigene VhsPerfekt-Instanz mit eigener Datenbank**. Jede Instanz
ist eine Kopie einer fertigen **Vorlage** (PostgreSQL `CREATE DATABASE … TEMPLATE`, wenige Sekunden) und hat ihre eigene **Spielzeit**: Die
Kursleitung springt zu benannten Zeitpunkten einer Woche am Tresen, lässt die Zeit laufen, hält sie an oder rafft sie. Der Schulungsbetrieb
arbeitet nur mit erfundenen Daten (Demodaten, Mock-Postausgang).

## Begriffe

| Begriff | Bedeutung |
| --- | --- |
| Instanz | eigener Prozess mit eigener Datenbank `vhsperfekt_iNN`, eigener Spielzeit und eigenem Port (ab 5301) |
| Spielzeit | die Uhr, nach der VhsPerfekt fachlich lebt: „heute“, Fristen, Startseite, zeitgesteuerte Automatik |
| Realzeit | die echte Uhr: Anmeldung (Cookies), Wartezeiten, Abruftakte, Postausgang-Takt |
| Tempo | 1 normal, 0,1 Zeitlupe, 60 Zeitraffer, 0 angehalten |
| Bezugstag | Montag der Woche, in der die Vorlagen gebaut wurden; alle Marken liegen relativ dazu |
| Sprungmarke | benannter Spielzeitpunkt mit beschriebenem Zustand; je Marke eine Vorlage `vhsperfekt_vorlage_<marke>` |

## Sprungmarken (Schulungswoche)

| Marke | Spielzeit | Zustand |
| --- | --- | --- |
| `ausgangslage` | Montag 7:30 | Tresen öffnet: frische Demodaten, Anmeldungen, Aufgaben in den Körben |
| `mo-1800` | Montag 18:00 | Abendkurse beginnen: Anwesenheit und Check-in |
| `di-0800` | Dienstag 8:00 | nach der ersten Nacht: Automatik gelaufen (Aufgaben, Erinnerungen, Rechnungs- und Mahnvorschläge) |
| `fr-1300` | Freitag 13:00 | Wochenende naht: Mindestteilnehmerzahlen der nächsten Woche, offene Aufgaben |
| `mo2-0730` | Montag eine Woche später, 7:30 | eine Woche Betrieb mit Automatik: Eskalationen, Fristen, Kursbeginne |

Jede spätere Marke entsteht beim Vorlagenbau aus der vorigen: Die Spielzeit läuft stundenweise vor, und jeder zeitgesteuerte Lauf
(stündlich, nachts, morgens) läuft einmal je überschrittenem Zeitpunkt – genau wie im Betrieb.

## Regeln

- **Ein Prozess, eine Datenbank, eine Spielzeit je Instanz.** Instanzen teilen nur den PostgreSQL-Container.
- **Nur gekennzeichnete Datenbanken werden gelöscht:** Instanzdatenbanken tragen den Kommentar `VhsPerfekt-Schulungsinstanz`; ein Sprung
  löscht nur so gekennzeichnete Datenbanken – nie eine des Echt- oder Testbetriebs.
- **Zustand nur aus Vorlagen:** Ein Sprung kopiert immer eine Vorlage (vorwärts wie rückwärts). Ohne Sprung lässt sich die Uhr nur
  vorstellen, nie zurück.
- **Vorlagen gehören zum Softwarestand:** Passt das Schema einer Vorlage nicht zur Anwendung, bricht der Start mit „Vorlagen neu bauen“ ab.
- **Fachliche Zeit ist Spielzeit:** „heute“, Fristen, Erfassungszeit, Startseite und die zeitgesteuerten Läufe (Spielzeitplaner prüft jede
  Sekunde, welche Zeitpunkte überschritten sind, und startet jeden Lauf einmal).
- **Realzeit-Ausnahmen:** Anmeldung (Cookies), Antiforgery, Postausgang- und Shop-Takt, Wartezeiten.
- **Getrennte Anmeldungen:** Der Cookie-Name trägt den Instanznamen, mehrere Instanzen lassen sich im selben Browser öffnen.
- **Kursleitung vor Teilnehmenden:** `sperren` nimmt den Teilnehmenden die Steuerung; die Seite „Spielzeit“ nennt den Grund.

## Drehbuch: Ereignisse von außen (QA-72)

Ohne Drehbuch ändert sich zwischen zwei Marken nur, was die Automatik selbst tut (Aufgaben, Erinnerungen, Rechnungs- und Mahnvorschläge). Das
**Drehbuch** `tools/Testdaten/schulungsdrehbuch.json` ergänzt Ereignisse von außen mit festem Spielzeitpunkt, damit an jeder Marke echte Arbeit
am Tresen liegt:

| Spielzeit | Ereignis | Eingang | erwartete Reaktion |
| --- | --- | --- | --- |
| Mo 8:40 | Teilnehmerin ruft wegen Material an | Rückrufbitte (wie Schnellauswahl) | zurückrufen, Aufgabe erledigen |
| Mo 9:10, 9:25 | zwei Webshop-Anmeldungen, eine per Lastschrift auf einen vollen Kurs | Shop-Dienst hinter der Shop-API | Anmeldung bzw. Warteliste, Dubletten- und Adressprüfung |
| Mo 11:30 | Abmeldung per Mail | Aufgabe „Eingang“ im Korb Teilnehmerservice | Frist und Gebühr prüfen, stornieren, bestätigen |
| Mo 15:30 | Kursleitung Pilates meldet sich für den Abend krank | Dozierendenportal (als die Kursleitung) | Fachbereichsleitung: Vertretung oder Absage |
| Di 7:45 | Brief: Ermäßigungsnachweis nachgereicht | Aufgabe „Eingang“ | Ermäßigung erfassen |
| Di 10:00 | Webshop-Anmeldung | Shop | Anmeldung mit Rechnung |
| Mi 10:00 | Kontoauszug (Zahlungseingänge, ggf. Rücklastschrift) | Zahlungsimport (camt.053) | zuordnen, Rücklastschrift klären |
| Do 11:00 | Rückfrage des BAMF zur Kursbeginnmeldung | Aufgabe „Eingang“ im Korb Integrationskurs-Team | Nachweis nachreichen |
| Do 16:20 | Teilnehmer möchte umbuchen | Rückrufbitte | Umbuchung anbieten |
| Fr 9:00 | Bitte um Ratenzahlung | Aufgabe „Eingang“ im Korb Buchhaltung | Ratenzahlung klären |
| So 19:00 | Webshop-Anmeldung am Wochenende | Shop | am Montag in den Anmeldungen |
| Mo2 9:00, 10:30 | Mail-Anfrage, Anruf einer Kursleitung (nach der letzten Marke, nur live) | Aufgabe „Eingang“, Rückrufbitte | beantworten |

Regeln:

- **Gleicher Weg wie im Betrieb:** Jedes Ereignis geht durch den echten Eingang (Dienst hinter Shop-API, Dozierendenportal, Zahlungsimport) und
  erzeugt dieselben Aufgaben, Protokolleinträge und Folgeschritte. Mail, Brief und Telefon haben keinen eigenen Eingang: Sie werden zur Aufgabe
  „Eingang bearbeiten (Mail, Brief)“ bzw. zur Rückrufbitte im zuständigen Korb (Teilnehmerservice oder die im Drehbuch genannte Rolle), mit
  Verweis auf die Person. Nur erfundene Daten; Namen erfundener Personen sind bewusst verfremdet.
- **Vorlagenbau:** Beim stundenweisen Vorlaufen hält die Uhr zusätzlich an jedem Ereignis an; das Ereignis trifft zu seiner Spielzeit ein, vor den
  zeitgesteuerten Läufen desselben Zeitpunkts. Jede Marke enthält damit alle Ereignisse bis zu ihrem Zeitpunkt.
- **Live:** Läuft die Spielzeit (oder wird sie vorgestellt), spielt die Instanz fällige Ereignisse selbst ein – jedes höchstens einmal
  (Zeitraum „nach dem letzten Takt bis jetzt“), nach einem Sprung ab dem neuen Zeitpunkt.
- **Nachvollziehbar:** Jedes eingespielte Ereignis steht mit Ergebnis im Protokoll (`Schulung.Drehbuch`); ein gescheitertes Ereignis (z. B. Kurs
  fehlt) steht dort als nicht erfolgreich und hält die übrigen nicht auf.
- **Für die Kursleitung lesbar:** Die Seite **Spielzeit** zeigt die nächsten fünf Ereignisse und alle eingetroffenen mit Ergebnis und erwarteter Reaktion.
- **Geprüft:** `DrehbuchTests` (Web) spielt das Drehbuch auf den Demodaten durch und prüft je Marke die erwarteten Aufgaben, Buchungen und den Kontoauszug;
  ein zweiter Test prüft, dass zwischen je zwei Marken etwas von außen passiert.

### Drehbuch-Datei

```json
{ "id": "mo-1530-krank", "zeit": "mo 15:30", "art": "ausfall-kursleitung",
  "titel": "Kursleitung Pilates meldet sich für heute Abend krank",
  "erwartet": "Aufgabe der Fachbereichsleitung: Vertretung finden oder Termin absagen …",
  "daten": { "kurs": "26H-704", "grund": "Krankheit (Erkältung)" } }
```

- `zeit`: Wochentag und Uhrzeit relativ zum Bezugstag (`mo` … `so`, `mo2` … `so2` für die zweite Woche).
- Kurse mit der Demo-Kursnummer (`26H-…`); sie wird wie die Demodaten auf das aktuelle Semester verschoben.
- Arten und Angaben: `shop-buchung` (kurs, vorname, nachname, email, strasse, plz, ort, zahlart `rechnung`/`lastschrift`, iban),
  `ausfall-kursleitung` (kurs, grund, nachricht – nächster Termin des Kurses, Kursleitung braucht ein Portalkonto), `eingang` (kanal, betreff,
  text, rolle; Absender: `kurs` + `teilnehmer` = n-te angemeldete Person oder `absender`), `telefon` (wie eingang, anliegen, telefon),
  `kontoauszug` (keine Angaben). In Betreff und Text stehen `{Name}`, `{Kurs}`, `{Kursnummer}`.
- Andere Datei: Einstellung `Schulung:Drehbuch` (Pfad). Fehlt die Datei, läuft der Schulungsbetrieb ohne Ereignisse von außen.

## Bedienung

- **Spielzeitleiste** oben auf jeder Seite: Instanz, Spielzeit, Tempo, Link zur Seite **Spielzeit** (`/spielzeit`): Anhalten/Weiter,
  Tempo 0,1 · 1 · 10 · 60, vorstellen um 1 Stunde, 1 Tag, 1 Woche, Sprungmarken mit „Hierhin springen“ (mit Rückfrage).
- Nach einem Sprung laden geöffnete Seiten selbst neu; während des Sprungs zeigt die Instanz kurz „Zeitsprung läuft …“.
- **Werkzeug der Kursleitung** `tools/instanzen.ps1`:

```powershell
docker compose -f deploy/docker-compose.yml up -d          # PostgreSQL
.\tools\instanzen.ps1 vorlagen                               # einmal je Softwarestand (gut 1 Minute)
.\tools\instanzen.ps1 starten -Anzahl 12                     # i01 … i12 auf 5301 …; -Rechner <IP> für Zugriff im Netz
.\tools\instanzen.ps1 liste
.\tools\instanzen.ps1 springen di-0800                       # alle Instanzen (oder -Instanzen i01,i02)
.\tools\instanzen.ps1 tempo 60
.\tools\instanzen.ps1 anhalten
.\tools\instanzen.ps1 sperren                                # Teilnehmende steuern nicht mehr selbst
.\tools\instanzen.ps1 entfernen                              # Prozesse beenden, Instanzdatenbanken löschen
```

Das Werkzeug legt einen zufälligen Leitstandschlüssel im Arbeitsverzeichnis (`%TEMP%\vhsperfekt-schulung`) an; die Instanzen nehmen
Steuerbefehle nur mit diesem Schlüssel an (`/schulung/…`, Kopf `X-Schulung-Schluessel`). Teilnehmende im selben Netz erreichen ihre
Instanz mit `-Rechner <Name oder IP>` (Ports 5301 ff. in der Firewall freigeben).

## Technik

`Spielzeit` (Application/Betrieb) ist ein `TimeProvider`; im Schulungsbetrieb ersetzt er die Systemuhr in der Dependency Injection.
`Zeitplan` (Infrastructure/Hintergrund) ist die gemeinsame Liste der zeitgesteuerten Läufe – im Echtbetrieb als Quartz-Cron, im
Schulungsbetrieb führt sie der `Spielzeitplaner` nach Spielzeit aus. `Schulungsbetrieb` (Infrastructure/Betrieb) baut Vorlagen, bereitet
Instanzen vor und springt; `Schulungsdatenbanken` kopiert und löscht Datenbanken mit Kennzeichnung. Das Drehbuch (`Drehbuch`, Application/Betrieb)
spielt der `Drehbuchspieler` (Web/Betrieb, Schnittstelle `IDrehbuchEinspieler`) ein; der `Spielzeitplaner` ruft ihn vor den fälligen Läufen auf.
