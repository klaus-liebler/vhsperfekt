# Bereitstellung

VhsPerfekt läuft auf einem Linux-Server hinter nginx als Reverse Proxy. **Installation Schritt für Schritt:**
[`server/README-server.md`](server/README-server.md). **Gesamtbild für Admins** (Ablauf, Konfiguration, Pfade,
Updates, Datenbank, Betrieb, erster Zugang): [`docs/bereitstellung.md`](../docs/bereitstellung.md).

- `server/` – **Deploy-Kit** (allgemein, in mehreren Anwendungen gleich), beschrieben in
  [`server/README.md`](server/README.md): `deploy.ps1` (testen, bauen, prüfen, einspielen, zurück; Betriebsarten framework,
  self-contained, docker), `schritte/einrichten.sh`, `schritte/postgresql.sh` … Kit-Dateien nie hier allein ändern:
  `server/kit-abgleich.ps1`.
- VhsPerfekt-eigen: `server/konfiguration.env`, `server/umgebung.kit`, `server/umgebung.beispiel`, `server/nginx/locations.conf`
- Werte des eigenen Servers: `server/konfiguration.lokal.env` (nicht im Repository, Vorlage `server/konfiguration.lokal.env.beispiel`)
- `test/` – Simulation des Kits ohne Server (echtes PostgreSQL im Wegwerf-Container)
- `docker-compose.yml` – PostgreSQL 17 für Entwicklung und Tests (`127.0.0.1:5441`)

Geheimnisse (Passwörter, Schlüssel, SAML/OIDC-Geheimnisse) stehen nie im Repository, sondern nur auf dem Server
(`/etc/vhsperfekt/vhsperfekt.env`, `/etc/nginx/vhsperfekt.htpasswd`).
