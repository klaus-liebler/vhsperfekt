#!/usr/bin/env bash
# EINMALIG: das alte VibeVHS (Dienst „vibevhs“, vor der Umbenennung in VhsPerfekt) auf liebler restlos entfernen, bevor VhsPerfekt
# mit dem Deploy-Kit neu ausgerollt wird. Entfernt Dienst, Sicherungs-Timer, Datenbank-Container samt Volume, Netz und Abbildern,
# Programm-, Daten-, Log-, Sicherungs- und Konfigurationsordner, nginx-Einträge und Zugangspasswort, Hilfsskripte, sudoers-Dateien,
# Dienstbenutzer und -gruppe. Gemeinsames bleibt: nginx-Grundgerüst, .NET-Runtime, Docker, pg_dump 17, Node-RED, Zertifikate, Firewall.
#
# Start (vom Entwicklungsrechner, im Repo C:\repos\vhsperfekt):
#   scp deploy/server/werkzeuge/vibevhs-abbauen.sh liebler:/tmp/
#   ssh -t liebler "sudo bash /tmp/vibevhs-abbauen.sh"
#
# Ablauf: 1. Bestand zeigen (nur lesen) · 2. Sicherung anbieten (Datenbank-Dump und Ordner als tar unter /root) ·
#         3. Rückfrage: erst nach Eingabe von LOESCHEN wird etwas geändert · 4. Abbau · 5. Restsuche.
# nginx wird transaktional geändert: Kopie von /etc/nginx vorher, bei Fehler in „nginx -t“ zurück und Abbruch vor allem anderen.
# Die Sicherungen der Server-Schritte 01–09 (/root/vibevhs-sicherung, Rückwege für SSH, nginx, Firewall …) sind keine Daten der
# Anwendung; sie ziehen nach /root/vhsperfekt-sicherung um, wo die umbenannten Schritte sie suchen.
set -euo pipefail

ALT="vibevhs"
NEU="vhsperfekt"
ZEIT="$(date +%Y%m%d-%H%M%S)"
ABLAGE="/root/$ALT-abbau-$ZEIT"
LIEBLER_SITE="/etc/nginx/sites-available/liebler.conf"

info()  { printf '\033[1;34m»\033[0m %s\n' "$*"; }
ok()    { printf '\033[1;32m✓\033[0m %s\n' "$*"; }
warn()  { printf '\033[1;33m!\033[0m %s\n' "$*"; }
fehler(){ printf '\033[1;31m✗ %s\033[0m\n' "$*" >&2; exit 1; }
abschnitt() { printf '\n\033[1;36m══ %s ══\033[0m\n' "$*"; }
frage() { local a; read -r -p "$1 " a </dev/tty; printf '%s' "$a"; }

[[ $EUID -eq 0 ]] || fehler "Bitte mit sudo starten: sudo bash $0"
DOCKER=0; command -v docker >/dev/null && docker info >/dev/null 2>&1 && DOCKER=1

# ---------------------------------------------------------------- 1. Bestand
abschnitt "1. Bestand (nur lesen)"
shopt -s nullglob
UNITS=(/etc/systemd/system/$ALT.service /etc/systemd/system/$ALT.service.d /etc/systemd/system/$ALT-*.service /etc/systemd/system/$ALT-*.timer
       /etc/systemd/system/*.wants/$ALT.service /etc/systemd/system/*.wants/$ALT-*)
ORDNER=(/opt/$ALT /opt/$ALT.* /opt/$ALT-* /opt/.$ALT.* /var/lib/$ALT /var/log/$ALT /var/backups/$ALT /etc/$ALT /tmp/$ALT-kit /tmp/$ALT.tar.gz*)
NGINX_DATEIEN=(/etc/nginx/liebler.d/$ALT.conf /etc/nginx/snippets/$ALT-* /etc/nginx/$ALT.htpasswd* /etc/nginx/sites-enabled/$ALT* /etc/nginx/sites-available/$ALT*)
SONSTIGE=(/usr/local/sbin/$ALT-* /usr/local/bin/$ALT-* /etc/sudoers.d/$ALT* /etc/logrotate.d/$ALT* /etc/cron.d/$ALT*)
shopt -u nullglob

bestand=0
zeige() { local p; for p in "$@"; do [[ -e "$p" || -L "$p" ]] && { printf '   %s\n' "$p"; bestand=1; }; done; return 0; }
info "systemd:"; zeige "${UNITS[@]}"
systemctl list-units --all --no-legend "$ALT*" 2>/dev/null | sed 's/^/   aktiv: /' || true
info "Ordner:"; zeige "${ORDNER[@]}"
info "nginx:"; zeige "${NGINX_DATEIEN[@]}"
NGINX_ZEILEN=""
[[ -f "$LIEBLER_SITE" ]] && NGINX_ZEILEN=$(grep -n -i "$ALT" "$LIEBLER_SITE" || true)
[[ -n "$NGINX_ZEILEN" ]] && { printf '   in %s:\n' "$LIEBLER_SITE"; sed 's/^/      /' <<<"$NGINX_ZEILEN"; bestand=1; }
info "Hilfsskripte, sudoers, logrotate, cron:"; zeige "${SONSTIGE[@]}"
CONTAINER=(); VOLUMES=(); NETZE=(); ABBILDER=()
if (( DOCKER )); then
    mapfile -t CONTAINER < <(docker ps -a --format '{{.Names}}' | grep -E "^$ALT([-_]|$)" || true)
    mapfile -t VOLUMES   < <(docker volume ls -q | grep -E "^$ALT([-_]|$)" || true)
    mapfile -t NETZE     < <(docker network ls --format '{{.Name}}' | grep -E "^$ALT([-_]|$)" || true)
    mapfile -t ABBILDER  < <(docker images --format '{{.Repository}}:{{.Tag}}' | grep -E "^$ALT([-_:/]|$)" || true)
    info "Docker:"
    for x in "${CONTAINER[@]}"; do [[ -n "$x" ]] && { echo "   Container $x"; bestand=1; }; done
    for x in "${VOLUMES[@]}";   do [[ -n "$x" ]] && { echo "   Volume    $x"; bestand=1; }; done
    for x in "${NETZE[@]}";     do [[ -n "$x" ]] && { echo "   Netz      $x"; bestand=1; }; done
    for x in "${ABBILDER[@]}";  do [[ -n "$x" ]] && { echo "   Abbild    $x"; bestand=1; }; done
else
    warn "Docker nicht erreichbar – Container/Volumes werden nicht geprüft und nicht entfernt."
fi
info "Benutzer/Gruppe:"
id "$ALT" >/dev/null 2>&1 && { echo "   Benutzer $ALT ($(id "$ALT"))"; bestand=1; }
getent group "$ALT" >/dev/null && { echo "   Gruppe $ALT"; bestand=1; }
DOTNET_DEFAULT=/etc/default/dotnet-runtime-aktualisieren
grep -qsw "$ALT" "$DOTNET_DEFAULT" && { echo "   $DOTNET_DEFAULT nennt $ALT in DIENSTE (wird durch $NEU ersetzt)"; bestand=1; }
[[ -d /root/$ALT-sicherung ]] && echo "   /root/$ALT-sicherung (Rückwege der Server-Schritte → zieht nach /root/$NEU-sicherung um)"
(( bestand )) || { ok "Kein VibeVHS-Bestand gefunden – nichts zu tun."; exit 0; }

# ---------------------------------------------------------------- 2. Sicherung
abschnitt "2. Sicherung"
antwort=$(frage "Vorher sichern (Datenbank-Dump, /etc/$ALT, /var/lib/$ALT, nginx-Dateien → $ABLAGE.tar.gz)? [J/n]")
if [[ ! "$antwort" =~ ^[nN] ]]; then
    install -d -m 0700 "$ABLAGE"
    if (( DOCKER )) && docker ps --format '{{.Names}}' | grep -qx "$ALT-db"; then
        docker exec "$ALT-db" pg_dumpall -U "$ALT" | gzip > "$ABLAGE/datenbank-pg_dumpall.sql.gz" \
            && ok "Datenbank gesichert ($(du -h "$ABLAGE/datenbank-pg_dumpall.sql.gz" | cut -f1))" \
            || fehler "Datenbank-Dump fehlgeschlagen – nichts gelöscht."
    elif (( DOCKER )) && docker ps -a --format '{{.Names}}' | grep -qx "$ALT-db"; then
        warn "Container $ALT-db läuft nicht – kein Dump (Volume wird trotzdem nur mit LOESCHEN entfernt)."
    fi
    tar -czf "$ABLAGE/dateien.tar.gz" --ignore-failed-read "/etc/$ALT" "/var/lib/$ALT" \
        $(for p in "${NGINX_DATEIEN[@]}" "${UNITS[@]}"; do [[ -e "$p" ]] && printf '%s ' "$p"; done) "$LIEBLER_SITE" 2>/dev/null || true
    tar -czf "$ABLAGE.tar.gz" -C "$(dirname "$ABLAGE")" "$(basename "$ABLAGE")" && rm -rf "$ABLAGE"
    chmod 0600 "$ABLAGE.tar.gz"
    ok "Sicherung: $ABLAGE.tar.gz (enthält Geheimnisse und Personendaten – nach Gebrauch löschen)"
else
    warn "Ohne Sicherung."
fi

# ---------------------------------------------------------------- 3. Rückfrage
abschnitt "3. Rückfrage"
warn "Alles oben Aufgeführte wird endgültig gelöscht (auch Datenbank-Volume, Schlüssel und Sicherungen unter /var/backups/$ALT)."
[[ "$(frage "Zum Löschen LOESCHEN eingeben:")" == "LOESCHEN" ]] || fehler "Abgebrochen – nichts geändert."

# ---------------------------------------------------------------- 4. Abbau
abschnitt "4. nginx"
NGINX_KOPIE=$(mktemp -d)
cp -a /etc/nginx "$NGINX_KOPIE/"
if [[ -f "$LIEBLER_SITE" ]] && grep -qi "$ALT" "$LIEBLER_SITE"; then
    # location-Blöcke, deren Kopf vibevhs nennt, include-Zeilen und Abschnittskommentare zu vibevhs entfernen
    awk -v alt="$ALT" '
        BEGIN { tiefe = 0 }
        tiefe > 0 { n = gsub(/\{/, "{"); m = gsub(/\}/, "}"); tiefe += n - m; next }
        tolower($0) ~ alt && $0 ~ /^[[:space:]]*location[[:space:]]/ {
            n = gsub(/\{/, "{"); m = gsub(/\}/, "}"); tiefe = n - m; if (tiefe < 0) tiefe = 0; next }
        tolower($0) ~ alt && $0 ~ /^[[:space:]]*include[[:space:]]/ { next }        tolower($0) ~ /^[[:space:]]*#[[:space:]]*-+[[:space:]]*vibevhs/ { next }
        { print }' "$LIEBLER_SITE" > "$LIEBLER_SITE.neu"
    mv "$LIEBLER_SITE.neu" "$LIEBLER_SITE"
    sed -i -E "/^\s*#/s/\b$ALT\b/$NEU/g; /^\s*#/s/VibeVHS/VhsPerfekt/g" "$LIEBLER_SITE"   # Kommentare des Grundgerüsts
    ok "VibeVHS-Einträge aus $LIEBLER_SITE entfernt"
    grep -n -i "$ALT" "$LIEBLER_SITE" | sed 's/^/   bleibt (Kommentar?): /' || true
fi
for p in "${NGINX_DATEIEN[@]}"; do [[ -e "$p" || -L "$p" ]] && rm -rf "$p" && ok "entfernt: $p"; done
if nginx -t 2>/dev/null; then
    systemctl is-active --quiet nginx && systemctl reload nginx
    ok "nginx geprüft und neu geladen"
    rm -rf "$NGINX_KOPIE"
else
    nginx -t || true
    rm -rf /etc/nginx && cp -a "$NGINX_KOPIE/nginx" /etc/nginx && rm -rf "$NGINX_KOPIE"
    fehler "nginx-Konfiguration nach dem Entfernen fehlerhaft – /etc/nginx wiederhergestellt, sonst nichts geändert. Bitte liebler.conf von Hand bereinigen."
fi

abschnitt "5. Dienst und Timer"
for u in $(systemctl list-unit-files --no-legend "$ALT*" 2>/dev/null | awk '{print $1}'); do
    systemctl disable --now "$u" >/dev/null 2>&1 || true; ok "aus: $u"
done
systemctl stop "$ALT" >/dev/null 2>&1 || true
for p in "${UNITS[@]}"; do [[ -e "$p" || -L "$p" ]] && rm -rf "$p" && ok "entfernt: $p"; done
systemctl daemon-reload; systemctl reset-failed >/dev/null 2>&1 || true

abschnitt "6. Docker"
if (( DOCKER )); then
    [[ -f "/opt/$ALT-docker/compose.yml" ]] && docker compose --project-directory "/opt/$ALT-docker" down >/dev/null 2>&1 || true
    for x in "${CONTAINER[@]}"; do [[ -n "$x" ]] && docker rm -f "$x" >/dev/null && ok "Container entfernt: $x"; done
    for x in "${VOLUMES[@]}";   do [[ -n "$x" ]] && docker volume rm "$x" >/dev/null && ok "Volume entfernt: $x"; done
    for x in "${NETZE[@]}";     do [[ -n "$x" ]] && docker network rm "$x" >/dev/null && ok "Netz entfernt: $x"; done
    for x in "${ABBILDER[@]}";  do [[ -n "$x" ]] && docker rmi "$x" >/dev/null && ok "Abbild entfernt: $x"; done
fi

abschnitt "7. Ordner und Dateien"
for p in "${ORDNER[@]}" "${SONSTIGE[@]}"; do [[ -e "$p" || -L "$p" ]] && rm -rf "$p" && ok "entfernt: $p"; done
if grep -qsw "$ALT" "$DOTNET_DEFAULT"; then
    cp -a "$DOTNET_DEFAULT" "$DOTNET_DEFAULT.vor-abbau-$ZEIT"
    sed -i -E "/^DIENSTE=/s/\\b$ALT\\b/$NEU/" "$DOTNET_DEFAULT"
    ok "Runtime-Aktualisierung startet künftig $NEU statt $ALT neu: $(grep '^DIENSTE=' "$DOTNET_DEFAULT")"
fi
if [[ -d /root/$ALT-sicherung ]]; then
    install -d -m 0700 "/root/$NEU-sicherung"
    cp -a "/root/$ALT-sicherung/." "/root/$NEU-sicherung/" && rm -rf "/root/$ALT-sicherung"
    ok "Rückwege der Server-Schritte: /root/$ALT-sicherung → /root/$NEU-sicherung"
fi

abschnitt "8. Benutzer und Gruppe"
if id "$ALT" >/dev/null 2>&1; then
    pkill -u "$ALT" >/dev/null 2>&1 || true
    userdel "$ALT" && ok "Benutzer $ALT gelöscht"
fi
getent group "$ALT" >/dev/null && groupdel "$ALT" && ok "Gruppe $ALT gelöscht"

# ---------------------------------------------------------------- 5. Restsuche
abschnitt "9. Restsuche"
rest=$(grep -rIl -i "$ALT" /etc /opt /usr/local /var/lib/systemd/system 2>/dev/null | grep -vE "\.vor-abbau-|/etc/nginx/.*\.(bak|vor-)|^/etc/(passwd|shadow|group|gshadow|subuid|subgid)-$" || true)
dateien=$(find / -xdev \( -path /proc -o -path /sys -o -path /root -o -path /snap -o -path /var/lib/docker -o -path /var/snap \) -prune -o \
          -iname "*$ALT*" -print 2>/dev/null | head -50 || true)
if [[ -z "$rest$dateien" ]]; then ok "Keine Reste von $ALT gefunden."
else
    warn "Noch gefunden (bitte ansehen; Treffer in fremden Sicherungen oder Kommentaren sind harmlos):"
    [[ -n "$rest" ]] && sed 's/^/   Inhalt: /' <<<"$rest"
    [[ -n "$dateien" ]] && sed 's/^/   Name:   /' <<<"$dateien"
fi
[[ -f "$ABLAGE.tar.gz" ]] && info "Sicherung liegt in $ABLAGE.tar.gz"
ok "VibeVHS ist entfernt. Jetzt VhsPerfekt neu ausrollen (docs/bereitstellung.md, Erstinstallation)."
rm -f "$0" 2>/dev/null || true
