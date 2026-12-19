using InternshipCompass.Data;
using InternshipCompass.Models;
using InternshipCompass.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
namespace InternshipCompass.Controllers;
public class HomeController(AppDbContext db, UserManager<ApplicationUser> users, MatchService match) : Controller
{
    public async Task<IActionResult> Index()
    {
        var student = User.IsInRole("Student") ? await users.GetUserAsync(User) : null;
        List<Application> applications = student is null ? [] : await db.Applications.AsNoTracking().Include(x=>x.Internship).ThenInclude(x=>x.Company).Where(x=>x.StudentId==student.Id).OrderByDescending(x=>x.UpdatedAt).Take(4).ToListAsync();
        var companies = await db.Companies.AsNoTracking().Include(x=>x.Reviews.Where(r=>r.Status==ReviewStatus.Published)).OrderBy(x=>x.Name).Take(6).ToListAsync();
        var jobs = await db.Internships.AsNoTracking().Include(x=>x.Company).Include(x=>x.Field).Where(x=>x.IsActive && (x.Deadline==null || x.Deadline>=DateTime.UtcNow.Date)).ToListAsync();
        return View(new DashboardModel(companies.Select(c=>new CompanyCard(c,c.Reviews.Count,c.Reviews.Count>0?c.Reviews.Average(r=>r.Overall):null)).ToList(),jobs.Select(j=>new JobCard(j,match.Score(student,j))).OrderByDescending(x=>x.Match?.Score??-1).ThenBy(x=>x.Job.Title).Take(3).ToList(), applications,student,await db.Companies.CountAsync(),await db.Fields.CountAsync(),await db.Reviews.CountAsync(x=>x.Status==ReviewStatus.Published)));
    }
    public IActionResult Error() => View();
}
