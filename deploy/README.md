# Bereitstellung

Testsystem auf **https://liebler.iui.hs-osnabrueck.de/vhsperfekt** (nginx als Reverse Proxy, Hochschulzertifikat, Node-RED unter
`/nodered`) – derselbe Server wie FraktionPerfekt, ProfOMat und Podium. **Gesamtbild für Admins** (Ablauf, Konfiguration, Pfade,
Updates, Datenbank, Betrieb, erster Zugang): [`docs/bereitstellung.md`](../docs/bereitstellung.md).

- `server/` – **gemeinsames Deploy-Kit** der vier Systeme (ProfOMat, FraktionPerfekt, VhsPerfekt, SchulPerfekt), beschrieben in
  [`server/README.md`](server/README.md): `deploy.ps1` (testen, bauen, prüfen, einspielen, zurück; Betriebsarten framework,
  self-contained, docker), `schritte/einrichten.sh`, `schritte/postgresql.sh` … Kit-Dateien nie hier allein ändern:
  `server/kit-abgleich.ps1`.
- VhsPerfekt-eigen: `server/konfiguration.env`, `server/umgebung.kit`, `server/umgebung.beispiel`, `server/nginx/locations.conf`
- **Server-Schritte 01–09** (`server/schritte/0*.sh`, Runbook [`server/README-server.md`](server/README-server.md)): SSH-Härtung,
  Pakete, nginx statt Apache, Node-RED, mosquitto-Zertifikat, Firewall, certbot, gemeinsame .NET-Runtime – betreffen den ganzen Server
- `test/` – Simulation des Kits ohne Server (echtes PostgreSQL im Wegwerf-Container)
- `docker-compose.yml` – PostgreSQL 17 für Entwicklung und Tests (`127.0.0.1:5441`)

Geheimnisse (Passwörter, Schlüssel, SAML/OIDC-Geheimnisse) stehen nie im Repository, sondern nur auf dem Server
(`/etc/vhsperfekt/vhsperfekt.env`, `/etc/nginx/vhsperfekt.htpasswd`).
