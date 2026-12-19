# InternshipCompass on Fedora

Use a normal desktop terminal as your own user. Running with sudo would use a different home directory and container store. Fedora 44 x86_64 already has Podman 5.8.9, .NET SDK 10.0.404 and ASP.NET Core 10.0.15 on this workstation.

## First launch and everyday startup

From any directory run

```bash
/run/media/nihil/3E5519543D09BDE2/DotNet/project/InternshipCompass/start.sh
```

From the folder containing InternshipCompass.sln you can simply run `./start.sh`. Keep the drive mounted. On first launch, review the Microsoft license and enter YES only if you agree. Internet access is needed for the first image download and uncached NuGet packages. Allow several minutes.

The script builds the app and uses rootless Podman to run Microsoft's SQL Server 2022 Developer image for development only. Container `internshipcompass-sql` maps 127.0.0.1 port 14335 to container port 1433. The named volume `internshipcompass-data` holds /var/opt/mssql. The container receives its generated administrator password via Podman secret `internshipcompass-sa`. The web app uses a separate login with db_owner rights on InternshipCompass for EF migrations. The connection encrypts traffic and trusts the local SQL certificate.

The app runs as a temporary systemd user service in Development with the same HTTP address as the Fedora launch profile. Its existing startup code migrates and seeds the database. The script checks SQL connectivity, the homepage and all 17 expected tables including migration history. Expect Admin and Student roles, six demo companies, six internships, two reviews and twelve specialties on a fresh database.

When startup succeeds, open [the dashboard](http://127.0.0.1:5185/) if it did not open automatically. Use this HTTP site only on your own workstation.

## Administrator sign-in

Use admin@internship.invalid. After first startup, run this in a private terminal to display only the administrator password. Avoid sharing screenshots or terminal history output.

```bash
python3 -c 'import json,pathlib; print(json.loads((pathlib.Path.home()/".microsoft/usersecrets/InternshipCompass-local-dev-v1/secrets.json").read_text(encoding="utf-8-sig"))["Admin:Password"])'
```

.NET user secrets are plaintext outside the project. The script restricts the file to your account. Keep a secure backup with your database backup. Do not commit it or delete it to reset passwords. Changing Admin settings does not reset an existing Identity password. If secrets are missing or conflict with existing settings, restore the matching file before retrying. The Windows LocalDB default remains available for Windows and is overridden by Development secrets on Fedora.

## Stop and restart

```bash
/run/media/nihil/3E5519543D09BDE2/DotNet/project/InternshipCompass/stop.sh
```

Or run `./stop.sh` from the solution folder. This stops the web service and dedicated SQL container and keeps the volume. Stop before unplugging the drive or restarting after code changes. To check persistence, register a student, set preferences, save a matching internship and add a journal entry. Stop and start, then sign back in and check My journey. Mark the internship completed, submit a review and moderate it as administrator. Check publication as a guest. Try company and internship filters and post a community question and reply.

## Installation and troubleshooting

On another x86_64 Fedora workstation with a systemd desktop session, install missing prerequisites with `sudo dnf install dotnet-sdk-10.0 podman python3 curl util-linux xdg-utils`. Check `dotnet --list-sdks` and `podman info`. Use the new location of the scripts if the directory changes.

From the solution directory run

```bash
dotnet restore
dotnet build
dotnet run --project InternshipCompass.Tests
```

The 29 integration checks use isolated SQLite. They do not validate SQL Server. If MSBuild exits without diagnostics in a restricted session, try `export DOTNET_PROCESSOR_COUNT=1` before repeating the commands.

For startup failures check

```bash
podman logs --tail 60 internshipcompass-sql
journalctl --user -u internshipcompass-web.service -n 60
ss -ltn | grep -E ':(14335|5185) '
```

If another program occupies either port, identify it before making changes. If the runtime directory is read-only or sockets are blocked, use the Fedora desktop terminal outside the restricted session. Leave SELinux and the firewall enabled.
