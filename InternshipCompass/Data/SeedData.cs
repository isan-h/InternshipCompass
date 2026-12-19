using InternshipCompass.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace InternshipCompass.Data;
public static class SeedData
{
    public static async Task InitializeAsync(IServiceProvider services, IConfiguration configuration)
    {
        var db = services.GetRequiredService<AppDbContext>();
        var users = services.GetRequiredService<UserManager<ApplicationUser>>();
        var roles = services.GetRequiredService<RoleManager<IdentityRole>>();
        if (db.Database.IsSqlServer()) await db.Database.MigrateAsync();
        else await db.Database.EnsureCreatedAsync(); // isolated test provider only
        foreach (var name in new[] { "Student", "Admin" })
            if (!await roles.RoleExistsAsync(name)) Ensure(await roles.CreateAsync(new IdentityRole(name)));
        var email = configuration["Admin:Email"];
        var password = configuration["Admin:Password"];
        if (!string.IsNullOrWhiteSpace(email) && !string.IsNullOrWhiteSpace(password))
        {
            var admin = await users.FindByEmailAsync(email);
            if (admin is null)
            {
                admin = new ApplicationUser { UserName = email, Email = email, DisplayName = "Platform admin" };
                Ensure(await users.CreateAsync(admin, password));
                Ensure(await users.AddToRoleAsync(admin, "Admin"));
            }
            else if (!await users.IsInRoleAsync(admin, "Admin"))
                throw new InvalidOperationException("Configured admin email belongs to an existing non-admin account. Choose a new admin email.");
        }
        string[] names = ["Web development", "Artificial intelligence", "Cybersecurity", "Data science", "Management", "UI/UX design", "Cloud & DevOps", "Finance", "Marketing", "Engineering", "Human resources", "Other"];
        foreach (var name in names)
            if (!await db.Fields.AnyAsync(x => x.Name == name)) db.Fields.Add(new InternshipField { Name = name, Description = $"Internships and discussions in {name}." });
        await db.SaveChangesAsync();
        if (!configuration.GetValue<bool>("Seed:DemoData") || await db.Companies.AnyAsync()) return;
        var fields = await db.Fields.ToDictionaryAsync(x => x.Name, x => x.Id);
        var companies = new Company[]
        {
            new() { Name="Atlas Digital Studio", Industry="Software & consulting", City="Marrakech", Description="A fictional digital studio working on business applications, web platforms and accessible interfaces.", Departments="Engineering, Product, Design", Technologies="C#, ASP.NET Core, React, SQL Server, Git", IsDemo=true },
            new() { Name="Nova Intelligence Lab", Industry="Data & AI", City="Casablanca", Description="A fictional research-oriented team exploring data products, applied machine learning and analytics.", Departments="Data science, Research, Analytics", Technologies="Python, SQL, TensorFlow, Power BI", IsDemo=true },
            new() { Name="Cedar Shield Technologies", Industry="Cybersecurity", City="Rabat", Description="A fictional technology company focused on security assessments, secure development and cloud infrastructure.", Departments="Security, Cloud, Infrastructure", Technologies="Linux, Networking, Python, Azure", IsDemo=true },
            new() { Name="Mosaic Creative", Industry="Design & marketing", City="Tangier", Description="A fictional design studio developing digital experiences and brand campaigns for small businesses.", Departments="Design, Marketing, Strategy", Technologies="Figma, Analytics, HTML, CSS", IsDemo=true },
            new() { Name="Horizon Operations", Industry="Business services", City="Casablanca", Description="A fictional operations team supporting project planning, business process improvement and reporting.", Departments="Management, Finance, Operations", Technologies="Excel, Power BI, Jira", IsDemo=true },
            new() { Name="Orbit Cloud Systems", Industry="Cloud technology", City="Rabat", Description="A fictional engineering team building cloud infrastructure and deployment workflows.", Departments="DevOps, Engineering, Support", Technologies="Docker, Azure, Git, Linux", IsDemo=true }
        };
        db.Companies.AddRange(companies);
        await db.SaveChangesAsync();
        Internship[] jobs =
        [
            Job(companies[0], "Full-stack developer intern", "Web development", "Contribute to a student-facing web application with an engineer mentor.", "C#, ASP.NET Core, SQL Server, Git", WorkMode.Hybrid, InternshipType.PFE, 6, CompensationKind.Paid),
            Job(companies[1], "Applied machine learning intern", "Artificial intelligence", "Explore datasets, evaluate models and document experiments.", "Python, SQL, TensorFlow", WorkMode.OnSite, InternshipType.PFE, 6, CompensationKind.Paid),
            Job(companies[2], "Security analyst intern", "Cybersecurity", "Help document risk assessments and security monitoring under supervision.", "Linux, Networking, Python", WorkMode.Hybrid, InternshipType.PFA, 3, CompensationKind.Benefits),
            Job(companies[3], "Product design intern", "UI/UX design", "Create accessible prototypes and assist with usability research.", "Figma, HTML, CSS", WorkMode.Remote, InternshipType.Summer, 2, CompensationKind.Unpaid),
            Job(companies[4], "Business operations intern", "Management", "Support project planning, reporting and process documentation.", "Excel, Power BI", WorkMode.OnSite, InternshipType.PFA, 3, CompensationKind.Paid),
            Job(companies[5], "Cloud engineering intern", "Cloud & DevOps", "Assist in CI/CD workflows and infrastructure documentation.", "Docker, Azure, Git, Linux", WorkMode.Hybrid, InternshipType.PFE, 6, CompensationKind.Paid)
        ];
        db.Internships.AddRange(jobs);
        var demo = new ApplicationUser { UserName="demo-author@internship.invalid", Email="demo-author@internship.invalid", DisplayName="Demo contributor" };
        var existing = await users.FindByEmailAsync(demo.Email);
        if (existing is null) { Ensure(await users.CreateAsync(demo)); Ensure(await users.AddToRoleAsync(demo, "Student")); }
        else demo = existing;
        db.Reviews.AddRange(new Review
        {
            CompanyId=companies[0].Id, FieldId=fields["Web development"], StudentId=demo.Id, Title="A supportive first development experience",
            Experience="Illustrative example: I contributed several small features, attended code reviews and learned how a team works with deadlines.", Pros="Weekly feedback; real features; friendly engineers.", Cons="Some onboarding tasks were repetitive.",
            Promised="Work on a real development project", Reality="Development after a two-week onboarding period.",
            City="Marrakech", Technologies="C#, SQL Server, Git", Type=InternshipType.PFE, DurationMonths=6, Difficulty=Difficulty.Intermediate, Compensation=CompensationKind.Paid, WorkEnvironment=5, Supervision=4, Learning=5, Tasks=4, CompensationRating=3, Workload=4, Recruitment=4, Status=ReviewStatus.Published,
            IsAnonymous=true, IsDemo=true
        }, new Review
        {
            CompanyId=companies[1].Id, FieldId=fields["Data science"], StudentId=demo.Id, Title="Good learning, uneven tasks",
            Experience="Illustrative example: I learned data cleaning and visualization but had less time for model development than expected.", Pros="Interesting datasets and approachable mentors.", Cons="Not enough time on applied models.",
            Promised="Build and deploy a model", Reality="Primarily prepared datasets and explored baseline models.",
            City="Casablanca", Technologies="Python, SQL", Type=InternshipType.PFA, DurationMonths=3, Difficulty=Difficulty.Intermediate, Compensation=CompensationKind.Benefits, WorkEnvironment=4, Supervision=4, Learning=4, Tasks=3, CompensationRating=3, Workload=4, Recruitment=4, Status=ReviewStatus.Published, IsDemo=true
        });
        db.Posts.AddRange(new CommunityPost { StudentId=demo.Id, FieldId=fields["Web development"], Kind=PostKind.Question, Title="What should I prepare for my first .NET interview?", Body="Practice building a small API, explain MVC and review SQL joins. What other topics would you recommend? (Sample discussion)" },
            new CommunityPost { StudentId=demo.Id, FieldId=fields["Management"], Kind=PostKind.Template, Title="Internship report structure", Body="Sample template: introduction, company overview, objectives, tasks and methods, results, lessons learned, conclusion and appendices." });
        await db.SaveChangesAsync();
        Internship Job(Company company, string title, string field, string description, string skills, WorkMode mode, InternshipType type, int duration, CompensationKind compensation) =>
            new() { CompanyId=company.Id, FieldId=fields[field], Title=title, Description=description, Skills=skills, City=company.City, Mode=mode, Type=type, DurationMonths=duration, Compensation=compensation, Deadline=DateTime.UtcNow.Date.AddDays(45), IsDemo=true };
    }
    private static void Ensure(IdentityResult result)
    {
        if (!result.Succeeded) throw new InvalidOperationException(string.Join("; ", result.Errors.Select(e => e.Description)));
    }
}
