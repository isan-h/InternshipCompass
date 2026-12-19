using System.Net;
using System.Text.RegularExpressions;
using InternshipCompass.Data;
using InternshipCompass.Models;
using InternshipCompass.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

internal sealed class TestFactory : WebApplicationFactory<Program>
{
    private readonly SqliteConnection _connection = new("Data Source=:memory:");
    public TestFactory() => _connection.Open();
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureAppConfiguration((_, cfg) => cfg.AddInMemoryCollection(new Dictionary<string,string?>
        {
            ["Admin:Email"]="moderator@example.test", ["Admin:Password"]="TestAdmin!2026", ["Seed:DemoData"]="true", ["Logging:LogLevel:Default"]="Warning", ["Logging:LogLevel:Microsoft.EntityFrameworkCore"]="Warning"
        }));
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<AppDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();
            services.RemoveAll<AppDbContext>();
            services.AddDbContext<AppDbContext>(o=>o.UseSqlite(_connection));
        });
    }
    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if(disposing) _connection.Dispose();
    }
}
internal static class SmokeTests
{
    private static int _asserts;
    private static void Check(bool value,string meaning)
    {
        if(!value)throw new Exception("FAILED: "+meaning);
        _asserts++; Console.WriteLine("PASS "+meaning);
    }
    private static async Task<string> Page(HttpClient c,string path)
    {
        using var r=await c.GetAsync(path);
        if(r.StatusCode!=HttpStatusCode.OK)throw new Exception($"GET {path}: {(int)r.StatusCode} {await r.Content.ReadAsStringAsync()}");
        var html=await r.Content.ReadAsStringAsync();
        var capture=Environment.GetEnvironmentVariable("COMPASS_CAPTURE");
        if(!string.IsNullOrWhiteSpace(capture)&&!path.Contains('?')) { Directory.CreateDirectory(capture); await File.WriteAllTextAsync(Path.Combine(capture,path=="/"?"dashboard.html":path.Trim('/').Replace('/','-')+".html"),html); }
        return html;
    }
    private static string Token(string html)
    {
        var m=Regex.Match(html,"<input[^>]*name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"",RegexOptions.IgnoreCase);
        if(!m.Success)throw new Exception("CSRF token missing.");
        return WebUtility.HtmlDecode(m.Groups[1].Value);
    }
    private static async Task<HttpResponseMessage> Post(HttpClient c,string path,string source,params (string,string)[] fields)
    {
        var values=fields.Select(x=>new KeyValuePair<string,string>(x.Item1,x.Item2)).Append(new("__RequestVerificationToken",Token(await Page(c,source))));
        return await c.PostAsync(path,new FormUrlEncodedContent(values));
    }
    private static async Task<int> Id(TestFactory f,Func<AppDbContext,Task<int>> read)
    {
        await using var scope=f.Services.CreateAsyncScope(); return await read(scope.ServiceProvider.GetRequiredService<AppDbContext>());
    }
    public static async Task Main()
    {
        using var factory=new TestFactory();
        var options=new WebApplicationFactoryClientOptions{AllowAutoRedirect=false, BaseAddress=new Uri("https://localhost")};
        using var guest=factory.CreateClient(options);
        await using(var scope=factory.Services.CreateAsyncScope()) await SeedData.InitializeAsync(scope.ServiceProvider,scope.ServiceProvider.GetRequiredService<IConfiguration>());
        Check((await Page(guest,"/")).Contains("Atlas Digital Studio"),"dashboard renders seeded catalog");
        Check((await Page(guest,"/Companies?city=Marrakech")).Contains("Atlas Digital Studio")&&!(await Page(guest,"/Companies?city=Marrakech")).Contains("Nova Intelligence Lab"),"company city filter");
        Check((await Page(guest,"/Internships?mode=Remote")).Contains("Product design intern"),"internship mode filter");
        int companyId=await Id(factory,db=>db.Companies.Where(x=>x.Name=="Atlas Digital Studio").Select(x=>x.Id).SingleAsync());
        int jobId=await Id(factory,db=>db.Internships.Where(x=>x.Title=="Full-stack developer intern").Select(x=>x.Id).SingleAsync());
        int fieldId=await Id(factory,db=>db.Fields.Where(x=>x.Name=="Web development").Select(x=>x.Id).SingleAsync());
        using var student=factory.CreateClient(options);
        using var reg=await Post(student,"/Account/Register","/Account/Register",("DisplayName","Secret Student"),("Email","student@example.test"),("Password","Student!1234"),("ConfirmPassword","Student!1234"));
        Check(reg.StatusCode==HttpStatusCode.Redirect,"register student");
        using var profile=await Post(student,"/Account/Profile","/Account/Profile",("DisplayName","Secret Student"),("City","Marrakech"),("Skills","c#, ASP.NET Core, SQL Server, Git"),("PreferredFieldId",fieldId.ToString()),("PreferredMode","Hybrid"));
        Check(profile.StatusCode==HttpStatusCode.Redirect,"edit student profile");
        Check((await Page(student,$"/Internships/Details/{jobId}")).Contains("100%"),"weighted match score");
        var testScore=new MatchService().Score(new ApplicationUser{Skills="SQL, Git"},new Internship{Skills="SQL, C#",Field=new(){Name="Web development"}});
        Check(testScore?.Score==50,"missing preference weights normalize");
        using var save=await Post(student,"/Journey/Save",$"/Internships/Details/{jobId}",("internshipId",jobId.ToString()));
        Check(save.StatusCode==HttpStatusCode.Redirect,"save internship");
        int applicationId=await Id(factory,db=>db.Applications.Select(x=>x.Id).SingleAsync());
        using var update=await Post(student,"/Journey/Update",$"/Journey/Details/{applicationId}",("Id",applicationId.ToString()),("Status","Completed"),("Notes","Private note"));
        Check(update.StatusCode==HttpStatusCode.Redirect && (await Page(student,$"/Journey/Details/{applicationId}")).Contains("Internship complete!"),"track completion and review shortcut");
        using var entry=await Post(student,"/Journey/AddEntry",$"/Journey/Details/{applicationId}",("ApplicationId",applicationId.ToString()),("Content","Learned dependency injection"));
        Check(entry.StatusCode==HttpStatusCode.Redirect&&(await Page(student,$"/Journey/Details/{applicationId}")).Contains("Learned dependency injection"),"private journal");
        using var other=factory.CreateClient(options);
        using var otherReg=await Post(other,"/Account/Register","/Account/Register",("DisplayName","Other Student"),("Email","other@example.test"),("Password","Student!1234"),("ConfirmPassword","Student!1234"));
        Check(otherReg.StatusCode==HttpStatusCode.Redirect,"second student registration");
        Check((await other.GetAsync($"/Journey/Details/{applicationId}")).StatusCode==HttpStatusCode.NotFound,"journeys are owner-scoped");
        var data=new Dictionary<string,string>{{"CompanyId",companyId.ToString()},{"FieldId",fieldId.ToString()},{"Title","Private identity test review"},{"Experience","This internship taught me to contribute to real development projects."},{"Pros","Mentorship"},{"Cons","Repetitive tasks"},{"Promised","Development tasks"},{"Reality","Some administrative tasks"},{"City","Marrakech"},{"DurationMonths","6"},{"Type","PFE"},{"Difficulty","Intermediate"},{"Compensation","Paid"},{"WorkEnvironment","4"},{"Supervision","5"},{"Learning","5"},{"Tasks","3"},{"CompensationRating","4"},{"Workload","4"},{"Recruitment","4"},{"IsAnonymous","true"}};
        var invalid=data.Select(x=>(x.Key,x.Key=="WorkEnvironment"?"8":x.Value)).ToArray();
        using var invalidResponse=await Post(student,"/Reviews/Create","/Reviews/Create",invalid);
        Check(invalidResponse.StatusCode==HttpStatusCode.OK&&(await invalidResponse.Content.ReadAsStringAsync()).Contains("between 1 and 5"),"invalid review rating rejected");
        using var multipart=new MultipartFormDataContent();
        foreach(var kv in data)multipart.Add(new StringContent(kv.Value),kv.Key);
        multipart.Add(new StringContent(Token(await Page(student,"/Reviews/Create"))),"__RequestVerificationToken");
        multipart.Add(new ByteArrayContent("%PDF-1.4 sample proof signature only"u8.ToArray()),"Proof","test.pdf");
        using var create=await student.PostAsync("/Reviews/Create",multipart);
        Check(create.StatusCode==HttpStatusCode.Redirect,"review and private proof submitted");
        int reviewId=await Id(factory,db=>db.Reviews.Where(x=>x.Title=="Private identity test review").Select(x=>x.Id).SingleAsync());
        Check(!(await Page(guest,$"/Companies/Details/{companyId}")).Contains("Private identity test review"),"pending reviews are not public");
        Check((await student.GetAsync($"/Admin/Proof/{reviewId}")).StatusCode==HttpStatusCode.Redirect,"student cannot access proof endpoint");
        Check((await guest.GetAsync($"/Admin/Proof/{reviewId}")).StatusCode==HttpStatusCode.Redirect,"guest cannot access proof endpoint");
        using var admin=factory.CreateClient(options);
        using var login=await Post(admin,"/Account/Login","/Account/Login",("Email","moderator@example.test"),("Password","TestAdmin!2026"));
        Check(login.StatusCode==HttpStatusCode.Redirect&&(await Page(admin,"/Admin")).Contains("Platform administration"),"admin login and protected dashboard");
        using var proof=await admin.GetAsync($"/Admin/Proof/{reviewId}");
        Check(proof.StatusCode==HttpStatusCode.OK&&proof.Content.Headers.ContentDisposition?.DispositionType=="attachment","moderator can download proof as attachment");
        using var moderate=await Post(admin,"/Admin/Moderate",$"/Admin/Review/{reviewId}",("id",reviewId.ToString()),("status","Published"),("verification","Verified"));
        Check(moderate.StatusCode==HttpStatusCode.Redirect,"moderate and verify review");
        var published=await Page(guest,$"/Companies/Details/{companyId}?verified=true");
        Check(published.Contains("Private identity test review")&&published.Contains("Anonymous intern")&&published.Contains("Verified internship")&&published.Contains("Reality gap")&&!published.Contains("Secret Student")&&!published.Contains("student@example.test"),"verified review published anonymously with reality gap");
        using var respond=await Post(admin,"/Admin/Respond",$"/Admin/Review/{reviewId}",("id",reviewId.ToString()),("response","Thank you for this helpful feedback."),("confirmed","true"));
        Check(respond.StatusCode==HttpStatusCode.Redirect&&(await Page(guest,$"/Companies/Details/{companyId}")).Contains("Thank you for this helpful feedback."),"moderator publishes company response");
        using var post=await Post(student,"/Community/Create","/Community/Create",("FieldId",fieldId.ToString()),("Kind","Template"),("CompanyId",companyId.ToString()),("Title","Test report template"),("Body","Here are suggestions for your report."),("ResourceUrl","https://example.com/report"));
        Check(post.StatusCode==HttpStatusCode.Redirect,"post in specialty community");
        int postId=await Id(factory,db=>db.Posts.Where(x=>x.Title=="Test report template").Select(x=>x.Id).SingleAsync());
        using var comment=await Post(other,$"/Community/Comment/{postId}",$"/Community/Details/{postId}",("body","Thanks for sharing this."));
        Check(comment.StatusCode==HttpStatusCode.Redirect&&(await Page(guest,$"/Community/Details/{postId}")).Contains("Thanks for sharing this."),"community replies and resource");
        using var hide=await Post(admin,"/Admin/HidePost","/Admin",("id",postId.ToString()),("hidden","true"));
        Check(hide.StatusCode==HttpStatusCode.Redirect&&(await guest.GetAsync($"/Community/Details/{postId}")).StatusCode==HttpStatusCode.NotFound,"community moderation");
        using var withdraw=await Post(student,"/Reviews/Withdraw","/Reviews/Mine",("id",reviewId.ToString()));
        Check(withdraw.StatusCode==HttpStatusCode.Redirect&&!((await Page(guest,$"/Companies/Details/{companyId}")).Contains("Private identity test review"))&&(await admin.GetAsync($"/Admin/Proof/{reviewId}")).StatusCode==HttpStatusCode.NotFound,"review withdrawal removes public content and proof");
        Check((await student.PostAsync("/Journey/Save",new FormUrlEncodedContent(new Dictionary<string,string>{{"internshipId",jobId.ToString()}}))).StatusCode==HttpStatusCode.BadRequest,"CSRF enforced");
        using var addCompany=await Post(admin,"/Admin/CompanyForm","/Admin/CompanyForm",("Name","Integration Test Studio"),("Industry","Technology"),("City","Agadir"),("Description","A test-only company"),("Departments","Engineering"),("Technologies","C#"));
        Check(addCompany.StatusCode==HttpStatusCode.Redirect&&(await Page(guest,"/Companies?q=Integration")).Contains("Integration Test Studio"),"admin creates catalog company");
        var newCompany=await Id(factory,db=>db.Companies.Where(c=>c.Name=="Integration Test Studio").Select(c=>c.Id).SingleAsync());
        using var addJob=await Post(admin,"/Admin/InternshipForm","/Admin/InternshipForm",("CompanyId",newCompany.ToString()),("FieldId",fieldId.ToString()),("Title","Test internship listing"),("Description","Test internship details"),("City","Agadir"),("Mode","Remote"),("Type","PFA"),("DurationMonths","3"),("Compensation","Paid"),("Skills","C#"),("IsActive","true"),("ApplicationUrl","https://example.com/apply"));
        Check(addJob.StatusCode==HttpStatusCode.Redirect&&(await Page(guest,"/Internships?q=Test+internship")).Contains("Test internship listing"),"admin creates opportunity");
        Console.WriteLine($"All {_asserts} smoke checks passed (isolated SQLite database; SQL Server migration tested separately).");
    }
}
