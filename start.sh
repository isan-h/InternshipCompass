#!/usr/bin/env bash
set -euo pipefail
cd -- "$(dirname -- "$(realpath -- "$0")")"
umask 077
db=internshipcompass-sql
volume=internshipcompass-data
unit=internshipcompass-web.service
url=http://127.0.0.1:5185
image=mcr.microsoft.com/mssql/server:2022-latest
fail() { echo "$*" >&2; exit 1; }
[[ $(uname -m) == x86_64 && $EUID != 0 ]] || fail "Run as a regular x86_64 Fedora user."
exec 9>"${XDG_RUNTIME_DIR:?}/internshipcompass.lock"
flock -n 9 || fail "Another startup or shutdown is in progress."
podman info >/dev/null
systemctl --user show-environment >/dev/null
if podman container exists "$db"; then
    [[ $(podman inspect -f '{{ index .Config.Labels "compass.owner" }}' "$db") == internshipcompass ]] || fail "Container name already in use."
else
    echo "Review Microsoft SQL Server Developer terms at https://aka.ms/useterms"
    read -rp 'Type YES to accept for local development: ' answer
    [[ $answer == YES ]] || exit 1
    podman pull "$image"
fi

dotnet build InternshipCompass
secrets="$HOME/.microsoft/usersecrets/InternshipCompass-local-dev-v1/secrets.json"
if [[ ! -f $secrets ]]; then
    if podman volume exists "$volume" || podman container exists "$db"; then
        fail "Existing database detected. Restore the original user secrets before starting."
    fi
    python3 - <<'PY' | dotnet user-secrets set --project InternshipCompass
import json,secrets
def password():
    return 'Aa9!'+secrets.token_hex(24)
print(json.dumps({
    'Fedora:SqlPassword':password(),
    'ConnectionStrings:DefaultConnection':'Server=127.0.0.1,14335;Database=InternshipCompass;User ID=compass_app;Password='+password()+';Encrypt=True;TrustServerCertificate=True;MultipleActiveResultSets=True',
    'Admin:Email':'admin@internship.invalid','Admin:Password':password(),'Seed:DemoData':'true'
}))
PY
fi
chmod 600 "$secrets"
credentials=$(python3 - "$secrets" <<'PY'
import json,sys,re
s=json.load(open(sys.argv[1],encoding='utf-8-sig'))
c=s.get('ConnectionStrings:DefaultConnection','')
m=re.fullmatch(r'Server=127\.0\.0\.1,14335;Database=InternshipCompass;User ID=compass_app;Password=(Aa9![a-f0-9]{48});Encrypt=True;TrustServerCertificate=True;MultipleActiveResultSets=True',c)
if not (m and re.fullmatch('Aa9![a-f0-9]{48}',s.get('Fedora:SqlPassword','')) and s.get('Admin:Password') and s.get('Admin:Email')):
    sys.exit('Unexpected user secrets. Existing configuration preserved. See README-FEDORA.md.')
print(s['Fedora:SqlPassword'],m[1])
PY
)
read -r sa apppass <<< "$credentials"
if ! podman container exists "$db"; then
    if podman volume exists "$volume"; then
        [[ $(podman volume inspect -f '{{ index .Labels "compass.owner" }}' "$volume") == internshipcompass ]] || fail "Volume name already in use."
    else
        podman volume create --label compass.owner=internshipcompass "$volume"
    fi
    if ! podman secret exists internshipcompass-sa; then
        printf %s "$sa" | podman secret create internshipcompass-sa -
    fi
    podman create --name "$db" --label compass.owner=internshipcompass \
        --user 10001:0 -v "$volume:/var/opt/mssql:Z,U" -p 127.0.0.1:14335:1433 \
        -e ACCEPT_EULA=Y -e MSSQL_PID=Developer \
        --secret internshipcompass-sa,type=env,target=MSSQL_SA_PASSWORD "$image"
fi
podman start "$db"
sql() {
    podman exec -i "$db" sh -c 'SQLCMDPASSWORD="$MSSQL_SA_PASSWORD" exec /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -C -b -l 3 "$@"' sh "$@"
}
echo "Waiting for SQL Server..."
for attempt in {1..90}; do
    if sql -Q 'SELECT 1' </dev/null >/dev/null 2>&1; then break; fi
    sleep 2
done
sql -Q "SELECT SERVERPROPERTY('Edition')" </dev/null
sql <<SQL
IF DB_ID('InternshipCompass') IS NULL CREATE DATABASE InternshipCompass;
GO
IF SUSER_ID('compass_app') IS NULL CREATE LOGIN compass_app WITH PASSWORD='$apppass';
GO
USE InternshipCompass;
IF USER_ID('compass_app') IS NULL CREATE USER compass_app FOR LOGIN compass_app;
IF IS_ROLEMEMBER('db_owner','compass_app') <> 1 ALTER ROLE db_owner ADD MEMBER compass_app;
GO
SQL
unset credentials sa apppass
if ! systemctl --user is-active --quiet "$unit"; then
    systemd-run --user --collect --unit="$unit" --working-directory="$PWD/InternshipCompass" \
        --setenv="DOTNET_ROOT=$(dirname "$(realpath "$(command -v dotnet)")")" \
        --setenv=ASPNETCORE_ENVIRONMENT=Development \
        "$(command -v dotnet)" "$PWD/InternshipCompass/bin/Debug/net10.0/InternshipCompass.dll" --urls "$url"
fi
for attempt in {1..90}; do
    if curl --noproxy '*' -fs "$url/" >/dev/null; then break; fi
    systemctl --user is-active --quiet "$unit" || fail "See journalctl --user -u $unit -n 50"
    sleep 1
done
curl --noproxy '*' -fsS "$url/" >/dev/null
tables=$(sed -n 's/.*CREATE TABLE \[\([^]]*\)\].*/(N\x27\1\x27)/p' InitialCreate.sql | paste -sd,)
sql -d InternshipCompass <<SQL
IF EXISTS (SELECT * FROM (VALUES $tables) t(n) WHERE OBJECT_ID('dbo.'+n,'U') IS NULL)
    THROW 50001,'Missing database tables',1;
SELECT MigrationId FROM __EFMigrationsHistory;
SELECT Name FROM AspNetRoles;
SELECT (SELECT COUNT(*) FROM Companies) Companies, (SELECT COUNT(*) FROM Internships) Internships,
       (SELECT COUNT(*) FROM Reviews) Reviews, (SELECT COUNT(*) FROM Fields) Specialties;
SQL
echo "InternshipCompass is available at $url/"
if [[ -n ${DISPLAY:-}${WAYLAND_DISPLAY:-} ]]; then
    xdg-open "$url/" 9>&- >/dev/null 2>&1 &
fi
