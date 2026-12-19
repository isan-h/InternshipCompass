#!/usr/bin/env bash
set -euo pipefail
unit=internshipcompass-web.service
db=internshipcompass-sql
fail() { echo "$*" >&2; exit 1; }
(( EUID != 0 )) || fail "Run ./stop.sh as your desktop user without sudo."
exec 9>>"${XDG_RUNTIME_DIR:?}/internshipcompass.lock"
flock -w 5 9 || fail "Startup or shutdown lock is busy. Check whether ./start.sh is still running."

echo "Stopping InternshipCompass web service..."
state=$(systemctl --user show -p LoadState --value "$unit") || fail "Cannot query your systemd user session."
if [[ $state != not-found ]]; then
    timeout 45s systemctl --user stop "$unit" || fail "Web stop failed or timed out. Run systemctl --user status $unit"
fi
state=$(systemctl --user show -p ActiveState --value "$unit") || fail "Cannot verify web service state."
[[ $state == inactive || $state == failed ]] || fail "Web service is still $state."

echo "Checking SQL Server..."
if podman container exists "$db"; then
    owner=$(podman container inspect -f '{{ index .Config.Labels "compass.owner" }}' "$db")
    [[ $owner == internshipcompass ]] || fail "Unexpected owner label. Leaving $db untouched."
    running() { podman container inspect -f '{{.State.Running}}' "$db"; }
    state=$(running)
    if [[ $state == true ]]; then
        echo "Stopping SQL Server. Allow up to 60 seconds..."
        podman stop -t 60 "$db"
    fi
    [[ $(running) == false ]] || fail "Could not confirm SQL Server shutdown."
else
    result=$?
    [[ $result == 1 ]] || fail "Podman could not check $db."
fi
if curl --noproxy '*' -s --max-time 3 -o /dev/null http://127.0.0.1:5185/; then
    fail "Another process still serves port 5185. Identify it with: ss -ltnp 'sport = :5185'"
fi
echo "InternshipCompass stopped. Database volume retained."
