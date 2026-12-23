# VhsPerfekt auf einem eigenen Server installieren

Schritt-für-Schritt-Anleitung für die **Erstinstallation** auf einem Linux-Server und für **Updates**. Hintergründe (was wo liegt,
Konfiguration, Datenbank, Betrieb) stehen im Handbuch [`docs/bereitstellung.md`](../../docs/bereitstellung.md), das Werkzeug selbst
in [`extern/coreperfect/deploy/server/README.md`](../../extern/coreperfect/deploy/server/README.md) (Deploy-Kit aus coreperfect).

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
| Erstinstallation und jedes Update | 💻 Entwicklungsrechner | **ein** Aufruf von `deploy.ps1` | [3](#3--installieren-und-aktualisieren-ein-aufruf) |

---

## 1 · Server vorbereiten (einmal je Server)

**Wo: 🖥️ Server.** Ubuntu/Debian mit systemd (andere Distributionen laufen mit Warnung). Beispiel für Ubuntu:

```bash
sudo apt update
sudo apt install nginx docker.io curl apache2-utils libicu-dev postgresql-client-17 aspnetcore-runtime-11.0
sudo timedatectl set-timezone Europe/Berlin
```

(`postgresql-client-17` und `aspnetcore-runtime-11.0` kommen je nach Version aus den Paketquellen von PostgreSQL bzw. Microsoft/Canonical.
Ohne .NET-Runtime auf dem Server später mit `-Modus self-contained` ausrollen.)

Außerdem auf dem Server:

| Was | Wozu |
|---|---|
| Benutzer mit sudo (hier `admin`) | ausrollen |
| **nginx** mit einem TLS-Server-Block für den Hostnamen (`server_name vhs.example.org;`, `listen 443 ssl;`, Zertifikat), `:80` leitet auf `:443` um | Reverse Proxy |
| im `http`-Block: `map $http_upgrade $connection_upgrade { default upgrade; '' close; }` | WebSockets (Blazor Server) |
| Firewall: 443 und 80 offen, SSH möglichst nur aus dem Verwaltungsnetz | Absicherung |

Den TLS-Server-Block findet das Kit selbst (Datei in `sites-enabled` bzw. `conf.d` mit `server_name` und `listen 443`). Dort trägt
es beim ersten Lauf eine Zeile ein, über die jede Anwendung des Servers genau eine eigene Datei einbindet:

```nginx
include /etc/nginx/apps.d/*.conf;
```

Steht schon eine solche Zeile mit einem anderen Ordner im Block, nimmt das Kit diesen Ordner.

## 2 · Entwicklungsrechner vorbereiten (einmal je Rechner)

**Wo: 💻 Entwicklungsrechner.** Nötig: .NET-11-SDK, PowerShell, OpenSSH-Client (`ssh`, `scp`) und `tar` (beides in Windows 11
enthalten), Docker Desktop (nur für `-Tests`).

1. **💻 SSH-Schlüssel** anlegen und auf den Server bringen (die zweite Zeile fragt einmal nach dem Server-Passwort):
   ```powershell
   ssh-keygen -t ed25519 -f $env:USERPROFILE\.ssh\id_ed25519_vhs
   type $env:USERPROFILE\.ssh\id_ed25519_vhs.pub | ssh admin@vhs.example.org "mkdir -p ~/.ssh && chmod 700 ~/.ssh && cat >> ~/.ssh/authorized_keys && chmod 600 ~/.ssh/authorized_keys"
   ```
   Prüfen: `ssh -i $env:USERPROFILE\.ssh\id_ed25519_vhs admin@vhs.example.org` fragt nicht mehr nach dem Server-Passwort.
2. **💻 Vorgaben des eigenen Servers** (optional): `deploy\server\konfiguration.lokal.env.beispiel` nach `konfiguration.lokal.env`
   kopieren und anpassen – z. B. `SSH_SCHLUESSEL="id_ed25519_vhs"`, damit `-Schluessel` entfällt. Die Datei steht in `.gitignore`.

## 3 · Installieren und aktualisieren (ein Aufruf)

**Wo: 💻 Entwicklungsrechner.** Einmalig das Ziel in `deploy\server\konfiguration.lokal.env` eintragen (nicht im Repository,
Vorlage `extern\coreperfect\deploy\server\konfiguration.lokal.env.beispiel`): `SERVER="admin@vhs.example.org"`. Erstinstallation und Update sind derselbe Befehl:

```powershell
.\deploy\server\deploy.ps1 -NurPruefen        # erst nur prüfen und den Plan zeigen
.\deploy\server\deploy.ps1 -HttpPasswort neu -ErsterZugang admin   # Erstinstallation
.\deploy\server\deploy.ps1                    # jedes spätere Update
.\deploy\server\deploy.ps1 -Server admin@test.example.org -NurPruefen   # einmalig ein anderes Ziel
```

Was dabei passiert:

1. **💻** baut das Paket für Linux (mit `-Tests` vorher alle Tests), legt Prüfsumme und Stückliste (SBOM) daneben.
2. **💻 → 🖥️** lädt Kit und Paket **einmal** hoch und startet auf dem Server `schritte/gesamt.sh` (sudo fragt nach dem Passwort).
3. **🖥️ Vorabprüfung, ändert nichts:** System, Uhr, Programme, Docker, .NET-Runtime, Hostname/DNS, nginx (TLS-Block, WebSockets,
   Einbindung, belegte Pfade und Ports), Zertifikat (gültig, passt zum Hostnamen, Restlaufzeit), Speicherplatz, Paket, Einrichtung,
   Datenbank-Container, verbotene Schalter und – mit der neuen Version – der Datenbankstand. Alle Probleme kommen gesammelt.
4. **🖥️ Plan:** Liste dessen, was jetzt getan würde. Mit `-NurPruefen` ist hier Schluss; sonst Rückfrage „ja“.
5. **🖥️ Umsetzen:** Einrichten (Dienstbenutzer, Verzeichnisse, Unit, nächtliche Sicherung, nginx-Eintrag) und Datenbank-Container
   nur, wenn sie fehlen; Zugangspasswort und Schalter wie angegeben; dann Ausrollen mit Sicherung, Beobachtung und automatischem
   Rückweg; zum Schluss ggf. der Link für den ersten Zugang. Eine Mitschrift liegt unter `/root/vhsperfekt-sicherung/lauf-*.log`.

**Optionen** (was nicht angegeben ist, bleibt, wie es auf dem Server ist):

| Option | Standard | Wirkung |
|---|---|---|
| `-Server admin@host` | `SERVER` aus `konfiguration.lokal.env` (eins von beiden ist nötig) | wohin ausgerollt wird (auch ein Name aus `.ssh\config`) |
| `-Hostname name` | aus der Konfiguration bzw. aus `-Server` | öffentlicher Hostname (Links, nginx, Zertifikat) |
| `-NurPruefen` | aus | nur Vorabprüfung und Plan, nichts ändern |
| `-DbNeu` | aus | Datenbank beiseitelegen und neu aufbauen (rote Warnung, „ja“ eintippen) |
| `-HttpPasswort neu` / `entfernen` | unverändert | vorgeschaltetes Zugangspasswort setzen (wird auf dem Server verdeckt abgefragt) bzw. löschen |
| `-HttpBenutzer name` | `zugang` | Benutzername für `-HttpPasswort neu` |
| `-Lerninstanz an` / `aus` | unverändert | Lerninstanz mit Klick-Anmeldung (`Instanz__Art=Lernen`) |
| `-Demodaten an` / `aus` | unverändert | Demodaten beim Start anlegen |
| `-ErsterZugang kennung` | – | am Ende Link zum Passwort-Setzen für diese Kennung (Rolle Systemverwaltung) |
| `-Tests` | aus | alle Tests vor dem Bauen (braucht Docker Desktop) |
| `-Modus framework` / `self-contained` / `docker` | `framework` | mit Runtime auf dem Server, mit eigener Runtime bzw. als Container |
| `-OhneRueckfrage` | aus | keine Rückfragen (auch nicht bei `-DbNeu`) |
| `-Trotzdem` | aus | auch mit nicht committeten Änderungen ausrollen |
| `-Zurueck` | – | letzten Lauf zurücknehmen (Programm, Konfiguration, ggf. Datenbank) |
| `-Neustart` | – | Dienst neu starten (z. B. nach Änderungen an `/etc/vhsperfekt/vhsperfekt.env`) |

**Prüfen** (Browser): `https://vhs.example.org/vhsperfekt/` fragt ggf. das Zugangspasswort ab und zeigt dann die Anmeldung.

Weitere Schalter und Geheimnisse (z. B. SAML/OIDC) stehen nur auf dem **🖥️ Server** in `/etc/vhsperfekt/vhsperfekt.env` (eine Zeile
`SCHLÜSSEL=WERT` je Schalter; die möglichen stehen dort auskommentiert). Ändern mit `sudo nano /etc/vhsperfekt/vhsperfekt.env`, danach
**💻** `deploy.ps1 -Server … -Neustart`. Logs auf dem **🖥️ Server**: `journalctl -u vhsperfekt -f`, `/var/log/vhsperfekt/`.
