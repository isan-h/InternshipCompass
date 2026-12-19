# Internship Compass — .NET 10 / SQL Server project

A complete, educational ASP.NET Core MVC internship management application. The companies are catalog records, not accounts. Students interact with the catalog, write public or anonymous reviews, discover internships, maintain a private internship tracker, and participate in specialty-specific discussions. Administrators maintain the catalog and moderate content.

The UI is an original indigo-and-white dashboard and catalog design inspired by the provided references, not a copy of their interfaces. The sample companies, reviews and internships are fictional and labeled as demo material.

## 1. Install the prerequisites (Windows)

- .NET **10 SDK** (use the latest servicing update): https://dotnet.microsoft.com/download/dotnet/10.0
- An IDE that supports .NET 10, such as Visual Studio with the **ASP.NET and web development** workload, or VS Code with C# Dev Kit.
- SQL Server Express with LocalDB, or an accessible SQL Server instance. SQL Server Management Studio (SSMS) is useful but not required.

Check your installation from PowerShell:

```powershell
dotnet --list-sdks
```

You should see a 10.0.x SDK. For LocalDB, you may also check:

```powershell
sqllocaldb info
```

## 2. Extract and open the project

Extract the archive into a normal writable directory, such as Documents. Open **InternshipCompass.sln** in Visual Studio, or open the extracted directory in VS Code.

The solution contains the main web application and an optional integration test executable. You do **not** need to create another MVC project or copy each file manually.

From a terminal opened in the extracted folder:

```powershell
dotnet restore
dotnet build
cd InternshipCompass
```

Set the web project as the startup project if using Visual Studio.

## 3. Connect to SQL Server

The default connection string in the web project's `appsettings.json` targets Windows SQL Server LocalDB:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=(localdb)\\MSSQLLocalDB;Database=InternshipCompass;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True"
  }
}
```

If your SQL Server is the SQLEXPRESS instance, instead set a local development secret:

```powershell
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=.\SQLEXPRESS;Database=InternshipCompass;Trusted_Connection=True;TrustServerCertificate=True"
```

If using another server, substitute its instance name. For SQL authentication, set the connection string in user secrets rather than committing credentials. LocalDB is Windows-only. On Linux/macOS, connect to a reachable SQL Server instance. The development setting TrustServerCertificate=True is for a local development environment; configure valid SQL Server TLS certificates in production.

The database must be reachable and the configured account must have permission to create or migrate the database for the first run. The application uses SQL Server through Entity Framework Core 10 and automatically applies the included initial migration on startup. The included SQL script is an optional alternative to review/apply the schema in SSMS; the startup seeder creates roles, fields and optional demo records separately.

## 4. Configure a moderator account

Companies never receive accounts. Students register through the website. The administrator is seeded only if you explicitly configure an email and a strong password. Run these commands from the **InternshipCompass web project directory** (replace the example email and password with your own values):

```powershell
dotnet user-secrets set "Admin:Email" "moderator@example.com"
dotnet user-secrets set "Admin:Password" "REPLACE-WITH-your-unique-strong-password!9"
```

Do not use example credentials in a shared or deployed system. The chosen password must satisfy the Identity rules (at least 8 characters, uppercase and lowercase letters, a number and a symbol). The initial administrator account is created once; changing the configuration later does not change its password or promote an existing student account.

If you want to start with real data instead of examples, set this before the first startup:

```powershell
dotnet user-secrets set "Seed:DemoData" "false"
```

Changing this setting later does not delete previously seeded demo rows. Start with a separate new database when moving from the demo to real records.

## 5. Run

```powershell
dotnet dev-certs https --trust
dotnet run
```

Open **https://localhost:7185** (or the URL printed by the terminal). You may also choose the project launch profile in Visual Studio and press F5.

The first run applies the database migration, seeds fields and roles, and populates the demo catalog unless disabled.

### Try the student workflow

1. Choose Create account and register a student. You will be taken to My profile.
2. Select a preferred specialty, location, work mode and skills.
3. In Internships, try filtering by city, field, internship type, duration, compensation and work mode. Open a listing to see its compatibility explanation.
4. Save a listing to My journey. Change its status to Applied, Interview, Accepted, InProgress and finally Completed as appropriate. Add private notes and journal entries.
5. From the completed internship, open the review form. Choose relevant details, score all seven criteria, add advantages and disadvantages, technologies, and a Reality Gap. Optional proof: redacted PDF/JPG/PNG, at most 5 MB.
6. Check My reviews. The new submission is pending until a moderator publishes it. Withdraw a review to remove it from public display and delete its proof.
7. In Community, create a question, experience, technical discussion, resource, advice or template post. Add replies and explore specialty and company filters.

### Try the moderator workflow

1. Sign out; sign in using the administrator email and password you configured.
2. Open Administration. Add/edit companies and internships, deactivate expired listings, and add fields. Listings can include an external application URL.
3. Open Review moderation, inspect the review and any proof privately, set the publication status and the verification decision.
4. Sign in as a student or visit as a guest to confirm the review appears publicly, with the author name hidden if anonymity was requested and a verified badge if proof was accepted.
5. To publish a company response, obtain and independently confirm an authorized company representative's response off-platform, then enter it through the moderator review screen. There is no company login or impersonation.
6. Hide or restore inappropriate community posts and comments.

## 6. Architecture and files

```text
InternshipCompass.sln
InternshipCompass/
  InternshipCompass.csproj
  Program.cs                    Dependency injection, Identity, SQL Server, MVC
  appsettings.json              Development defaults
  Properties/launchSettings.json
  Data/
    AppDbContext.cs             EF Core relationships and constraints
    DesignTimeDbContextFactory.cs
    SeedData.cs                 Roles, specialties, optional demo catalog
    Migrations/                 Initial SQL Server migration and snapshot
  Models/
    Entities.cs                 EF Core entities and enums
    Inputs.cs                   Validated input models and view models
  Services/
    MatchService.cs             Weighted compatibility scoring
  Controllers/
    AccountController.cs        Registration, login, profile, logout
    HomeController.cs           Dashboard
    CompaniesController.cs      Catalog, details, reviews and filters
    InternshipsController.cs    Discovery, filters, scoring
    ReviewsController.cs        Submit, track, withdraw and optional proof
    JourneyController.cs        Application tracking and journal
    CommunityController.cs      Discussions and replies
    AdminController.cs          Catalog, listings, proof and moderation
  Views/                        Razor HTML, reusable cards and forms
  wwwroot/css/site.css          Original responsive visual theme
InternshipCompass.Tests/
  SmokeTests.cs                 Integration test executable (SQLite test DB)
  InternshipCompass.Tests.csproj
InitialCreate.sql               Idempotent SQL Server schema script
InternshipCompass-Setup.md      This guide
```

### Relationships

- ApplicationUser (Identity) 1—many Review, Application, CommunityPost, CommunityComment
- InternshipField 1—many Internship, Review, CommunityPost
- Company 1—many Internship, Review, CommunityPost (company link optional for posts)
- Review 1—0/1 ReviewProof (private table)
- Internship 1—many Application (unique per student and internship)
- Application 1—many JournalEntry (private)
- CommunityPost 1—many CommunityComment

**Do not** make Company inherit from IdentityUser. It has no password, login, role or company-account table. Admin and Student are the only platform roles.

### A — Reviews and transparency

Company cards show descriptions, departments, technologies, industry, city, review count and the average rating. The detail page includes averages of the seven criteria and all matching published reviews. The arithmetic overall rating uses each criterion equally.

```text
Overall = (environment + supervision + learning + tasks
           + compensation satisfaction + workload satisfaction
           + recruitment) / 7
```

Internship fields, city, type, length, difficulty, compensation and tools provide additional context. The Reality Gap pairs promises with actual experience. Proof submissions are stored separately in SQL Server and are only downloadable by authorized admins. Anonymous means anonymous to public readers, not to moderators.

### B — Internship discovery

The matching service uses a transparent weighted score rather than a machine learning model:

| Component | Weight | Calculation |
|---|---:|---|
| Skills | 50 | Matched required skill tokens / required skill tokens |
| Field and interests | 25 | Exact primary field or interest matches field name |
| Work mode | 15 | Preferred mode equals listing mode |
| Location | 10 | Same preferred city or remote listing |

It compares comma-separated tokens case-insensitively and normalizes across supplied preferences. Example: 3/4 required skills, same field, same mode, different city gives 37.5 + 25 + 15 + 0 = 77.5%, shown as 78%. Missing criteria are excluded; if there are no scorable preferences, no percentage is shown. Scores are preference estimates, not a hiring prediction.

### C — Journey tracking and reflection (added to connect the requested modules)

The tracker lets students save internships, privately record application stages, write a journal during the internship, and move directly into a review after marking the internship complete. No application is sent automatically to any company; "Apply externally" uses the listing's URL.

### D — Student community

The community supports specialty-specific discussions, optional company associations, questions, experiences, technical problems, advice, resource links and report templates (text or shared links). It supports threaded discussions in the sense of one post with replies (not nested replies), and moderation by admins. There is no direct messaging or group chat.

## 7. If you want to develop it progressively

The supplied project is already assembled. Use this sequence to study or re-create it without breaking dependencies:

1. Read `Program.cs`, `Models/Entities.cs` and `Data/AppDbContext.cs`. Understand EF relationships and Identity.
2. Run SQL Server migration and seeding.
3. Read `AccountController` and Account views. Register a student and set preferences.
4. Study `CompaniesController`, company views and the reusable company card.
5. Add the review flow: input model, controller, views, verification and admin moderation.
6. Study `InternshipsController` and `MatchService`; adjust weights if desired.
7. Read Journey controller/views and connect an internship to a final review.
8. Study Community controller/views and admin community moderation.
9. Customize the design in `wwwroot/css/site.css`.
10. Run the integration checks below before and after changes.

For later database model changes, use EF migrations rather than editing the SQL script by hand:

```powershell
# Only if not already installed:
dotnet tool install --global dotnet-ef --version 10.0.16
# From the web project:
dotnet ef migrations add YourChangeName
dotnet ef database update
```

## 8. Test the project

From the extracted solution directory:

```powershell
dotnet build
dotnet run --project InternshipCompass.Tests
```

The smoke checks exercise app routes, CSRF protection, registration, profile matching, search filters, private journey ownership, review submission and invalid ratings, private proof authorization, publication and anonymity, company responses, community moderation, and catalog creation. They use a separate ephemeral SQLite database only in the test project; the real web application always uses SQL Server. No student or company data is stored by the tests.

Validation: the solution compiled with zero errors and zero NuGet warnings, and the integration suite passed 29 checks. The SQL Server migration was generated, its SQL script reviewed, and EF reported no pending model changes. An actual SQL Server service was not available in the authoring environment, so database startup against your own instance remains the final environment-specific check.

## 9. Common setup problems

- **“Unable to connect to SQL Server”**: verify the instance name and whether it is running, test the connection in SSMS, and check permissions and certificate settings.
- **“No .NET SDKs were found”**: install the .NET 10 SDK (not merely the runtime).
- **LocalDB not recognized**: install SQL Server Express LocalDB or use an instance/connection string available on your machine.
- **Migration error or existing unrelated database**: choose a fresh database name. Do not delete any important database to troubleshoot.
- **No admin navigation**: configure the two admin secrets before restarting, then sign in using the seeded admin account.
- **No compatibility percentage**: configure at least one scorable preference in My profile.
- **No public review**: publish it through the moderator view; a proof upload is not automatic verification.

## 10. Before a real-world deployment

This is an intermediate-level functional project, not a production-certified service. Set up verified email and account recovery, secure production TLS, database backups and migration deployment, durable data-protection keys, strong admin MFA, review-abuse reporting/rate limits, a real moderation and appeals policy, consent and retention/deletion policies, proof malware scanning, and secure access/audit logs for administrators. Review local privacy law and protect any personal information in internship evidence. Remove demo data by using a clean database with demo seeding disabled; do not publish invented reviews as real ones. The proof signature check only looks at the start of the file; it cannot establish authenticity or malware safety. The supplied app never scrapes job sites or automatically sends applications; administrators curate listings and provide appropriate verified external links.

## References

- Microsoft: ASP.NET Core Identity model customization — https://learn.microsoft.com/en-us/aspnet/core/security/authentication/customize-identity-model?view=aspnetcore-10.0
- Microsoft: EF Core SQL Server provider — https://learn.microsoft.com/en-us/ef/core/providers/sql-server/
- Microsoft: ASP.NET Core MVC — https://learn.microsoft.com/en-us/dotnet/architecture/modern-web-apps-azure/develop-asp-net-core-mvc-apps
