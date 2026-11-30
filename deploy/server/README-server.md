# Bereitstellung auf liebler.iui.hs-osnabrueck.de

Runbook für den Server liebler: **nginx als Reverse Proxy** mit dem Hochschulzertifikat (GEANT/HARICA), **Node-RED unter `/nodered`**
und **VhsPerfekt unter `/vhsperfekt`** (dazu FraktionPerfekt, ProfOMat, SchulPerfekt und Podium mit ihren eigenen Kits).
Alle Befehle laufen in Windows-PowerShell auf dem Entwicklungsrechner, **im VPN**, im Ordner `C:\repos\vhsperfekt`.
**Jeden Schritt am Server startet Klaus selbst** (bzw. gibt ihn frei).

## Jetzt: VhsPerfekt neu ausrollen (Stand 30.11.2026)

Der Server ist fertig ausgestattet (nginx mit Hochschulzertifikat, Node-RED unter `/nodered`, .NET-Runtime, Docker, pg_dump 17 –
Abschnitt 2 ist erledigt), SSH-Zugang per `ssh liebler` steht. Auf liebler läuft noch das alte **VibeVHS** (Dienst `vibevhs` unter
`/vibevhs`, aus der Zeit vor dem Kit). VhsPerfekt wird nicht umgezogen, sondern frisch installiert (nur Testdaten). In dieser Reihenfolge,
im VPN, im Ordner `C:\repos\vhsperfekt`:

1. **Altes VibeVHS restlos entfernen.** Das Skript zeigt erst den Bestand, bietet eine Sicherung an (Datenbank-Dump und Ordner als
   tar unter `/root`) und löscht erst nach Eingabe von `LOESCHEN`:
   ```powershell
   scp deploy/server/werkzeuge/vibevhs-abbauen.sh liebler:/tmp/
   ssh -t liebler "sudo bash /tmp/vibevhs-abbauen.sh"
   ```
2. **Zugangspasswort für `/vhsperfekt` anlegen** (Benutzer `vhs-test`; das alte `vibevhs.htpasswd` ist mit Schritt 1 weg):
   ```powershell
   ssh -t liebler "sudo htpasswd -c -B /etc/nginx/vhsperfekt.htpasswd vhs-test && sudo chown root:www-data /etc/nginx/vhsperfekt.htpasswd && sudo chmod 640 /etc/nginx/vhsperfekt.htpasswd"
   ```
3. **Dienst einrichten** (Benutzer, Verzeichnisse, Unit, nächtliche Sicherung, nginx-Eintrag `liebler.d/vhsperfekt.conf`):
   ```powershell
   .\deploy\server\deploy.ps1 -Schritt einrichten
   ```
4. **Datenbank einrichten** (Container `vhsperfekt-db`, 127.0.0.1:5441, Passwort und Verbindung):
   ```powershell
   .\deploy\server\deploy.ps1 -Schritt postgresql
   ```
5. **Trockenlauf**, dann **ausrollen** (lokale Test-Datenbank vorher starten: `docker compose -f deploy/docker-compose.yml up -d db`):
   ```powershell
   .\deploy\server\deploy.ps1 -Pruefen
   .\deploy\server\deploy.ps1
   ```
6. **Schalter setzen** (optional, z. B. `Instanz__Art=Lernen` für Klick-Anmeldung) in `/etc/vhsperfekt/vhsperfekt.env`, dann
   `.\deploy\server\deploy.ps1 -Neustart`.
7. **Ersten Zugang erzeugen** (Link zum Passwort-Setzen für eine Kennung mit Rolle Systemverwaltung):
   ```powershell
   ssh -t liebler "sudo -u vhsperfekt bash -c 'set -a; . /etc/vhsperfekt/vhsperfekt.env; cd /opt/vhsperfekt; ASPNETCORE_ENVIRONMENT=Testsystem PathBase=/vhsperfekt OeffentlicheAdresse=https://liebler.iui.hs-osnabrueck.de/vhsperfekt/ Speicher__Schluessel=/var/lib/vhsperfekt/schluessel ./VhsPerfekt.Web --zugangslink <kennung>'"
   ```

**Prüfen:** `https://liebler.iui.hs-osnabrueck.de/vhsperfekt/` fragt das Zugangspasswort ab und zeigt dann die Anmeldung;
`/vibevhs/` antwortet mit 404. Danach gilt für jedes Update nur noch Abschnitt 4.

## Was wann zu tun ist (allgemein)

| Wie oft | Was | Abschnitt |
|---|---|---|
| **einmal je Entwicklungsrechner** | SSH-Schlüssel anlegen, auf den Server bringen, Kurzname `liebler` | [1](#1--einmal-je-entwicklungsrechner-ssh-zugang) |
| **einmal je Server** – auf liebler im November 2026 erledigt | Grundausstattung: SSH härten, Pakete, nginx, Node-RED, mosquitto, .NET-Runtime, Firewall (Schritte 01–09) | [2](#2--einmal-je-server-grundausstattung-schritte-0109) |
| **einmal je Anwendung** | VhsPerfekt einrichten: Dienst, Datenbank, nginx-Eintrag | [3](#3--einmal-je-anwendung-vhsperfekt-einrichten) |
| **bei jedem Update** | `.\deploy\server\deploy.ps1` | [4](#4--bei-jedem-update-ausrollen) |
| **jährlich** | Hochschulzertifikat tauschen | [5](#5--jährlich-zertifikat-tauschen) |

**Das Kit hochladen muss man nie eigens.** `deploy.ps1` packt bei jedem Aufruf – Ausrollen wie `-Schritt` – den Ordner `deploy\server`
frisch nach `/tmp/vhsperfekt-kit` auf den Server und startet dort das passende Skript mit sudo (fragt nach dem Passwort von `srvadmin`).
Nur wer ein Skript **von Hand per ssh** startet (z. B. weil es Umgebungsvariablen braucht, wie Schritt 07), lädt vorher mit
`.\deploy\server\deploy.ps1 -NurKit` hoch.

---

## Server im Überblick

| | |
|---|---|
| Server | Ubuntu 26.04.1 LTS, x86_64 · Benutzer `srvadmin` (sudo mit Passwort) |
| Adressen | 131.173.241.60 · 2001:638:513:f10::83ad:f13c (IPv6 – nginx und ufw gelten für beide) |
| Vorher (16.11.2026) | Apache 2.4.66 auf 80/443 (statisch `/var/www/html`: `index.html`, `rgb/`, `simplesorter/`), Node-RED auf 1880 (HTTPS), OpenSSH 10.2 |
| Zertifikat | nur das Hochschulzertifikat in `/etc/ssl/liebler` für nginx und mosquitto, kein Let's Encrypt (vorher GEANT bis 07.02.2027 im Let's-Encrypt-Pfad, certbot lief ungenutzt mit) |
| Weitere Dienste | mosquitto (8883 TLS), influxdb3 (8181), nagios-nrpe (5666), Docker als snap (9443, 8000) – bleiben erreichbar |
| Firewall | ufw war schon **aktiv** (Standard DROP) – Schritt 07 ergänzt nur, nichts wird zurückgesetzt |
| Ziel | 443 nginx (+80 nur Umleitung) · 22 nur aus dem VPN · 1880 zu · 8883/8181/5666/9443/8000 wie bisher |

Bestandsaufnahme (nur lesend, alle Befehle wörtlich): [`protokoll/2026-11-16-erkundung.md`](protokoll/2026-11-16-erkundung.md).

---

## 1 · Einmal je Entwicklungsrechner: SSH-Zugang

Nur nötig auf einem neuen Rechner (oder mit neuem Schlüssel). Ohne sudo.

```powershell
ssh-keygen -t ed25519 -C "klaus@protzklotz" -f $env:USERPROFILE\.ssh\id_ed25519_liebler_iui_hs_osnabrueck      # Passphrase setzen
type $env:USERPROFILE\.ssh\id_ed25519_liebler_iui_hs_osnabrueck.pub | ssh srvadmin@liebler.iui.hs-osnabrueck.de "mkdir -p ~/.ssh && chmod 700 ~/.ssh && cat >> ~/.ssh/authorized_keys && chmod 600 ~/.ssh/authorized_keys"
```

Die zweite Zeile braucht noch das Server-Passwort – nach Schritt 01 geht das nicht mehr; ein weiterer Schlüssel kommt dann über eine
bestehende Anmeldung in `~/.ssh/authorized_keys`.

Kurzname in `%USERPROFILE%\.ssh\config` (dann reicht `ssh liebler`):

```
Host liebler
    HostName liebler.iui.hs-osnabrueck.de
    User srvadmin
    IdentityFile ~/.ssh/id_ed25519_liebler_iui_hs_osnabrueck
```

Host-Schlüssel des Servers (bei der ersten Verbindung vergleichen):

```
ED25519 SHA256:ToSJngSfrZMY5dHJPFAAcIIa91NQG3PZu7vznb/XB40
ECDSA   SHA256:Es80ZFNAUByLJLQ3McI9vbLR6loVR9aaMWktcjoPEvQ
RSA     SHA256:EkK0c7hZFTd/bvy/LcZgrAJkIDSQnMzTGvuGS1rVHCo
```

**Prüfen:** `ssh liebler` fragt nur nach der Passphrase, nicht nach dem Server-Passwort.
Scheitert die Windows-Anmeldung am Schlüsselaustausch (OpenSSH 10 auf dem Server), das `ssh` aus Git verwenden
(`C:\Program Files\Git\usr\bin\ssh.exe`) oder Windows-OpenSSH aktualisieren.

---

## 2 · Einmal je Server: Grundausstattung (Schritte 01–09)

**Auf liebler im November 2026 erledigt** – dieser Abschnitt ist zum Nachlesen und für einen neuen Server. Gilt für den ganzen
Server, nicht nur für VhsPerfekt; die Skripte liegen in diesem Repository (`schritte/01–09`). Jedes Skript ist
idempotent, sichert vorher (`/root/vhsperfekt-sicherung/<Zeit>-<Schritt>`), prüft danach und hat einen Rückweg (`<nr>-zurueck.sh`).

**Reihenfolge:** 01 → 02 → 03 → 04 → 05 → 09 → *(Abschnitt 3)* → 07 → später 08.

**Start** (lädt das Kit selbst hoch):

```powershell
.\deploy\server\deploy.ps1 -Schritt 01-ssh-haerten       # bzw. 02-pakete, 03-nginx-statt-apache, 04-nodered-lokal, …
```

**Immer eine zweite SSH-Sitzung offen lassen** (Rettungsanker). Geht nach einem Schritt etwas schief, den Rückweg in dieser Sitzung
direkt starten – das Kit liegt dann schon auf dem Server: `sudo bash /tmp/vhsperfekt-kit/schritte/<nr>-zurueck.sh`.

### 01 · SSH nur mit Schlüssel

`.\deploy\server\deploy.ps1 -Schritt 01-ssh-haerten`

- Prüft, dass `~srvadmin/.ssh/authorized_keys` einen Schlüssel enthält und dass `srvadmin` sich damit angemeldet hat.
- Spielt `ssh/10-haertung.conf` nach `/etc/ssh/sshd_config.d/` ein: `PasswordAuthentication no`, `KbdInteractiveAuthentication no`,
  `PermitRootLogin no`, `AllowUsers srvadmin`; `sshd -t` vor dem Neuladen.
- **Prüfen** (neues Fenster): `ssh liebler` klappt; `ssh -o PubkeyAuthentication=no srvadmin@liebler.iui.hs-osnabrueck.de` wird abgelehnt.
- **Rückweg:** `01-zurueck.sh` (in der offenen zweiten Sitzung).

**sudo:** `srvadmin` hat sudo mit Passwort – so bleibt es (empfohlen). Wer sudo ohne Passwort möchte:

```bash
echo 'srvadmin ALL=(ALL) NOPASSWD:ALL' | sudo tee /etc/sudoers.d/srvadmin && sudo chmod 440 /etc/sudoers.d/srvadmin && sudo visudo -c
```

Sicherheitshinweis: Dann reicht der SSH-Schlüssel allein für root. Nur sinnvoll mit Passphrase auf dem Schlüssel; gern
befristet (danach `sudo rm /etc/sudoers.d/srvadmin`).

### 02 · Pakete

`.\deploy\server\deploy.ps1 -Schritt 02-pakete`

nginx, ufw, apache2-utils (htpasswd), at, sqlite3 (nur noch für Altdateien), curl, openssl und die passende `libicuNN` für .NET (kein certbot).
nginx wird **nicht** gestartet (Apache belegt 80/443 noch). **Prüfen:** Ausgabe zeigt Versionen und „Apache läuft weiter“. Rückweg: nicht nötig.

### 03 · nginx statt Apache

`.\deploy\server\deploy.ps1 -Schritt 03-nginx-statt-apache`

1. **Bestand:** zeigt, was Apache ausliefert (Sites, Module, Inhalte unter `/var/www`), sichert `/etc/apache2` und `/etc/nginx`.
   Liefert Apache mehr als die Standardseite aus, fragt das Skript nach.
2. **Zertifikat:** nimmt das Hochschulzertifikat, das Apache nutzt, prüft es (Aussteller GEANT/HARICA, gilt für den Hostnamen,
   nicht abgelaufen, **Schlüssel passt**, Kette vorhanden) und legt es zentral ab: `/etc/ssl/liebler/fullchain.pem` und `privkey.pem`
   (root:ssl-cert, Schlüssel 0640). `/etc/letsencrypt` bleibt bis Schritt 08 unangetastet. Dazu die **Ablaufwarnung** (Abschnitt 5).
3. **Konfiguration:** Grundgerüst `nginx/liebler.conf` (TLS, :80→:443, `/var/www/html`, `include /etc/nginx/liebler.d/*.conf;`)
   und `nginx/liebler.d/nodered.conf`, Standard-Site aus. **Gemeinsames Schema** (`schritte/liebler-nginx.sh`, gleich in allen Kits):
   jede App pflegt nur ihre Datei in `liebler.d/` – niemand überschreibt die anderen. Jede Änderung: Sicherung → `nginx -t` → reload, sonst zurück.
4. **Zugangspasswort** für `/vhsperfekt` (Datei `/etc/nginx/vhsperfekt.htpasswd`, Benutzer `vhs-test`, Passwort fragt `htpasswd`).
5. **Umschalten:** Apache stoppen und deaktivieren (nicht deinstallieren), nginx starten – startet nginx nicht, kommt Apache sofort zurück.

**Prüfen:** `https://liebler.iui.hs-osnabrueck.de/` zeigt die Übersicht; `http://…` leitet auf HTTPS um; `/rgb/` und `/simplesorter/`
kommen unverändert aus `/var/www/html`. **Rückweg:** `03-zurueck.sh` (nginx aus, Apache an).

### 04 · Node-RED unter /nodered

`.\deploy\server\deploy.ps1 -Schritt 04-nodered-lokal`

Node-RED (`nodered.service`, Benutzer `nodered`, `/home/nodered/.node-red/settings.js`) hatte eigenes HTTPS und `adminAuth`. Das Skript
hängt (mit Sicherung) einen markierten Block an `settings.js` an: `uiHost: "127.0.0.1"`, `httpAdminRoot`/`httpNodeRoot` = `"/nodered"`,
`requireHttps: false`, eigenes `https` aus. HTTPS nach außen macht nginx; Node-RED braucht kein eigenes Zertifikat mehr, 1880 ist nur
noch lokal. Die Anmeldung (`adminAuth`) bleibt; das Skript warnt, falls sie fehlt.

**Achtung:** HTTP-Endpunkte der Flows heißen danach `https://liebler…/nodered/<pfad>` statt `…:1880/<pfad>` (laut Klaus spricht von
außen niemand Node-RED direkt an; MQTT ist nicht betroffen).

- **Prüfen:** `https://liebler.iui.hs-osnabrueck.de/nodered/` öffnet den Editor.
- Findet das Skript `settings.js` nicht: Kit hochladen (`deploy.ps1 -NurKit`), dann
  `ssh -t liebler "sudo NODERED_SETTINGS=/pfad/settings.js bash /tmp/vhsperfekt-kit/schritte/04-nodered-lokal.sh"`.
- **Rückweg:** `04-zurueck.sh`.

### 05 · mosquitto auf das Hochschulzertifikat

`.\deploy\server\deploy.ps1 -Schritt 05-mosquitto-zertifikat`

mosquitto (8883) nutzte ein Zertifikat der eigenen Root-CA. Laut Klaus vertrauen alle Geräte öffentlichen Wurzeln.

1. Prüft das Hochschulzertifikat und zeigt die bisherigen TLS-Einstellungen.
2. Nach Rückfrage: sichert `/etc/mosquitto`, nimmt `mosquitto` in die Gruppe `ssl-cert` auf und stellt `certfile`/`keyfile` auf
   `/etc/ssl/liebler` um. `cafile` bleibt (prüft ggf. Client-Zertifikate).
3. **Test vor dem Neustart:** Probestart auf `127.0.0.1:18883` mit TLS-Handshake; scheitert er, bleibt der laufende Broker unberührt.
4. Neustart, dann `openssl s_client -connect liebler.iui.hs-osnabrueck.de:8883 -servername liebler.iui.hs-osnabrueck.de`;
   klappt das nicht, kommt die vorige Konfiguration sofort zurück.

**Prüfen:** Senden die Geräte weiter? (`journalctl -u mosquitto -f`, Node-RED-Flows). **Rückweg:** `05-zurueck.sh`.

### 09 · Gemeinsame .NET-Runtime (für alle .NET-Apps)

`.\deploy\server\deploy.ps1 -Schritt 09-dotnet-runtime` — **auf liebler eingerichtet am 23.11.2026.**

Installiert die ASP.NET-Core-Runtime 11.0 einmalig für alle .NET-Apps (VhsPerfekt, FraktionPerfekt, ProfOMat, SchulPerfekt, Podium).
Danach bauen die Kits framework-abhängig (Uploads rund 20 statt 70 MB), und das Ausrollen prüft vorher, ob die Runtime da ist.

- **Quelle:** zuerst das signierte Ubuntu-Archiv. Liefert Ubuntu die Version nicht, bricht der Schritt ohne Änderung ab und nennt
  `--backports` (Canonical-PPA `ppa:dotnet/backports`, bevorzugt) oder `--microsoft` (Notlösung). **Auf liebler war `--backports`
  nötig** (Runtime unter `/usr/lib/dotnet`); spätere Aufrufe ohne Option behalten diese Quelle. Mit Option von Hand starten:
  `deploy.ps1 -NurKit`, dann `ssh -t liebler "sudo bash /tmp/vhsperfekt-kit/schritte/09-dotnet-runtime.sh --backports"`.
  „503 Service Unavailable“ von Launchpad ist ein vorübergehender Ausfall: warten, erneut starten.
- **Aktualisierung:** `dotnet-runtime-aktualisieren.timer` spielt nachts um 03:40 Patches ein und startet die Dienste aus
  `/etc/default/dotnet-runtime-aktualisieren` (`DIENSTE=…`) nur bei neuer Runtime-Version neu.
- **Prüfen:** `dotnet --list-runtimes`; `systemctl list-timers dotnet-runtime-aktualisieren.timer`.
- **Rückweg:** `09-zurueck.sh` (Timer aus, Runtime bleibt); `09-zurueck.sh --entfernen` nur, wenn keine App mehr framework-abhängig läuft.

### 07 · Firewall (nach Abschnitt 3)

Braucht die VPN-Netze als Umgebungsvariablen, deshalb von Hand:

```powershell
.\deploy\server\deploy.ps1 -NurKit
ssh -t liebler "sudo VPN_NETZ=172.22.192.0/21 VPN_NETZ6=2001:638:513:fe02::/64 bash /tmp/vhsperfekt-kit/schritte/07-firewall.sh"
```

Die Netze stammen aus Klaus' eduVPN-Verbindung (`172.22.193.94/21`, `2001:638:513:fe02::15e/64`). eduVPN kann weitere Adresspools
haben – passt eine spätere Verbindung nicht, das Netz ergänzen oder das Hochschulnetz `2001:638:513::/48` nehmen.

Das Skript zeigt die bisherigen Regeln, **ergänzt** 443, 80 und SSH aus dem VPN und fragt bei Regeln, die 22 oder 1880 für alle öffnen,
einzeln nach, ob sie gelöscht werden sollen. 8883, 8181 und 5666 bleiben erreichbar (fehlt eine Regel, fragt es nach). Nichts wird
zurückgesetzt. **Rettungsanker:** nach 10 Minuten kommt der vorige Stand automatisch zurück, bis der Auftrag mit
`sudo atrm $(atq | awk '{print $1}')` entfernt wird. **Prüfen** (neues Fenster, im VPN): `ssh liebler`, `https://…/`.
**Rückweg:** `07-zurueck.sh`. Hinweis: Docker (snap) veröffentlicht Ports an ufw vorbei. Die Hochschul-Firewall davor filtert
zusätzlich: **Port 1880 dort schließen lassen**.

### 08 · certbot und Let's Encrypt aufräumen (später)

`.\deploy\server\deploy.ps1 -Schritt 08-certbot-aufraeumen`

Erst, wenn nginx das Hochschulzertifikat ausliefert und Apache aus ist (das Skript prüft beides und sucht restliche Verweise auf
`/etc/letsencrypt` bzw. `/etc/nodered/certs`). Sichert beide Ordner als tar und fragt **einzeln**: Timer `snap.certbot.renew.timer`
abschalten · certbot-snap entfernen · `/etc/letsencrypt` löschen · `/etc/nodered/certs` löschen. **Rückweg:** `08-zurueck.sh`.

---

## 3 · Einmal je Anwendung: VhsPerfekt einrichten

Das **gemeinsame Deploy-Kit** richtet den Dienst ein (Beschreibung: [`README.md`](README.md), Gesamtbild:
[`docs/bereitstellung.md`](../../docs/bereitstellung.md)). Voraussetzung: Schritte 02, 03 und 09.

```powershell
.\deploy\server\deploy.ps1 -Schritt einrichten    # Benutzer, Verzeichnisse, Unit, nächtliche Sicherung, nginx-Eintrag liebler.d/vhsperfekt.conf
.\deploy\server\deploy.ps1 -Schritt postgresql    # Container vhsperfekt-db (postgres:17, 127.0.0.1:5441), Verbindung
.\deploy\server\deploy.ps1 -Pruefen               # Trockenlauf
.\deploy\server\deploy.ps1                        # erstes Ausrollen
```

Danach Geheimnisse und Schalter in `/etc/vhsperfekt/vhsperfekt.env` (Vorlage `umgebung.beispiel`), `deploy.ps1 -Neustart`, ersten
Zugang erzeugen (`docs/bereitstellung.md`, „Zugang“). Ohne Zugangspasswort erreichbare Pfade: `nginx/locations.conf`.

**Bis 30.11.2026 hieß das System VibeVHS** und lief noch ohne Kit als Dienst `vibevhs` unter `/vibevhs`. Vor der Einrichtung von
VhsPerfekt den alten Dienst restlos entfernen (zeigt den Bestand, bietet eine Sicherung an, löscht erst nach Eingabe von `LOESCHEN`):

```powershell
scp deploy/server/werkzeuge/vibevhs-abbauen.sh liebler:/tmp/
ssh -t liebler "sudo bash /tmp/vibevhs-abbauen.sh"
```

Fehlt `/etc/nginx/vhsperfekt.htpasswd` (das Abbauskript entfernt die alte `vibevhs.htpasswd`), vorher anlegen:
`ssh -t liebler "sudo htpasswd -c -B /etc/nginx/vhsperfekt.htpasswd vhs-test && sudo chown root:www-data /etc/nginx/vhsperfekt.htpasswd && sudo chmod 640 /etc/nginx/vhsperfekt.htpasswd"`.

---

## 4 · Bei jedem Update: ausrollen

```powershell
.\deploy\server\deploy.ps1
```

Testet, baut, lädt Kit und Paket hoch, prüft auf dem Server, sichert, schaltet um und beobachtet den Start; bei Fehlern geht es
automatisch zurück. Optionen (`-Pruefen`, `-DbNeu`, `-Zurueck`, `-Neustart` …): [`docs/bereitstellung.md`](../../docs/bereitstellung.md), Abschnitt 6.

Logs: `journalctl -u vhsperfekt -f`, `/var/log/vhsperfekt/`, `/var/log/nginx/`. Datenbank-Sicherung nachts per `vhsperfekt-sicherung.timer`
mit Rücksicherungsprobe.

---

## 5 · Jährlich: Zertifikat tauschen

Das Hochschulzertifikat (GEANT TCS über HARICA, beantragt bei der Hochschul-IT) wird **von Hand** erneuert:

```powershell
.\deploy\server\deploy.ps1 -NurKit
scp liebler.fullchain.pem liebler.key liebler:/tmp/
ssh -t liebler "sudo bash /tmp/vhsperfekt-kit/werkzeuge/zertifikat-tauschen.sh /tmp/liebler.fullchain.pem /tmp/liebler.key"
```

Fehlt die Kette in der Zertifikatsdatei, die Datei mit den Zwischenzertifikaten als drittes Argument angeben. Das Werkzeug prüft
(Hostname, Ablauf, Schlüssel passt, Kette), sichert das alte Zertifikat, legt das neue nach `/etc/ssl/liebler`, lädt nginx neu,
startet mosquitto neu und zeigt, was auf 443 und 8883 ausgeliefert wird. Danach die hochgeladenen Dateien löschen.
**Rückweg:** `zertifikat-tauschen.sh --zurueck`.

**Ablaufwarnung:** `zertifikat-ablauf.timer` prüft täglich um 07:30 und schreibt ins Journal (`journalctl -t zertifikat-ablauf`);
ab 30 Tagen vor Ablauf als Warnung. Mit `MAIL_AN=…` in `/etc/default/zertifikat-ablauf` zusätzlich per Mail (braucht ein Mail-Relay,
heute keines). Von Hand: `zertifikat-ablauf --kurz`. Über `nagios-nrpe` bietet sich zusätzlich ein Check an, z. B.
`check_ssl_cert -H liebler.iui.hs-osnabrueck.de -w 30` (auch `-p 8883`).

**Option für später:** GEANT TCS bei HARICA bietet nach unserem Kenntnisstand **ACME mit EAB-Zugangsdaten**. Stellt die Hochschul-IT
solche bereit, könnte ein ACME-Client das Hochschulzertifikat automatisch erneuern – ohne Let's Encrypt.

---

## Danach und offen

- **HSTS** einschalten, wenn alles über HTTPS läuft: in `liebler.conf` die Zeile `Strict-Transport-Security` einkommentieren,
  `sudo nginx -t && sudo systemctl reload nginx`.
- Apache deinstallieren, wenn nichts mehr fehlt: `sudo apt purge apache2` (Konfiguration gesichert unter `/root/vhsperfekt-sicherung/`).
- Offen: Mail-Relay für die Ablaufwarnung; ACME mit EAB über die Hochschul-IT (optional).

Geklärt (16.11.2026): Von außen kommt nur MQTT (8883) – Node-RED 1880 wird geschlossen. 8181, 9443, 8000, 5666, 8883 bleiben
erreichbar. Kein Let's Encrypt: Hochschulzertifikat für nginx und mosquitto. Nur `srvadmin` meldet sich per SSH an.
PostgreSQL lief vom 24.11. bis zur Umstellung aufs Kit als eigener Schritt ([`protokoll/2026-11-24-postgresql.md`](protokoll/2026-11-24-postgresql.md)).
