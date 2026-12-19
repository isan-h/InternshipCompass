#!/usr/bin/env bash
set -euo pipefail
exec 9>"${XDG_RUNTIME_DIR:?}/internshipcompass.lock"
flock -n 9 || { echo "Startup or shutdown already in progress."; exit 1; }
unit=internshipcompass-web.service
db=internshipcompass-sql
systemctl --user show-environment >/dev/null
if systemctl --user is-active --quiet "$unit"; then
    systemctl --user stop "$unit"
fi
podman info >/dev/null
if podman container exists "$db"; then
    [[ $(podman inspect -f '{{ index .Config.Labels "compass.owner" }}' "$db") == internshipcompass ]] || exit 1
    podman stop -t 60 "$db"
fi
echo "InternshipCompass stopped. Database volume retained."
