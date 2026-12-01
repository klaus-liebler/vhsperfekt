# VhsPerfekt auf einem eigenen Server installieren

Schritt-für-Schritt-Anleitung für die **Erstinstallation** auf einem Linux-Server und für **Updates**. Hintergründe (was wo liegt,
Konfiguration, Datenbank, Betrieb) stehen im Handbuch [`docs/bereitstellung.md`](../../docs/bereitstellung.md), das Werkzeug selbst
in [`README.md`](README.md).

Es gibt zwei Orte:

- **🖥️ Server** – der Linux-Server, auf dem VhsPerfekt läuft. Befehle in einer SSH-Sitzung (`ssh admin@vhs.example.org`), in bash.
- **💻 Entwicklungsrechner** – der Windows-Rechner mit diesem Repository, von dem aus gebaut und ausgerollt wird. Befehle in
  PowerShell im Ordner des Repositorys.

In den Beispielen heißt der Server `vhs.example.org`, der Administrationsbenutzer `admin`.

## Was wann zu tun ist

| Wie oft | Wo | Was | Abschnitt |
|---|---|---|---|
| einmal je Server | 🖥️ Server | nginx mit TLS, Docker, .NET-Runtime, PostgreSQL-Werkzeuge | [1](#1--server-vorbereiten-einmal-je-server) |
| einmal je Rechner | 💻 Entwicklungsrechner | Werkzeuge, SSH-Schlüssel, `konfiguration.lokal.env` | [2](#2--entwicklungsrechner-vorbereiten-einmal-je-rechner) |
| einmal | 🖥️ + 💻 | VhsPerfekt einrichten und zum ersten Mal ausrollen | [3](#3--vhsperfekt-einrichten-einmal) |
| bei jedem Update | 💻 Entwicklungsrechner | `.\deploy\server\deploy.ps1` | [4](#4--updates) |

`deploy.ps1` (💻) lädt bei jedem Aufruf das Kit (`deploy\server`) selbst nach `/tmp/vhsperfekt-kit` auf den Server und startet dort das
passende Skript mit sudo – fragt also nach dem sudo-Passwort auf dem Server. Ein eigenes Hochladen ist nie nötig.

---

## 1 · Server vorbereiten (einmal je Server)

**Wo: 🖥️ Server.** Ubuntu/Debian mit systemd (andere Distributionen laufen mit Warnung). Beispiel für Ubuntu:

```bash
sudo apt update
sudo apt install nginx docker.io curl apache2-utils libicu-dev postgresql-client-17 aspnetcore-runtime-11.0
sudo timedatectl set-timezone Europe/Berlin
```

(`postgresql-client-17` und `aspnetcore-runtime-11.0` kommen je nach Version aus den Paketquellen von PostgreSQL bzw. Microsoft/Canonical.
Ohne .NET-Runtime auf dem Server später mit `deploy.ps1 -MitRuntime` ausrollen.)

Außerdem auf dem Server:

| Was | Wozu |
|---|---|
| Benutzer mit sudo (hier `admin`) | ausrollen |
| **nginx** mit einem TLS-Server-Block (Zertifikat für den Hostnamen), `:80` leitet auf `:443` um | Reverse Proxy |
| im `http`-Block: `map $http_upgrade $connection_upgrade { default upgrade; '' close; }` | WebSockets (Blazor Server) |
| Firewall: 443 und 80 offen, SSH möglichst nur aus dem Verwaltungsnetz | Absicherung |

In den TLS-Server-Block (`server { listen 443 ssl; … }`) gehört **eine Zeile**, über die das Kit seine Datei einbindet:

```nginx
include /etc/nginx/apps.d/*.conf;
```

Jede Anwendung auf dem Server legt dort genau eine eigene Datei ab; niemand überschreibt die Einträge der anderen. Fehlt die Zeile,
setzt das Kit sie selbst hinter die Zeile `ssl_certificate_key …` (anderer Ordner oder andere Ankerzeile: `NGINX_APPS_D` bzw.
`NGINX_ANKER` in `konfiguration.lokal.env`). Danach: `sudo nginx -t && sudo systemctl reload nginx`.

## 2 · Entwicklungsrechner vorbereiten (einmal je Rechner)

**Wo: 💻 Entwicklungsrechner.** Nötig: .NET-11-SDK, PowerShell, OpenSSH-Client (`ssh`, `scp`) und `tar` (beides in Windows 11
enthalten), Docker Desktop für die Tests vor dem Ausrollen.

1. **💻 SSH-Schlüssel** anlegen und auf den Server bringen (die zweite Zeile fragt einmal nach dem Server-Passwort):
   ```powershell
   ssh-keygen -t ed25519 -f $env:USERPROFILE\.ssh\id_ed25519_vhs
   type $env:USERPROFILE\.ssh\id_ed25519_vhs.pub | ssh admin@vhs.example.org "mkdir -p ~/.ssh && chmod 700 ~/.ssh && cat >> ~/.ssh/authorized_keys && chmod 600 ~/.ssh/authorized_keys"
   ```
   Prüfen: `ssh -i $env:USERPROFILE\.ssh\id_ed25519_vhs admin@vhs.example.org` fragt nicht mehr nach dem Server-Passwort.
2. **💻 Werte des eigenen Servers** eintragen: `deploy\server\konfiguration.lokal.env.beispiel` nach `konfiguration.lokal.env`
   kopieren und anpassen (steht in `.gitignore`, wird mit dem Kit hochgeladen):
   ```
   ZIEL="admin@vhs.example.org"
   SSH_SCHLUESSEL="id_ed25519_vhs"
   HOST="vhs.example.org"
   NGINX_SITE="/etc/nginx/sites-available/vhs.conf"
   ```
   Belegt eine andere Anwendung schon Port 5080 oder 5441, hier auch `PORT` bzw. `DB_PORT` ändern.

## 3 · VhsPerfekt einrichten (einmal)

1. **🖥️ Server – Zugangspasswort** für das Testsystem anlegen (nginx-Basic-Auth vor der Anwendung):
   ```bash
   sudo htpasswd -c -B /etc/nginx/vhsperfekt.htpasswd vhs-test
   sudo chown root:www-data /etc/nginx/vhsperfekt.htpasswd && sudo chmod 640 /etc/nginx/vhsperfekt.htpasswd
   ```
2. **💻 Entwicklungsrechner – Dienst einrichten** (auf dem Server: Dienstbenutzer, Verzeichnisse, systemd-Unit, nächtliche Sicherung,
   nginx-Eintrag):
   ```powershell
   .\deploy\server\deploy.ps1 -Schritt einrichten
   ```
3. **💻 Entwicklungsrechner – Datenbank einrichten** (auf dem Server: Container `vhsperfekt-db`, nur `127.0.0.1:5441`, zufälliges
   Passwort, Verbindung):
   ```powershell
   .\deploy\server\deploy.ps1 -Schritt postgresql
   ```
4. **💻 Entwicklungsrechner – Trockenlauf**, dann **ausrollen**. Vorher die lokale Test-Datenbank für die Tests starten:
   ```powershell
   docker compose -f deploy/docker-compose.yml up -d db
   .\deploy\server\deploy.ps1 -Pruefen
   .\deploy\server\deploy.ps1
   ```
5. **🖥️ Server – Schalter setzen** (optional). Schalter und Geheimnisse stehen nur auf dem Server in `/etc/vhsperfekt/vhsperfekt.env`,
   eine Zeile `SCHLÜSSEL=WERT` je Schalter; die möglichen stehen dort auskommentiert (Vorlage `umgebung.beispiel`). Datei öffnen, die
   gewünschte Zeile ohne `#` eintragen (z. B. `Instanz__Art=Lernen` für eine Lerninstanz mit Klick-Anmeldung), speichern:
   ```bash
   sudo nano /etc/vhsperfekt/vhsperfekt.env
   ```
   Dann **💻 Entwicklungsrechner** – Dienst neu starten:
   ```powershell
   .\deploy\server\deploy.ps1 -Neustart
   ```
   Verboten ist `Anmeldung__TestanmeldungErlaubt=true` (das nächste Ausrollen bricht dann ab).
6. **🖥️ Server – Ersten Zugang erzeugen** (Link zum Passwort-Setzen für eine Kennung mit Rolle Systemverwaltung, danach zweiter Faktor):
   ```bash
   sudo -u vhsperfekt bash -c 'set -a; . /etc/vhsperfekt/vhsperfekt.env; cd /opt/vhsperfekt; ASPNETCORE_ENVIRONMENT=Testsystem PathBase=/vhsperfekt \
     OeffentlicheAdresse=https://vhs.example.org/vhsperfekt/ Speicher__Schluessel=/var/lib/vhsperfekt/schluessel ./VhsPerfekt.Web --zugangslink <kennung>'
   ```

**Prüfen** (Browser): `https://vhs.example.org/vhsperfekt/` fragt das Zugangspasswort ab und zeigt dann die Anmeldung.
**Rückweg** (💻): `deploy.ps1 -Schritt einrichten-zurueck` bzw. `-Schritt postgresql-zurueck` (Daten bleiben).

## 4 · Updates

**Wo: 💻 Entwicklungsrechner.**

```powershell
.\deploy\server\deploy.ps1
```

Testet, baut, lädt Kit und Paket hoch, prüft auf dem Server, sichert, schaltet um und beobachtet den Start; scheitert er, geht es
automatisch zurück. Weitere Aufrufe (alle 💻):

| Aufruf | Wirkung |
|---|---|
| `deploy.ps1 -Pruefen` | Trockenlauf: alles prüfen, nichts ändern |
| `deploy.ps1 -DbNeu` | Datenbank beiseitelegen und aus Start- und Demodaten neu aufbauen (nur Testsystem, bei geändertem Schema) |
| `deploy.ps1 -Zurueck` | letzten Lauf zurücknehmen |
| `deploy.ps1 -Neustart` | nach Änderungen an `/etc/vhsperfekt/vhsperfekt.env` |
| `deploy.ps1 -Modus docker` | als Container statt als systemd-Dienst |

Nachsehen auf dem **🖥️ Server**: `journalctl -u vhsperfekt -f`, `/var/log/vhsperfekt/`. Sicherung: nachts per `vhsperfekt-sicherung.timer`
mit Rücksicherungsprobe nach `/var/backups/vhsperfekt`.
