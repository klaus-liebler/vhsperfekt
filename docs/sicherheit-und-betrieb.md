# VhsPerfekt – Sicherheit und Betrieb

> **Für Technik, Datenschutz und IT-Betrieb.** Zielbild, Anforderungen und Präsentation stehen gemeinsam für alle Systeme auf
> Basis von coreperfect:
> [Präsentation (PDF)](https://github.com/klaus-liebler/coreperfect/blob/main/docs/praesentation/sicherheit-datenschutz-betrieb/sicherheit-datenschutz-betrieb.pdf) ·
> [Zielbild](https://github.com/klaus-liebler/coreperfect/blob/main/docs/sicherheit-und-betrieb/zielbild.md) ·
> [Anforderungen WK-…](https://github.com/klaus-liebler/coreperfect/blob/main/docs/sicherheit-und-betrieb/anforderungen.md).
> Diese Seite nennt nur, was in VhsPerfekt anders ist (Systemprofil), und wie weit das Zielbild umgesetzt ist (Ist-Stand).
> OWASP-Einzelheiten: [sicherheit.md](sicherheit.md), Notfallablauf: [betrieb.md](betrieb.md), Servereinrichtung:
> [bereitstellung.md](bereitstellung.md).

## Systemprofil

| Punkt | In VhsPerfekt |
|---|---|
| Öffentliche Teile (WK-106) | Webshop, Portale für Teilnehmende und Kursleitungen, Kalender-Abos, Check-in per QR, Info-Monitore, Anmeldung |
| Typischer Identitätsdienst | Identitätsdienst der Kommune (SAML oder OIDC), Entra ID; Teilnehmende per Einmal-Link oder Konto |
| Privilegierte Rollen (WK-308) | Leitung, Verwaltungsleitung, Buchhaltung, Systemverwaltung, Prüfung |
| Vier-Augen-Schritte (WK-314) | Löschläufe, neue oder geänderte Bankverbindungen |
| Mandanten (WK-402) | eine Volkshochschule je Instanz mit eigener Datenbank ([mandanten.md](mandanten.md)) |
| Besonders schutzbedürftige Daten (WK-401, WK-403) | Bankverbindungen (IBAN), Aufenthaltsdaten bei Integrationskursen, Gesundheitsangaben für Kurse, Lichtbilder |
| Löschfristen nach (WK-409) | DSGVO, Abgabenordnung (Buchungsbelege 10 Jahre, § 147 AO), Förderrecht (Weiterbildungsgesetz NRW, Integrationskurse) |
| Freigeschaltete Fremddienste (WK-107) | keine |

## Ist-Stand

Stand: 03.12.2026, abgeglichen mit Code und Konfiguration im Repository (nicht mit einem laufenden Server).
✅ umgesetzt · ⚠️ teilweise · ❌ nicht umgesetzt. Lücken stehen als NFA-31 bis NFA-38 in der
[Spezifikation](spezifikation/anforderungen.md#sicherheit-und-betrieb-umsetzung-des-zielbilds).

### 1. Infrastruktur

| Nr. | Stand | Umsetzung / offen |
|---|---|---|
| WK-101 | ✅ | Deploy-Kit aus coreperfect, eigene Dateien in `deploy/server`: framework, self-contained, docker. |
| WK-102 | ✅ | PostgreSQL 17 im eigenen Container, Passwort zufällig je Instanz, kein veröffentlichter Port. |
| WK-103 | ✅ | Kestrel bzw. Container nur auf `127.0.0.1` (`deploy/server/systemd/app.service`, `docker/compose.yml`). |
| WK-104 | ✅ | `X-Forwarded-*` nur aus konfigurierten Proxy-Netzen; Pfad frei wählbar. |
| WK-105 | ✅ | nginx-Vorlagen und Einrichtungsskript im Kit. |
| WK-106 | ❌ | Keine Netzbeschränkung in der Anwendung (`Sicherheit:VerwaltungNetze` fehlt); nur über den Proxy möglich. → NFA-31 |
| WK-107 | ✅ | Keine Telemetrie, keine Herstellerverbindung. |

### 2. Webschutz

| Nr. | Stand | Umsetzung / offen |
|---|---|---|
| WK-201 | ✅ | HSTS außerhalb der Entwicklung (`Program.cs`). |
| WK-202 | ✅ | `CorePerfect.Sicherheit` (Webschutz, eingestellt in `Program.cs`): CSP ohne `unsafe-inline` für Skripte (Hash der Import-Map), `frame-ancestors 'none'`, nosniff, Referrer- und Permissions-Policy. |
| WK-203 | ✅ | Rate-Limit je Pfad und IP für Anmeldung, Check-in und Übersetzungslinks (`Sicherheit:RateLimitProMinute`, Standard 60). |
| WK-204 | ✅ | Anmeldebremse je IP und Kennung (`CorePerfect.Sicherheit`). |
| WK-205 | ✅ | EF Core mit Parametern, Antiforgery. |
| WK-206 | ⚠️ | Uploads mit Größenlimit, Dateisignatur nur teilweise geprüft; Formelschutz für CSV und DTD-Sperre für XML nicht gefunden. → NFA-32 |
| WK-207 | ✅ | nginx-Vorlage und Konfigurationsprüfung (`konfig-abgleich.sh` warnt bei fehlendem `server_tokens off` und TLS < 1.2). |

### 3. Anmeldung und Rechte

| Nr. | Stand | Umsetzung / offen |
|---|---|---|
| WK-301 | ✅ | ASP.NET Core Identity über den Baustein `CorePerfect.Sicherheit`; systemeigen nur `Zugang/VhsPerfektBruecke.cs`. Schema mit Passkeys. |
| WK-302 | ✅ | `Anmeldung:Verfahren` (Saml, Oidc, Passwort, Passkey), getrennte Kacheln; unbekanntes Verfahren verhindert den Start. |
| WK-303 | ✅ | Sustainsys.Saml2 (`CorePerfect.Sicherheit`), Metadaten und Zertifikat aus der Anwendung. |
| WK-304 | ✅ | OpenID Connect mit Code-Flow; Client-Geheimnis aus der Umgebung. Nicht gegen einen echten Anbieter geprüft. |
| WK-305 | ✅ | Mindestlänge 12; Zugangslinks einmalig, befristet, nur als Hash. |
| WK-306 | ✅ | Identity-Sperre nach Fehlversuchen (`Anmeldung:SperreNachFehlversuchen`, `SperreMinuten`). |
| WK-307 | ✅ | TOTP mit Wiederherstellungscodes. |
| WK-308 | ✅ | Pflicht für die privilegierten Rollen laut Systemprofil (`VhsPerfektBruecke.PflichtZumZweitenFaktor`), Einrichtung erzwungen. |
| WK-309 | ✅ | Passkeys mit Nutzerprüfung im Gerät, auffindbar. |
| WK-310 | ✅ | `Anmeldung:MfaBeiSsoVerlangen`; sonst eigener TOTP-Faktor. |
| WK-311 | ✅ | Sicherheitsstempel, Prüfung jede Minute. |
| WK-312 | ✅ | Klick-Anmeldung nur in Entwicklung, Schulungsbetrieb und Lerninstanz; das Ausrollen bricht bei eingeschalteter Testanmeldung ab. |
| WK-313 | ✅ | Rechte im Anwendungsdienst. |
| WK-314 | ✅ | Vier-Augen-Prinzip für Löschläufe und Bankverbindungen aus dem Portal (`DatenschutzDienst`, `PortalVerwaltung`). |
| WK-315 | ⚠️ | Passwortkonto mit TOTP möglich, aber kein ausgewiesenes Notfallkonto. → NFA-33 |
| WK-316 | ❌ | Kein Einrichtungscode für das erste Konto. → NFA-33 |
| WK-317 | ✅ | Zugangslinks für Teilnehmende und Kursleitungen (Portal). |

### 4. Daten

| Nr. | Stand | Umsetzung / offen |
|---|---|---|
| WK-401 | ⚠️ | Datenarten im Datenschutzkonzept beschrieben, aber keine maschinenlesbare Klassifizierung. → NFA-34 |
| WK-402 | ✅ | Eigene Datenbank je Volkshochschule. |
| WK-403 | ❌ | Keine Feldverschlüsselung; IBAN, Aufenthalts- und Gesundheitsdaten und Lichtbilder liegen im Klartext. → NFA-34 |
| WK-404 | ❌ | entfällt bis zur Feldverschlüsselung. → NFA-34 |
| WK-405 | ⚠️ | Data-Protection-Schlüssel im Schlüsselordner des Servers, nicht als systemd-Credential bzw. Docker Secret. → NFA-34 |
| WK-406 | ✅ | `pg_dump` nachts und vor jedem Update, `age`-Verschlüsselung und Kopie außer Haus per Konfiguration (Kit). |
| WK-407 | ✅ | Rücksicherungsprobe bei jeder Sicherung, Statusdatei. |
| WK-408 | ✅ | Auskunft nach Art. 15 als PDF (`AuskunftPdf`), Berichtigung über die Oberfläche und das Portal. |
| WK-409 | ✅ | Löschfristen je Datenart, nächtlicher Löschlauf mit Vier-Augen-Freigabe (`LoeschlaufJob`). |
| WK-410 | ✅ | Pseudonyme in Protokoll und Logs. |

### 5. Betrieb

| Nr. | Stand | Umsetzung / offen |
|---|---|---|
| WK-501 | ✅ | Deploy-Kit mit Prüfphase, Sicherung, Countdown und Rückweg. Kit aus coreperfect (Submodul `extern/coreperfect`), hier nur die eigenen Dateien. |
| WK-502 | ⚠️ | `--datenbankstand` vorhanden, Schema aber per `EnsureCreated` ohne EF-Migrationen. → NFA-35 |
| WK-503 | ✅ | systemd-Härtung bzw. Container ohne Root (Kit). |
| WK-504 | ✅ | SHA-256 und SBOM je Paket, Prüfung beim Ausrollen. |
| WK-505 | ⚠️ | Runtime-Updates per Timer; Abhängigkeitsprüfung nicht in der CI. → NFA-36 |
| WK-506 | ⚠️ | Serilog in Datei und Journal; kein JSON-Format. → NFA-36 |
| WK-507 | ❌ | Kein OpenTelemetry. → NFA-36 |
| WK-508 | ❌ | Kein `/metrics`. → NFA-36 |
| WK-509 | ⚠️ | Nur `/gesund` mit Datenbankprüfung; `/gesund/live`, `/bereit`, `/version` fehlen. → NFA-36 |
| WK-510 | ⚠️ | Testanmeldung und Demodaten werden beim Ausrollen geprüft; keine allgemeine Meldung von Lockerungen beim Start. → NFA-37 |

### 6. Audit

| Nr. | Stand | Umsetzung / offen |
|---|---|---|
| WK-601 | ⚠️ | Fachliche Protokolle mit Prüfsummen (Finanzen, Belege, NFA-09), aber kein getrenntes Sicherheitsprotokoll. → NFA-37 |
| WK-602 | ❌ | → NFA-37 |
| WK-603 | ❌ | Keine Rolle „Revision“. → NFA-37 |
| WK-604 | ❌ | Kein Sicherheitsbericht. → NFA-37 |
| WK-605 | ❌ | Rollen-Rechte-Matrix nicht aus dem Code erzeugt. → NFA-37 |
| WK-606 | ✅ | `deploy/server/werkzeuge/pruefer-konto.sh`. |
| WK-607 | ❌ | Kein `security.txt`. → NFA-37 |
| WK-608 | ⚠️ | Datenschutz- und Sicherheitsdokumentation vorhanden, TOM und ASVS-Checkliste fehlen. → NFA-37 |
