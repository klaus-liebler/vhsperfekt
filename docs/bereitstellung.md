# Bereitstellung und Betrieb – Handbuch für Administratorinnen und Administratoren

Dieses Dokument erklärt, **wie VhsPerfekt auf einen Linux-Server kommt, wie es dort eingerichtet ist und wie Updates ablaufen**.
Es richtet sich an alle, die das System betreiben. Die einzelnen Einrichtungsbefehle stehen im Runbook
[`deploy/server/README-server.md`](../deploy/server/README-server.md); hier steht das Gesamtbild mit den Gründen.

> **Seit 28.11.2026: gemeinsames Deploy-Kit.** VhsPerfekt rollt mit demselben Kit aus wie ProfOMat, FraktionPerfekt und SchulPerfekt
> (`deploy/server`, Beschreibung und Vertrag: [`deploy/server/README.md`](../deploy/server/README.md); abgleichen mit
> `deploy\server\kit-abgleich.ps1`). VhsPerfekt-eigen sind nur `konfiguration.env`, `umgebung.kit`, `umgebung.beispiel`,
> `nginx/locations.conf` und die **Server-Schritte 01–09** (SSH, nginx-Grundgerüst, Node-RED, mosquitto, Firewall, certbot,
> .NET-Runtime), die den ganzen Server betreffen. Die frühere Schritte 06 (Dienst) und 10 (PostgreSQL) ersetzen die Kit-Schritte
> `einrichten` und `postgresql`; Betriebsarten `framework` (Standard, gemeinsame Runtime aus Schritt 09), `self-contained` und `docker`.
> Anmeldung seit 28.11.2026: ASP.NET Core Identity (Passwort + zweiter Faktor, Passkeys, SAML/OIDC) – siehe „Zugang“ in Abschnitt 8.

Stand: 28.11.2026 · Zielsystem heute: **Testsystem** `https://liebler.iui.hs-osnabrueck.de/vhsperfekt` (Ubuntu 26.04, nginx).

---

## 1 · Überblick

```mermaid
flowchart LR
    subgraph Entwicklungsrechner [Entwicklungsrechner Windows, im VPN]
        Q[Quellcode] -->|dotnet publish linux-x64<br/>framework-abhängig| A[vhsperfekt.tar.gz]
        K[deploy/server = Kit] --> KT[vhsperfekt-kit.tar.gz]
    end
    A -->|scp| T1[/tmp/vhsperfekt.tar.gz/]
    KT -->|scp| T2[/tmp/vhsperfekt-kit/]
    subgraph Server [Server liebler]
        T2 -->|sudo ausrollen.sh| O[/opt/vhsperfekt/]
        T1 --> O
        N[nginx :443<br/>TLS + Zugangspasswort] -->|http://127.0.0.1:5080/vhsperfekt| S[vhsperfekt.service<br/>Kestrel]
        O --- S
        S --> P[(Container vhsperfekt-db<br/>PostgreSQL 17, 127.0.0.1:5441<br/>vhsperfekt, vhsperfekt_kommentare)]
        S --> D[(/var/lib/vhsperfekt<br/>dokumente, schluessel)]
        S --> B[/var/backups/vhsperfekt/]
        S --> L[/var/log/vhsperfekt/]
    end
    Browser -->|HTTPS| N
```

Kernpunkte:

- **Gebaut wird auf dem Entwicklungsrechner**, nicht auf dem Server. `deploy.ps1` erzeugt einen *framework-abhängigen* Build für
  linux-x64 – die .NET-Laufzeit liegt einmal gemeinsam für alle Apps auf dem Server (Schritt 09) und wird nachts aktualisiert;
  mit `-MitRuntime` steckt sie wie früher im Paket (self-contained).
- **Programm und Daten sind getrennt:** Das Programm liegt in `/opt/vhsperfekt` und wird bei jedem Update komplett ersetzt;
  Datenbank, Dokumente, Schlüssel, Logs und Sicherungen liegen woanders und bleiben stehen.
- **Nach außen spricht nur nginx** (443, TLS mit dem Hochschulzertifikat, vorgeschaltetes Zugangspasswort). Die Anwendung lauscht
  ausschließlich auf `127.0.0.1:5080`.
- **Jeder Eingriff mit root-Rechten ist ein Skript** im Kit (`deploy/server/schritte/`): idempotent, mit Sicherung vorher
  (`/root/vhsperfekt-sicherung/<Zeitstempel>-<Schritt>`), Prüfung danach und Rückweg.
- **Geheimnisse liegen nie im Repository**, sondern nur auf dem Server (`/etc/vhsperfekt/vhsperfekt.env`, `/etc/nginx/vhsperfekt.htpasswd`,
  `/etc/ssl/liebler/privkey.pem`).

---

## 2 · Voraussetzungen

### Auf dem Entwicklungsrechner (von dort wird ausgerollt)

| Was | Wozu |
|---|---|
| .NET-11-SDK | `dotnet publish` für linux-x64 |
| Windows PowerShell 5.1 oder PowerShell 7 | `deploy.ps1` |
| OpenSSH-Client (`ssh`, `scp`) und `tar` | Hochladen; beides ist in Windows 11 enthalten. Scheitert der Schlüsselaustausch mit OpenSSH 10 auf dem Server, das `ssh` aus Git nehmen |
| eduVPN der Hochschule | SSH (Port 22) ist nach Schritt 07 nur aus dem VPN erreichbar |
| SSH-Schlüssel `%USERPROFILE%\.ssh\id_ed25519_liebler_iui_hs_osnabrueck` (mit Passphrase) und Eintrag `Host liebler` in `.ssh\config` | Anmeldung als `srvadmin`; Passwortanmeldung ist abgeschaltet |
| sudo-Passwort von `srvadmin` | Jedes Einspielen läuft mit sudo |

### Auf dem Server

| Was | Woher |
|---|---|
| Ubuntu (getestet: 26.04.1 LTS, x86_64, 2 CPU, 3,8 GiB RAM) | vorhanden |
| Benutzer `srvadmin` mit sudo | vorhanden |
| Pakete `nginx`, `ufw`, `apache2-utils` (htpasswd), `at`, `curl`, `ca-certificates`, `openssl`, `libicuNN` | Schritt 02 |
| Docker (snap) mit Container `vhsperfekt-db` (`postgres:17`), `postgresql-client-17` (pg_dump/pg_restore) | Schritt 10 |
| Hochschulzertifikat (GEANT TCS/HARICA) mit Kette und Schlüssel | Hochschul-IT; Schritt 03 legt es nach `/etc/ssl/liebler` |
| Systemzeitzone `Europe/Berlin` | ist gesetzt (sonst zeigt VhsPerfekt UTC-Uhrzeiten, siehe Abschnitt 8) |

`libicu` ist nötig, weil .NET die deutsche Kultur (Datumsformate, Sortierung) aus ICU bezieht. **pg_dump/pg_restore 17** auf dem Host
braucht die Anwendung für die nächtliche Sicherung mit Wiederherstellungstest (als Dienstbenutzer, ohne Docker-Rechte).

---

## 3 · Einmalige Einrichtung

Reihenfolge laut Runbook: **A → 01 → 02 → 03 → 04 → 05 → 09 → Kit `einrichten` → Kit `postgresql` → erstes Ausrollen → 07 → (später) 08.**
Jeden Schritt gibt Klaus einzeln frei; während eines Schritts bleibt eine zweite SSH-Sitzung als Rettungsanker offen.
Das Kit kommt vorher mit `.\deploy\server\deploy.ps1 -NurKit` nach `/tmp/vhsperfekt-kit`, jeder Schritt startet mit
`ssh -t liebler "sudo bash /tmp/vhsperfekt-kit/schritte/<schritt>.sh"`.

| Schritt | Was eingerichtet wird | Rückweg |
|---|---|---|
| A | SSH-Schlüssel erzeugen und hinterlegen | – |
| 01 `ssh-haerten` | `/etc/ssh/sshd_config.d/10-haertung.conf`: nur Schlüssel, kein root-Login, `AllowUsers srvadmin` | `01-zurueck.sh` |
| 02 `pakete` | Pakete siehe oben; nginx bleibt noch aus | nicht nötig |
| 03 `nginx-statt-apache` | Zertifikat nach `/etc/ssl/liebler`, nginx-Grundgerüst `liebler.conf` + `liebler.d/*.conf`, Zugangspasswort (`htpasswd`, Benutzer `vhs-test`), Ablaufwarnung (`zertifikat-ablauf.timer`), Apache aus → nginx an | `03-zurueck.sh` |
| 04 `nodered-lokal` | Node-RED nur noch lokal, erreichbar unter `/nodered` | `04-zurueck.sh` |
| 05 `mosquitto-zertifikat` | MQTT (8883) nutzt ebenfalls das Hochschulzertifikat | `05-zurueck.sh` |
| Kit `einrichten` (`deploy.ps1 -Schritt einrichten`) | Dienstbenutzer, Verzeichnisse, `/etc/vhsperfekt/vhsperfekt.env`, systemd-Unit, nächtliche Sicherung mit Rücksicherungsprobe, nginx-Einbindung `liebler.d/vhsperfekt.conf` (ersetzt den früheren Schritt 06; vorhandene Unit und Dateien werden übernommen) | `deploy.ps1 -Schritt einrichten-zurueck` |
| Kit `postgresql` (`deploy.ps1 -Schritt postgresql`) | Container `vhsperfekt-db` (postgres:17, nur 127.0.0.1:5441) im Netz `vhsperfekt-netz`, Passwort, Verbindung in der Umgebungsdatei (ersetzt den früheren Schritt 10; vorhandener Container wird übernommen) | `deploy.ps1 -Schritt postgresql-zurueck` |
| Ausrollen | Programm nach `/opt/vhsperfekt` (Abschnitt 6) | `deploy.ps1 -Zurueck` |
| 07 `firewall` | ufw ergänzen: 443/80 offen, 22 nur aus dem VPN, 1880 zu; automatischer Rückweg nach 10 min, falls man sich aussperrt | `07-zurueck.sh` |
| 08 `certbot-aufraeumen` | Let's Encrypt/certbot entfernen (nach Rückfrage je Teil) | `08-zurueck.sh` |
| 09 `dotnet-runtime` | gemeinsame ASP.NET-Core-Runtime 11.0 für alle .NET-Apps, nachts aktualisiert (`dotnet-runtime-aktualisieren.timer`) | `09-zurueck.sh` |

Schritt 03 nutzt ein **gemeinsames nginx-Schema** mit anderen Anwendungen auf demselben Server: `liebler.conf` enthält TLS und
`include /etc/nginx/liebler.d/*.conf;`, jede Anwendung pflegt nur ihre eigene Datei darin. Ein erneuter Schritt 03 überschreibt
deshalb die Einträge anderer Anwendungen nicht.

---

## 4 · Was liegt wo auf dem Server

| Pfad | Besitzer, Rechte | Inhalt | Bei Update |
|---|---|---|---|
| `/opt/vhsperfekt/` | root:root, 755/644 | Programm (Binärdatei `VhsPerfekt.Web`, Laufzeit, `appsettings*.json`, `wwwroot`, `Startdaten/`) | **komplett ersetzt** |
| `/opt/vhsperfekt.vorher/` | root | vorige Programmversion | wird zur Rückweg-Kopie |
| `/opt/vhsperfekt.defekt/` | root | nach einem Rückweg: die verworfene Version (zur Analyse) | beim nächsten Rückweg überschrieben |
| Container `vhsperfekt-db`, Volume `vhsperfekt-db` | root (Docker) | PostgreSQL 17: Datenbanken `vhsperfekt` (**Hauptdatenbank**) und `vhsperfekt_kommentare` (Kommentare zu Spezifikation und Doku) | `vhsperfekt` bleibt (außer `-DbNeu`: umbenannt in `vhsperfekt_alt_<Zeit>`), Kommentare bleiben **immer** |
| `/etc/vhsperfekt/postgres.env` | root, 0600 | Passwort der Datenbank (Schritt 10) | bleibt |
| `/var/lib/vhsperfekt/vhsperfekt.db`, `kommentare.db.uebernommen` | vhsperfekt | Altdateien aus der SQLite-Zeit (bis 23.11.2026) | können nach Prüfung weg |
| `/var/lib/vhsperfekt/dokumente/` | vhsperfekt | Dokumentarchiv (Briefe, Bescheinigungen, Uploads) | bleibt |
| `/var/lib/vhsperfekt/schluessel/` | vhsperfekt | ASP.NET-Data-Protection-Schlüssel (Anmelde-Cookies, Tokens) | bleibt – **nicht löschen**, sonst sind alle abgemeldet (und ggf. geschützte Links ungültig) |
| `/var/log/vhsperfekt/vhsperfekt-JJJJMMTT.log` | vhsperfekt | Anwendungslog (Serilog), täglich neue Datei, 30 Tage | bleibt |
| `/var/backups/vhsperfekt/` | vhsperfekt | nächtliche Sicherungen `vhsperfekt-*.dump` + `.json` + `kommentare-*.dump`; vor jedem Update `vor-update-*-vhsperfekt.dump` und `…-vhsperfekt_kommentare.dump` | bleibt |
| `/etc/vhsperfekt/vhsperfekt.env` | root:vhsperfekt, 0640 | Geheimnisse und Abweichungen (Umgebungsvariablen) | bleibt |
| `/etc/systemd/system/vhsperfekt.service` | root | systemd-Unit | aus dem Kit (`-Schritt einrichten`, Konfigurationsabgleich beim Ausrollen) |
| `/etc/nginx/liebler.conf`, `/etc/nginx/liebler.d/vhsperfekt.conf` | root | Server-Grundgerüst, Pfad `/vhsperfekt` | nur in Schritt 03 |
| `/etc/nginx/snippets/vhsperfekt-proxy.conf` | root | gemeinsame Proxy-Einstellungen (WebSocket, Timeouts 1 h für Blazor) | nur in Schritt 03 |
| `/etc/nginx/snippets/vhsperfekt-ohne-passwort.conf` | root | Pfade ohne Zugangspasswort (Abschnitt 8) | nur in Schritt 03 |
| `/etc/nginx/vhsperfekt.htpasswd` | root | Zugangspasswort (Basic Auth) | bleibt |
| `/etc/ssl/liebler/fullchain.pem`, `privkey.pem` | root:ssl-cert, Schlüssel 0640 | Hochschulzertifikat für nginx und mosquitto | nur per `zertifikat-tauschen.sh` |
| `/tmp/vhsperfekt-kit/` | srvadmin | hochgeladenes Kit (Skripte, Vorlagen) | bei jedem Ausrollen neu |
| `/root/vhsperfekt-sicherung/` | root | Sicherungen der Konfiguration vor jedem Schritt | wächst, gelegentlich aufräumen |

Der Dienst `vhsperfekt.service` läuft als Systembenutzer **`vhsperfekt`** (keine Shell) mit Härtung
(`ProtectSystem=strict`, `ProtectHome`, `PrivateTmp`, `NoNewPrivileges` …). Schreiben darf er nur in `/var/lib/vhsperfekt`,
`/var/log/vhsperfekt` und `/var/backups/vhsperfekt`. Eine neue Datenablage außerhalb dieser Ordner muss deshalb auch in
`ReadWritePaths=` der Unit ergänzt werden.

---

## 5 · Konfiguration

### Woher die Anwendung ihre Einstellungen nimmt

Spätere Quellen überschreiben frühere:

1. `appsettings.json` im Programm – Grundwerte (für den Entwicklungsrechner).
2. `appsettings.<Umgebung>.json` im Programm. Die Umgebung setzt die Unit mit `ASPNETCORE_ENVIRONMENT`; auf dem Testsystem ist das
   **`Testsystem`** → `appsettings.Testsystem.json`.
3. `Environment=`-Zeilen in `/etc/systemd/system/vhsperfekt.service` – Pfade, Proxy, Port.
4. `/etc/vhsperfekt/vhsperfekt.env` (`EnvironmentFile=`) – Geheimnisse und örtliche Abweichungen; überschreibt Punkt 3.

Umgebungsvariablen schreiben Abschnitte mit doppeltem Unterstrich: `Sicherung:Behalten` → `Sicherung__Behalten=14`.
Nach jeder Änderung an Unit oder `vhsperfekt.env`: `sudo systemctl daemon-reload` (nur bei der Unit) und `sudo systemctl restart vhsperfekt`.

`appsettings.Development.json` wird beim Bauen entfernt und kommt nie auf den Server. `deploy/server/appsettings.Production.json.vorlage`
ist **nur eine Vorlage** für den späteren Echtbetrieb und wird von `deploy.ps1` nicht ausgerollt.

### Einstellungen, die auf dem Server gesetzt sind oder gesetzt werden können

| Schlüssel | Testsystem | Wo gesetzt | Bedeutung |
|---|---|---|---|
| `ASPNETCORE_ENVIRONMENT` | `Testsystem` | Unit | wählt `appsettings.Testsystem.json` |
| `ASPNETCORE_URLS` | `http://127.0.0.1:5080` | Unit | nur lokal; nginx leitet weiter |
| `ConnectionStrings__VhsPerfekt` | `Host=127.0.0.1;Port=5441;Database=vhsperfekt;Username=vhsperfekt;Password=…` | `vhsperfekt.env` (**Geheimnis**, Schritt 10) | Hauptdatenbank |
| `ConnectionStrings__Kommentare` | (leer → Datenbank `vhsperfekt_kommentare` auf demselben Server) | – | Kommentar-Datenbank |
| `Kommentare__Altdatei` | `/var/lib/vhsperfekt/kommentare.db` | Unit | alte Kommentare beim ersten Start einmal übernehmen |
| `Sicherung__PgBin` | `/usr/lib/postgresql/17/bin` | Unit | pg_dump/pg_restore für Sicherung und Wiederherstellungstest |
| `Speicher__Dokumente` | `/var/lib/vhsperfekt/dokumente` | Unit | Dokumentarchiv |
| `Speicher__Schluessel` | `/var/lib/vhsperfekt/schluessel` | Unit | Data-Protection-Schlüssel |
| `Speicher__Logs` | `/var/log/vhsperfekt` | Unit | Logdateien |
| `Sicherung__Ordner` | `/var/backups/vhsperfekt` | Unit | Ziel der nächtlichen Sicherung |
| `Sicherung__Aktiv` / `__Zeitplan` / `__Behalten` | `true` / `0 30 1 * * ?` (01:30) / `14` | Standard | Sicherungsjob (Quartz-Cron) |
| `ReverseProxy__Aktiv`, `ReverseProxy__Host` | `true`, `liebler.iui.hs-osnabrueck.de` | Unit | `X-Forwarded-*` von nginx übernehmen, nur für diesen Hostnamen |
| `PathBase` | `/vhsperfekt` | appsettings.Testsystem | Anwendung läuft unter einem Unterpfad |
| `OeffentlicheAdresse` | `https://liebler.iui.hs-osnabrueck.de/vhsperfekt/` | appsettings.Testsystem | Basis für Links in Mails, QR-Codes, Kalender-Abos |
| `Testsystem__Aktiv` | `true` | appsettings.Testsystem | Banner „Testsystem“ |
| `Abnahmemodus__Aktiv` | `true` | appsettings.Testsystem | Abnahme-/Schulungsmodus |
| `Demodaten__Anlegen`, `Demodaten__Massendaten` | `true`, `3000` | appsettings.Testsystem / `vhsperfekt.env` | fiktive Demodaten und 3000 Massenpersonen; `0` = nur benannte Demopersonen |
| `Anmeldung__Zugangscode` | leer | `vhsperfekt.env` (**Geheimnis**) | zusätzlicher Code auf der Testanmeldeseite (zweite Hürde hinter dem nginx-Passwort) |
| `Anmeldung__ZugangscodeErforderlich` | `false` | – | `true`: ohne gesetzten Code ist keine Anmeldung möglich |
| `Shop__ErlaubteOrigins__0` … | leer | `vhsperfekt.env` | Websites, die die Shop-API per CORS aufrufen dürfen (z. B. `https://www.vhs-egs.de`) |
| `Zeitzone` | (leer → Systemzeitzone `Europe/Berlin`) | optional `vhsperfekt.env` | Anzeige- und Eingabezeitzone |
| `Startdaten__Datei` | (leer → `Startdaten/testbenutzer-vhs-egs.json` im Programm) | – | Briefkopf, Fachbereiche, Benutzerkonten der vhs EGS |

**Geheimnisse** (Datenbankpasswort, Zugangscode, später SMTP-Passwort …) gehören ausschließlich in
`/etc/vhsperfekt/vhsperfekt.env` (root:vhsperfekt, 0640). Die Datei legt `deploy.ps1 -Schritt einrichten` aus `umgebung.beispiel` an, falls sie fehlt; danach
wird sie nie wieder überschrieben.

### Was das Testsystem bewusst anders macht als ein Echtbetrieb

- **Testanmeldung (Mock)** mit Rollenwahl statt echter Anmeldung – geschützt durch das nginx-Zugangspasswort.
- **Mails gehen nur in den Postausgang** der Anwendung, es wird nichts verschickt; Übersetzer, Virenprüfung, Geokodierer und BAMF
  sind Mocks.
- **Demodaten** werden angelegt und sind relativ zum Tagesdatum.

---

## 6 · Ausrollen und Updates

Ein Update ist dasselbe wie das erste Ausrollen. Auf dem Entwicklungsrechner, im Repository-Ordner, im VPN:

```powershell
.\deploy\server\deploy.ps1
```

### Was dabei passiert

Ablauf, Prüfungen und Rückweg beschreibt das Kit ausführlich ([`deploy/server/README.md`](../deploy/server/README.md)). Kurz:

1. **Entwicklungsrechner:** Tests, `dotnet publish` für linux-x64 (framework-abhängig; `-Modus self-contained` bzw. `-Modus docker`),
   Paket mit Prüfsumme, Kit nach `/tmp/vhsperfekt-kit`, Paket nach `/tmp`.
2. **Prüfphase auf dem Server (ändert nichts):** Konfigurationsabgleich (Unit, Umgebung, nginx – Abweichungen werden gezeigt, verbotene
   Schalter wie `Anmeldung__TestanmeldungErlaubt=true` brechen ab), Port, Platz, Prüfsumme, und der **Prüflauf der neuen Version**
   (`VhsPerfekt.Web --datenbankstand` als Dienstbenutzer mit der Umgebung des Dienstes): je Datenbank *Aktuell*, *Neu*, *Migrierbar*,
   *Neuaufbau* (Schema geändert, keine Migration → nur mit `-DbNeu`) oder *Geschuetzt* (Kommentar-Datenbank passt nicht → per Skript
   anpassen, nie neu aufbauen).
3. **Sicherung** aller Datenbanken (pg_dump mit Rücksicherungsprobe) und der Ordner `schluessel`, `dokumente`.
4. **Umschalten:** alte Version anhalten, mit `-DbNeu` die Datenbank `vhsperfekt` → `vhsperfekt_alt_<Zeit>` (nie gelöscht), neue Version an
   ihre Stelle, starten.
5. **Beobachten:** `/gesund` bis zur `WARTEZEIT` (300 s), Prozess und Log im Blick; bekannte Fehlermeldungen werden gedeutet. Scheitert
   der Start, geht das Kit automatisch zurück (Programm, Konfiguration und mit `-DbNeu` auch die Datenbank).

Ausfallzeit: vom Stoppen bis zur ersten Antwort, normalerweise wenige Sekunden. Offene Blazor-Sitzungen verbinden sich danach neu;
angemeldet bleiben alle, weil die Schlüssel in `/var/lib/vhsperfekt/schluessel` erhalten bleiben. Ungespeicherte Eingaben in gerade
offenen Formularen gehen verloren – Updates deshalb nicht mitten in der Arbeitszeit einspielen bzw. vorher ankündigen.

### Optionen

| Aufruf | Wirkung |
|---|---|
| `deploy.ps1` | testen, bauen, hochladen, einspielen (Normalfall) |
| `deploy.ps1 -Pruefen` | Trockenlauf: bauen, hochladen, auf dem Server alles prüfen – ändert nichts |
| `deploy.ps1 -DbNeu` | Datenbank vorher beiseitelegen; die Anwendung baut sie aus Start- und Demodaten neu auf (große rote Warnung, „ja“ eintippen). **Alle auf dem Server erfassten Daten sind danach nicht mehr in der Anwendung** |
| `deploy.ps1 -Zurueck` | letzten Lauf zurücknehmen (Programm, Konfiguration, Datenbanken) |
| `deploy.ps1 -Neustart` | nach Änderungen an `/etc/vhsperfekt/vhsperfekt.env` |
| `deploy.ps1 -Modus docker` | als Container statt als Dienst |
| `deploy.ps1 -NurKit` / `-NurBauen` / `-OhneTests` | nur Kit hochladen / nur bauen / Tests überspringen |
| `deploy.ps1 -Schritt <name>` | einen Schritt aus `schritte/` ausführen (Kit-Schritte und die Server-Schritte 01–09) |

### Neuinstallation nach der Umbenennung (einmalig auf liebler)

Bis 30.11.2026 hieß das System VibeVHS und lief auf liebler als Dienst `vibevhs` unter `/vibevhs` (noch ohne das gemeinsame Kit).
VhsPerfekt wird nicht umgezogen, sondern neu ausgerollt (nur Testdaten). Zuerst das alte System restlos entfernen; das Skript zeigt den
Bestand, bietet eine Sicherung an (Datenbank-Dump und Ordner als tar unter `/root`) und löscht erst nach Eingabe von `LOESCHEN`:

```powershell
scp deploy/server/werkzeuge/vibevhs-abbauen.sh liebler:/tmp/
ssh -t liebler "sudo bash /tmp/vibevhs-abbauen.sh"
```

Es entfernt Dienst und Sicherungs-Timer, Container `vibevhs-db` samt Volume, Netz und Abbildern, `/opt/vibevhs*`, `/var/lib|log|backups/vibevhs`,
`/etc/vibevhs`, die nginx-Einträge (auch direkt in `liebler.conf`, transaktional mit `nginx -t`), `/etc/nginx/vibevhs.htpasswd`,
Hilfsskripte und den Dienstbenutzer. Gemeinsames bleibt (nginx-Grundgerüst, .NET-Runtime, Docker, pg_dump, Node-RED, Zertifikat, Firewall);
die Runtime-Aktualisierung startet künftig `vhsperfekt` neu, und die Rückwege der Server-Schritte ziehen nach `/root/vhsperfekt-sicherung` um.

Danach VhsPerfekt wie jede Erstinstallation (Port 5080 und Datenbank-Port 5441 sind dann wieder frei):

```powershell
ssh -t liebler "sudo htpasswd -c -B /etc/nginx/vhsperfekt.htpasswd vhs-test && sudo chown root:www-data /etc/nginx/vhsperfekt.htpasswd && sudo chmod 640 /etc/nginx/vhsperfekt.htpasswd"
.\deploy\server\deploy.ps1 -Schritt einrichten    # Benutzer, Verzeichnisse, Unit, Sicherung, nginx (liebler.d/vhsperfekt.conf)
.\deploy\server\deploy.ps1 -Schritt postgresql    # Container vhsperfekt-db (127.0.0.1:5441) und Verbindung
.\deploy\server\deploy.ps1 -Pruefen               # Trockenlauf
.\deploy\server\deploy.ps1                        # ausrollen
```

Dann ersten Zugang erzeugen (Abschnitt 8, „Zugang“). Die alte Adresse `/vibevhs/` antwortet danach mit 404.

## 7 · Was mit der Datenbank beim Update passiert

### Heute: Entwicklungsphase ohne Migrationen

VhsPerfekt nutzt zurzeit **keine EF-Core-Migrationen**. Beim Start gilt:

- **Keine Datenbank vorhanden** → die Anwendung legt sie aus dem aktuellen Modell an (`EnsureCreated`), erzeugt die lesbaren Sichten
  `v_…` und schreibt eine **Schemaversion** (Prüfsumme über Tabellen, Indizes und Sichten) in die Tabelle `Schemainfo`. Danach
  Startdaten (Benutzer, Briefkopf, Fachbereiche), Grundeinstellungen und – im Testsystem – Demodaten. Dauer mit 3000 Massenpersonen:
  rund 1,5 Minuten.
- **Datenbank vorhanden, Schemaversion passt** → die Daten bleiben vollständig erhalten. Start- und Demodaten werden nur ergänzt,
  soweit sie fehlen (idempotent).
- **Datenbank vorhanden, Schemaversion passt nicht** (das Modell hat sich geändert) → Start bricht mit Exit-Code 2 ab:
  „Datenbankschema veraltet (…: Version …, erwartet …)“. Das Ausrollskript erkennt das, kehrt zur vorigen Version zurück (die zur
  Datenbank passt) und empfiehlt `-DbNeu`.

Daraus folgt:

| Update | Was mit den Daten passiert |
|---|---|
| ohne Modelländerung, `deploy.ps1` | bleiben erhalten |
| mit Modelländerung, `deploy.ps1` | Update wird abgewiesen, alte Version läuft weiter, Daten unverändert |
| mit Modelländerung, `deploy.ps1 -DbNeu` | Datenbank wird **neu aus Start- und Demodaten** aufgebaut; die alte Datenbank liegt als `vhsperfekt_alt_<Zeit>` und in `vor-update-*.dump`, ist aber **nicht mehr in der Anwendung** |

Ob ein Stand das Schema ändert, sieht man vor dem Ausrollen am einfachsten an Änderungen in `docs/datenmodell.md` (wird automatisch aus
dem Modell erzeugt, ein Test schlägt bei veralteter Doku fehl) oder am Commit. Im Zweifel einfach `deploy.ps1` ohne `-DbNeu` – der
Rückweg ist automatisch.

**Ausnahme Kommentar-Datenbank `vhsperfekt_kommentare`:** Sie wird von `-DbNeu` **nie** angefasst. Sie hat eine eigene Schemaversion
(Tabelle `Schemainfo`); passt sie nicht, bricht der Start ebenfalls ab – dann muss sie per Skript angepasst werden,
sie wird nicht neu angelegt.

### Was mit `-DbNeu` verloren geht und was nicht

- Verloren (in der Anwendung): alles, was auf dem Testsystem erfasst wurde – Personen, Kurse, Anmeldungen, Rechnungen, Protokoll,
  Aufgaben, Postausgang, geänderte Einstellungen (z. B. Logo, Website, Benutzer aus Einstellungen → Benutzer).
- Erhalten: Kommentare (`vhsperfekt_kommentare`), Dokumentarchiv-Dateien in `dokumente/` (verwaist, ohne Verweis aus der neuen Datenbank),
  Anmelde-Schlüssel, Logs, alle Sicherungen.
- Die alte Datenbank bleibt lesbar (`docker exec -it vhsperfekt-db psql -U vhsperfekt -d vhsperfekt_alt_<Zeit>`, am besten über die Sichten `v_…`),
  lässt sich aber nicht mit der neuen Version weiterverwenden. Gelegentlich löschen (`DROP DATABASE "vhsperfekt_alt_…"`).

### Später: Echtbetrieb

**Vor dem ersten Produktivbetrieb werden wieder EF-Migrationen eingeführt** (Anfangsmigration aus dem dann aktuellen Modell, Sichten
und Collation-Index per SQL in der Migration). Ab dann gilt: Die Anwendung bringt die Datenbank beim Start selbst auf den neuen
Stand, Daten bleiben erhalten, `-DbNeu` ist für den Echtbetrieb tabu. Die Sicherung `vor-update-*.dump` bleibt der Rückweg, falls eine
Migration fehlschlägt (Version **und** Datenbank zurück). Siehe `docs/betrieb.md`.

---

## 8 · Was man im Betrieb wissen muss

### Dienst und Zustand

```bash
systemctl status vhsperfekt                     # läuft? seit wann? Neustarts?
sudo systemctl restart vhsperfekt               # Neustart (z. B. nach Änderung an vhsperfekt.env)
curl -s http://127.0.0.1:5080/vhsperfekt/gesund # „ok“ = Anwendung läuft und Datenbank erreichbar
journalctl -u vhsperfekt -f                     # Konsolenausgabe live
less /var/log/vhsperfekt/vhsperfekt-$(date +%Y%m%d).log
sudo tail -f /var/log/nginx/access.log /var/log/nginx/error.log
```

Die Seite **Betrieb** in der Anwendung (Rolle Systemverwaltung) zeigt Sicherungen, Wiederherstellungstests und Hintergrundjobs.
Logs und Protokoll enthalten **keine Personendaten** (Pseudonyme) – so bleibt es auch bei eigenen Erweiterungen.

### Typische Störungen

| Erscheinung | Ursache | Abhilfe |
|---|---|---|
| **502 Bad Gateway** | Anwendung läuft nicht (oft Startschleife: `systemctl status` zeigt „activating … restart counter“) | `journalctl -u vhsperfekt -n 50`; bei „Datenbankschema veraltet“ siehe Abschnitt 7 (Vorfall: `deploy/server/protokoll/2026-11-17-diagnose-502.md`) |
| Ausrollen bricht ab, weil Dienst, Verzeichnisse oder Unit fehlen | Dienst noch nicht eingerichtet | `deploy.ps1 -Schritt einrichten` |
| Uhrzeiten um 1–2 Stunden verschoben | Zeitzone UTC | `timedatectl` prüfen oder `Zeitzone=Europe/Berlin` in `vhsperfekt.env` |
| Alle Nutzer nach Neustart abgemeldet | `schluessel/` gelöscht oder ersetzt | Ordner aus Sicherung zurück, sonst hinnehmen |
| Seite lädt ohne Gestaltung / fragt beim Kalender-Abo nach Passwort | Pfad fehlt in `vhsperfekt-ohne-passwort.conf` | siehe „Zugang“ |
| `ssh liebler` hängt | nicht im VPN (Port 22 nur aus dem VPN) | eduVPN verbinden |

### Datensicherung und Wiederherstellung

- **Täglich 01:30** sichert die Anwendung beide Datenbanken mit `pg_dump` nach `/var/backups/vhsperfekt` (`vhsperfekt-<Zeit>.dump`, `.json` mit
  SHA-256, `kommentare-<Zeit>.dump`) und **testet die Wiederherstellung** sofort (Prüfsumme, Zurückspielen in eine Wegwerf-Datenbank, Schemaversion,
  Zeilenzahlen). Es bleiben die letzten 14.
- **Vor jedem Update** zusätzlich `vor-update-*.dump` – diese räumt **niemand automatisch auf**, ebenso wenig beiseitegelegte
  Datenbanken `vhsperfekt_alt_…` und `/root/vhsperfekt-sicherung/`. Plattenplatz gelegentlich prüfen (`df -h /var`, `du -sh /var/backups/vhsperfekt`,
  `docker system df -v`).
- Der Sicherungsordner liegt **auf demselben Datenträger**. Für echten Schutz braucht es eine Kopie außerhalb: Dateisicherung des
  Rechenzentrums für `/var/backups/vhsperfekt` (und `/var/lib/vhsperfekt/dokumente`, `/var/lib/vhsperfekt/schluessel`, `/etc/vhsperfekt`) oder
  WAL-Archivierung von PostgreSQL (z. B. pgBackRest, heute nicht eingerichtet).
- **Rücksicherung:**

  ```bash
  sudo systemctl stop vhsperfekt
  docker exec vhsperfekt-db psql -U vhsperfekt -d postgres -c "ALTER DATABASE vhsperfekt RENAME TO vhsperfekt_vor_ruecksicherung_$(date +%Y%m%d_%H%M%S)"
  docker exec vhsperfekt-db createdb -U vhsperfekt vhsperfekt
  sudo cat /var/backups/vhsperfekt/vhsperfekt-<Zeit>.dump | docker exec -i vhsperfekt-db pg_restore -U vhsperfekt -d vhsperfekt --no-owner
  sudo systemctl start vhsperfekt && curl -s http://127.0.0.1:5080/vhsperfekt/gesund
  ```

  Vorher die SHA-256 mit der `.json` vergleichen (`sha256sum`). Eine Sicherung mit anderer Schemaversion startet nur mit der dazu
  passenden Programmversion. Danach im Protokoll festhalten, welcher Zeitraum verloren ist, und den Postausgang prüfen.

### Zugang

- **Zugangspasswort** (vor der Anwendung, Benutzer `vhs-test`): ändern bzw. weitere Benutzer anlegen mit
  `sudo htpasswd /etc/nginx/vhsperfekt.htpasswd <benutzer>`; wirkt sofort.
- **Pfade ohne Zugangspasswort** stehen im Repository in `deploy/server/nginx/locations.conf` (auf dem Server
  `/etc/nginx/snippets/vhsperfekt-locations.conf`, eingespielt vom Konfigurationsabgleich beim Ausrollen). Frei sind heute
  `/gesund`, Kalender-Abos, Check-in, Kurs-QR, Info-Monitore sowie statische Dateien. Shop-API, Brief-/Übersetzungslinks und
  Portale sind vorbereitet, aber auskommentiert – erst freigeben, wenn echte Außenstehende sie brauchen.
- **Anmeldung in der Anwendung** (seit 28.11.2026): ASP.NET Core Identity – Passwort + zweiter Faktor (Pflicht für Leitung,
  Verwaltungsleitung, Buchhaltung, Systemverwaltung, Prüfung), Passkeys, SAML/OIDC per Umgebungsdatei (`umgebung.beispiel`).
  Kursleitungen und Teilnehmende melden sich in den Portalen weiter per Einmal-Link aus der Mail an (Sitzung nur mit Portalrolle).
  Die Klick-Anmeldung mit Demokonten gibt es nur im Schulungsbetrieb und in einer Lerninstanz (`Instanz__Art=Lernen`).
- **Erster Zugang:** Link zum Passwort-Setzen für eine Kennung mit Rolle Systemverwaltung (gilt einmal, einige Tage), danach den
  zweiten Faktor einrichten; weitere Zugänge unter **Zugänge** (Kopfzeile, nur Systemverwaltung):

  ```bash
  sudo -u vhsperfekt bash -c 'set -a; . /etc/vhsperfekt/vhsperfekt.env; cd /opt/vhsperfekt; ASPNETCORE_ENVIRONMENT=Testsystem PathBase=/vhsperfekt \
    OeffentlicheAdresse=https://liebler.iui.hs-osnabrueck.de/vhsperfekt/ Speicher__Schluessel=/var/lib/vhsperfekt/schluessel ./VhsPerfekt.Web --zugangslink <kennung>'
  ```
- **Anwendungskonten** (Rollen, Fachbereiche) kommen aus den Startdaten bzw. Einstellungen → Benutzer.

### Zertifikat

Das Hochschulzertifikat (GEANT TCS/HARICA, heute gültig bis **07.02.2027**) wird **jährlich von Hand** getauscht – Ablauf im Runbook
(„Zertifikat tauschen“, Werkzeug `zertifikat-tauschen.sh` mit Prüfung und Rückweg). Der Timer `zertifikat-ablauf.timer` warnt ab
30 Tagen vor Ablauf, aber **nur im Journal** (`journalctl -t zertifikat-ablauf`), solange auf dem Server kein Mailversand eingerichtet
ist. Kurzprüfung: `zertifikat-ablauf --kurz`. Empfehlung: zusätzlich einen Check im vorhandenen Nagios-Monitoring.

### Sicherheitsupdates

- **Betriebssystem:** `unattended-upgrades` ist auf dem Server aktiv (Sicherheitsupdates von Ubuntu, inkl. nginx, OpenSSL, ICU).
- **.NET-Laufzeit:** gemeinsam für alle Apps auf dem Server (Schritt 09); `dotnet-runtime-aktualisieren.timer` spielt Patches nachts
  ein und startet die Dienste nur bei neuer Version neu – kein neues Ausrollen nötig. Nur Pakete mit `-MitRuntime` (self-contained)
  bleiben auf dem Stand ihres Builds.
- NuGet-Pakete der Anwendung ebenso: Update im Repository, Tests, ausrollen.

### Firewall und Netz

ufw: 443 und 80 (nur Umleitung) für alle, 22 nur aus dem eduVPN, 1880 (Node-RED) zu, 8883/8181/5666 wie bisher. Docker (snap)
veröffentlicht Ports an ufw vorbei. Davor filtert zusätzlich die Hochschul-Firewall.

### Spielregeln für Eingriffe

- Änderungen am Server nur nach Freigabe und **jeden ssh-Befehl vorher** in `deploy/server/protokoll/<datum>-<anlass>.md`
  eintragen (Befehl wörtlich, gekürzte Ausgabe, Geheimnisse geschwärzt).
- Bei Eingriffen an SSH, Firewall oder nginx immer eine **zweite SSH-Sitzung offen** lassen.
- Lieber die Skripte erneut laufen lassen (idempotent, mit Sicherung) als Konfigurationsdateien von Hand zu ändern; wer doch von
  Hand ändert, trägt die Änderung auch in die Vorlage im Kit ein – sonst überschreibt der nächste Schritt sie.

---

## 9 · Vor einem Echtbetrieb noch offen

| Punkt | Heute | Für den Echtbetrieb |
|---|---|---|
| Datenbank-Updates | ohne Migrationen, `-DbNeu` bei Modelländerung | EF-Migrationen, Daten bleiben bei jedem Update |
| Umgebung | `Testsystem` | `Production` mit `appsettings.Production.json` (Vorlage im Kit), keine Demodaten, kein Banner |
| Anmeldung | Testanmeldung (Mock) hinter Zugangspasswort | echte Anmeldung (Verfahren offen) |
| Mail, Übersetzer, Virenprüfung, BAMF | Mocks / Postausgang | echte Anbindungen, Zugangsdaten in `vhsperfekt.env` |
| Sicherung | täglich, gleicher Datenträger | zusätzlich außerhalb (Rechenzentrum, WAL-Archivierung) |
| Zertifikat | Hand-Tausch, Warnung nur im Journal | Mail-Relay oder Monitoring-Check; ggf. ACME mit EAB bei HARICA |
| HSTS | aus | in `liebler.conf` einschalten |

Weiterführend: [`docs/betrieb.md`](betrieb.md) (Sicherung, Zeitzone, Schema), [`docs/sicherheit.md`](sicherheit.md),
[`deploy/server/README-server.md`](../deploy/server/README-server.md) (Runbook mit allen Befehlen).
