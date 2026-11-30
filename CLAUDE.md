# VhsPerfekt – Übergabe für Claude Code

Webbasierte Verwaltung einer Volkshochschule. Pilot: **vhs Emsdetten Greven Saerbeck (vhs EGS)**. Einfach für Verwaltung,
Kursleitungen und Teilnehmende; Routinen automatisiert, aber immer protokolliert. Ansprechpartner: Klaus.

## Konzeptdokumente

**Spezifikation liegt in `docs/spezifikation/` und ist führend; bei fachlichen Änderungen die betroffene Spezifikationsdatei im selben Commit mitpflegen (FA-/NFA-Nummern nie neu vergeben).**
Dateien: `anforderungen.md`, `architektur.md`, `fahrplan.md`, `buchungs-shop-plugin.md`, `prototyp-verwaltung.html`.
Archiv (Stand 17.11.2026, nicht mehr gepflegt): die Claude Docs/Artifacts (Anforderungen 5zHT9KccZeiUj1xS1BmKNG, Architektur XVL9kYS5XcAYwGsoDQ4CN3, Fahrplan FFRgE1BfKbphyCYxcVz4S9,
Shop VsQFogXRz3dzQYZajLgoMm, Prototyp KR88btCTssLuRhCTYFGnbx unter https://claude.ai/artifact/…) – nur noch als Archiv.

- Im Repo: `README.md` (Einstieg für die Verwaltung mit Bildern aus `docs/screenshots/`; ohne Serveradressen und Offen-/Erledigt-Listen),
  `docs/README.md` (Funktionen im Detail je Iteration, Entwicklung), `docs/schnittstellen.md`, `docs/betrieb.md`, `docs/sicherheit.md`, `docs/webshop.md`,
  `docs/dozierendenportal.md`, `docs/abnahme-a.md` (Abnahme-Drehbuch), `docs/bereitstellung.md` (Bereitstellung und Betrieb für Admins), `deploy/server/README-server.md` (Runbook)

## Stack und Struktur

.NET 11, ASP.NET Core **Blazor Server** (SSR + InteractiveServer) mit **Radzen**, **EF Core + PostgreSQL 17** (Npgsql, seit 24.11.2026; vorher SQLite), Serilog, Quartz.NET.
Tests: xUnit v3 (Microsoft.Testing.Platform), Shouldly, Bogus, Verify. Weitere erlaubte Bibliotheken: ClosedXML,
PDFsharp/MigraDoc, QRCoder, html5-qrcode. **Nicht verwenden:** QuestPDF, Nager.Date, MediatR, AutoMapper, FluentAssertions
(neue Pakete nur nach Rückfrage; Microsoft.AspNetCore.OpenApi steht nicht auf der Liste).

```
src/VhsPerfekt.Domain          Fachmodell (bitemporal: BitemporaleVersion, ZeitlicheHistorie), keine Abhängigkeiten
src/VhsPerfekt.Application     Dienste/Anwendungsfälle, Ports (I…Speicher), Rechteprüfung, Protokoll
src/VhsPerfekt.Infrastructure  EF Core (VhsPerfektDbContext, Schema per EnsureCreated – derzeit keine Migrationen), Quartz-Jobs, PDF, Startdaten
src/VhsPerfekt.Adapters.Mocks  Sitzungs-Claims (MockAnmeldung), Mail/Schnittstellen, Übersetzer, Virenprüfung, Geokodierer, BAMF (Mocks)
src/VhsPerfekt.Web             Anmeldung (Zugang/: ASP.NET Core Identity, gleicher Baustein wie FraktionPerfekt), Blazor-Seiten (Components/Pages, Bausteine, Layout), Shop-API, Portale, Demodaten (Entwicklung/)
tests/…                     Domain, Application, Infrastructure (Wegwerf-Datenbank je Test aus Vorlage, Schema wie im Betrieb), Web (ShopTestHost), Shop.Komponente (Headless-Edge)
tools/Testdaten             Startdaten vhs EGS (testbenutzer-vhs-egs.json, logo), Beispiel-CSV für Importe
deploy/server               Bereitstellungs-Kit (Runbook, Schritt-Skripte, deploy.ps1)
```

## Befehle

```powershell
docker compose -f deploy/docker-compose.yml up -d            # PostgreSQL 17 für Entwicklung und Tests (127.0.0.1:5441)
dotnet build VhsPerfekt.slnx                                    # TreatWarningsAsErrors
dotnet test --project tests/VhsPerfekt.Web.Tests [--filter-class "*Name*"]
node tests/Shop.Komponente/komponententest.mjs http://localhost:5199
node tests/Touren/tourpruefung.mjs http://localhost:5199 [tour-id …]   # geführte Touren durchspielen (Hinweise = Schritte mit Vorarbeit)
```

Läuft Klaus' Instanz (sperrt `src/VhsPerfekt.Web/bin`), mit eigenem Ausgabeordner bauen/testen: `--artifacts-path <temp>`.
Eigene Testinstanz: Port **5199**, eigene Datenbank (`ConnectionStrings__VhsPerfekt=Host=127.0.0.1;Port=5441;Database=vhsperfekt_p5199;Username=vhsperfekt;Password=entwicklung`,
`Speicher__*` auf ein Temp-Verzeichnis),
`ASPNETCORE_ENVIRONMENT=Development`, `Sicherung__Aktiv=false`. Browserprüfung per Headless-Edge (CDP), bei mobilen Seiten 390 px.

## Regeln für die Zusammenarbeit

- **Alles in main:** keine Feature- oder Langläufer-Branches; direkt auf `main` arbeiten und committen (seit 21.11.2026, deploy-vorbereitung ist gemergt).
- **Nur lokal committen, nie pushen.** Commit-Trailer: `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`.
- **Klaus' laufende Instanz nie beenden oder anfassen**; Tests immer auf eigener DB/Port 5199.
- Build und alle Tests grün halten; neue Funktionen mit Tests (Rechte, Grenzfälle) und, bei Oberfläche, Browserprüfung.
- Geheimnisse (Zugangscode, Passwörter, Schlüssel, Zertifikate) nie ins Repo; nur Umgebungsvariablen auf dem Zielsystem.
- Server liebler.iui.hs-osnabrueck.de: **Änderungen nur nach Klaus' Go je Schritt**; jeden ssh-Befehl vorher in
  `deploy/server/protokoll/<datum>-*.md` eintragen (Befehl wörtlich, gekürzte Ausgabe, Geheimnisse geschwärzt).
- Berichte und Oberfläche auf Deutsch.
- **Spezifikation und Umsetzung synchron halten:** Was in einer Sitzung entschieden oder gebaut wird (neue Funktionen,
  geänderte Abläufe, Betriebsregeln, auch Erkenntnisse aus dem Chat), fließt im selben Commit in `docs/spezifikation/`
  ein (siehe unten). Kommentare aus der App (Verwaltung → Dokumentation → Alle Kommentare, Export
  `/dokumentation/kommentare.md`) einarbeiten und dort als erledigt markieren.
- **Auf fraktionperfekt übertragen:** Was hier entsteht (Funktionen, Betriebs-/Deploy-Werkzeuge, Regeln), inhaltlich
  angepasst auch in `C:\repos\fraktionperfekt` umsetzen (dort gelten dessen eigene Regeln, z. B. EF-Migrationen statt
  Neuaufbau der Datenbank). Je Übertragung kurz festhalten, was übernommen und was bewusst weggelassen wurde.
- Spezifikation liegt in `docs/spezifikation/` und ist führend; bei fachlichen Änderungen die betroffene Spezifikationsdatei im selben Commit mitpflegen (FA-/NFA-Nummern nie neu vergeben).

## Konventionen

- **Deutsch** in Oberfläche und Fachcode (Klassen, Methoden, Variablen: `Belegung`, `AnmeldenAsync`, `Freigabe`).
- **Gesperrte Aktionen erklären:** `BegruendeterButton` mit `Freigabe` (Nein + Grund als Tooltip), z. B. „Bitte zuerst …“.
- **Folgeschritte anbieten:** nach jeder Aktion `NaechsteSchritte` (Hauptschritt markiert); Anker brauchen den Seitenpfad (`personen/{id}#…`).
- **Bitemporal:** Stammdaten, Rollen, Merkmale, Adressen … nie überschreiben – „Änderung ab Datum“ vs. „Korrektur“, mit Grund; Datenhistorie zeigt alles.
- **Datenbank ohne Migrationen (Entwicklungsphase, nur Testdaten):** Schema per `EnsureCreated` aus dem Modell, danach `Zusatzschema`
  (SQL-Funktionen `suchtext`/`suchwoerter`/`namensuchtext`/`idhex`, Trigramm-Indizes, Sichten `v_…`) und Schemaversion (`Schemainfo`, Prüfsumme).
  Passt eine vorhandene Datenbank nicht zum Modell, bricht der Start mit „Datenbankschema veraltet“ ab; `Datenbank:BeiAbweichung=Beiseitelegen`
  (Entwicklung) bzw. `deploy.ps1 -DbNeu` (Testsystem) benennt sie in `…_alt_<Zeit>` um. Kommentare liegen in der eigenen Datenbank
  `<haupt>_kommentare`. **Vor dem ersten Produktivbetrieb werden wieder EF-Migrationen eingeführt.**
- **Normalisiert (11/2026):** keine Kopien (Namen, Anzeigetexte, Stände werden zur Laufzeit gelesen: `INamensquelle`, `Personensicht`),
  keine JSON-Spalten (Listen als eigene Tabellen, `Wertlisten`/`Listenwert<T>`), Erfassungsangaben im `Aenderungsvorgang`. Speicherformate:
  Ids `uuid` (UUIDv7 über `Ids.Neu`), Tage `date` (offenes Ende 9999-12-31), Zeitpunkte/Termine `timestamptz` in UTC, auf ms gekürzt
  (Anzeige über `Zeitzone`). Namen sortieren per ICU-Collation `DIN5007_2` (de-DE Telefonbuch); Suche direkt in den Versionen über
  `SqlFunktionen` + Trigramm-Indizes (pg_trgm), keine Suchtabelle. Rohes SQL: Bezeichner immer in Anführungszeichen (`"Personen"`).
  Nach Massenladen `DatenbankInitialisierung.StatistikAktualisierenAsync` (ANALYZE).
- **Stammdaten-Spalten (Grundreinigung 11/2026):** neue Personenangabe = versioniertes Merkmal (`MerkmalArt`, `AngabeAendern`), nie eine
  überschreibbare Spalte. Spalten der Stammdatentabellen stehen mit Einstufung in `Infrastructure/Datenbank/Spalteneinstufung.cs`
  (Führend / Anonymisierungsrest – Lese-Caches gibt es nicht mehr). Statistik rechnet zur Laufzeit (Geschlecht zum Kursdatum, Alter zum 31.12.).
  `ArchitekturTests` A/B/C sichern das ab.
- **Zurück zur Liste:** Listen schreiben Filter in die URL, Detail-Links tragen `?zurueck=` (`Ruecksprung`), Detailseiten `ZurueckZurListe`; zuletzt geöffnete Zeile wird markiert.
- **Datenschutz:** keine Personendaten in Logs/Protokoll (Pseudonyme `Pseudonym.Person(id)`), Exporte und Zugriffe auf Gesperrte protokollieren.
- **Mehrsprachigkeit:** jede Mail an Kundinnen/Kunden mit Übersetzungslink, jeder Brief mit QR-Code „Translate this letter in your language“ (Dokumentarchiv mit SHA-256).
- **EF Core:** begrenzte Abfragen (`Skip/Take`) und ungefilterte `First` immer eindeutig sortieren (Id als Tiebreaker);
  Warnungen sind in Entwicklung/Tests auf Throw (`Abfragewarnungen.Konfigurieren`). Enums als Text, DateTimeOffset binär (Zeitvergleiche ggf. im Speicher).
- **CSP ohne 'unsafe-inline' für Skripte:** keine Inline-Handler, Verhalten in `wwwroot/verhalten.js` (data-Attribute).
- Blazor-SSR-Formulare: `@formname`, das Formular muss beim POST gerendert werden; Seitennamen-Kollisionen mit Records → `…Seite`.
- Rechte im Dienst prüfen (nicht nur in der UI); Rollen: Leitung, Verwaltungsleitung, Fachbereichsleitung, Teilnehmerservice,
  Buchhaltung, Integrationskurs-Team, Systemverwaltung, Prüfung; Portale: Teilnehmende, Dozierende.

## Stand (16.11.2026)

Iterationen I0–I9 fertig: Personen (bitemporal, Dubletten, Vollmachten, Einwilligungen), Programm/Kurse/Orte/Raumplan, Datenschutz,
Anmeldung, Durchführung (Anwesenheit, Check-in per QR, Bescheinigungen, Briefe), Aufgaben (Körbe, Eskalation, Vertretung),
Finanzen/GoBD (Rechnungen, SEPA, Mahnwesen, Honorare, XRechnung), Integrationskurse (BAMF), Betrieb (Sicherung, Import, Auswertungen),
Webshop (API, Web-Komponente, TYPO3), Kurs-QR/Schnellanmeldung, Dozierenden- und Teilnehmendenportal.

Zuletzt (17.11.2026): Hilfe, Impressum, Dokumentation mit Kommentaren (eigene Datenbank, früher `kommentare.db`), Abnahme-/Schulungsmodus mit Touren
(`wwwroot/touren/abnahme.json`, `tour.js`), `deploy.ps1 -DbNeu`, Schnittstellenübersicht `docs/schnittstellen.md`.

Davor (Funde aus Klaus' Test):
- Startseite: Zähler-Badges, geordneter Startabgleich, „Heute automatisch erledigt“ gruppiert
- „Zurück zur gefilterten Liste“, Kurs-QR-Bogen mit Logo, Logo und Website als Einstellung
- Benutzerverwaltung (Einstellungen → Benutzer)
- Teilnehmende nach Terminausfall informieren, Bescheinigungsdruck auf der Personenseite
- Merkmal-Werttypen (Ja/Nein, Auswahl, Ganzzahl, Text) mit Raumbedingungen „mind. n“
- Rollen an Personen hinzufügen und beenden
- „Stammdaten ändern“ (Anrede, Geburtsname, Geschlecht …)

## Offene Abklärungen

Barzahlung (FA-145), BAMF-Kostenerstattungs-/Kostenbeitragssätze, Sachkonten im GoBD-Export (Kämmerei), echter
Virenscanner und Übersetzer (heute Mocks), interne Lehrfreigaben/Eignungsprüfung der vhs (Ablauf und Nachweise).

## Bereitstellung

Testsystem https://liebler.iui.hs-osnabrueck.de/vhsperfekt (nginx, Hochschulzertifikat in /etc/ssl/liebler, Node-RED unter /nodered).
Seit 28.11.2026 **gemeinsames Deploy-Kit** (`deploy/server`, wie ProfOMat, FraktionPerfekt, SchulPerfekt; Kit-Dateien nur über
`deploy/server/kit-abgleich.ps1` ändern, Simulation `deploy/test/simulation.sh`). VhsPerfekt-eigen: `konfiguration.env`, `umgebung.kit`,
`umgebung.beispiel`, `nginx/locations.conf` und die Server-Schritte `schritte/01–09` (mit `server-gemeinsam.sh`).
**Umbenennung 30.11.2026:** VibeVHS heißt jetzt VhsPerfekt (Repo `C:\repos\vhsperfekt`, GitHub klaus-liebler/vhsperfekt, neu ohne History;
alte History als Bundle `C:\repos\vibevhs-historie.bundle`). Auf liebler läuft bis zum Abbau noch der alte Dienst `vibevhs`; Abbau mit
`deploy/server/werkzeuge/vibevhs-abbauen.sh`, danach Erstinstallation mit dem Kit (`docs/bereitstellung.md`, Abschnitt 6) – jeweils nach Klaus' Go.
Protokolle unter `deploy/server/protokoll/` bleiben wörtlich (alte Namen).
SSH: `ssh liebler` (Benutzer srvadmin, Schlüssel `id_ed25519_liebler_iui_hs_osnabrueck`, sudo mit Passwort).
