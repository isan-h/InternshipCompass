using InternshipCompass.Data;
using InternshipCompass.Models;
using InternshipCompass.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
namespace InternshipCompass.Controllers;
public class InternshipsController(AppDbContext db,UserManager<ApplicationUser> users,MatchService match) : Controller
{
    public async Task<IActionResult> Index(string? q,string? city,int? fieldId,WorkMode? mode,InternshipType? type,int? duration,CompensationKind? compensation,string? sort)
    {
        var query=db.Internships.AsNoTracking().Include(j=>j.Company).Include(j=>j.Field).Where(j=>j.IsActive&&(j.Deadline==null||j.Deadline>=DateTime.UtcNow.Date));
        if(!string.IsNullOrWhiteSpace(q)) query=query.Where(j=>j.Title.Contains(q)||j.Company.Name.Contains(q)||j.Skills.Contains(q)||j.Description.Contains(q));
        if(!string.IsNullOrWhiteSpace(city)) query=query.Where(j=>j.City==city);
        if(fieldId.HasValue) query=query.Where(j=>j.FieldId==fieldId);
        if(mode.HasValue) query=query.Where(j=>j.Mode==mode);
        if(type.HasValue) query=query.Where(j=>j.Type==type);
        if(duration.HasValue) query=query.Where(j=>j.DurationMonths==duration);
        if(compensation.HasValue) query=query.Where(j=>j.Compensation==compensation);
        var user=User.IsInRole("Student")?await users.GetUserAsync(User):null;
        var cards=(await query.ToListAsync()).Select(j=>new JobCard(j,match.Score(user,j)));
        ViewBag.Sort=sort; ViewBag.Query=q; ViewBag.Mode=mode; ViewBag.Type=type; ViewBag.Duration=duration; ViewBag.Compensation=compensation;
        ViewBag.Fields=new SelectList(await db.Fields.OrderBy(f=>f.Name).ToListAsync(),"Id","Name",fieldId);
        ViewBag.Cities=new SelectList(await db.Internships.Where(j=>j.IsActive).Select(j=>j.City).Distinct().OrderBy(x=>x).ToListAsync(),city);
        return View(sort=="deadline"?cards.OrderBy(x=>x.Job.Deadline??DateTime.MaxValue).ToList():cards.OrderByDescending(x=>x.Match?.Score??-1).ThenBy(x=>x.Job.Title).ToList());
    }
    public async Task<IActionResult> Details(int id)
    {
        var job=await db.Internships.AsNoTracking().Include(j=>j.Company).Include(j=>j.Field).FirstOrDefaultAsync(j=>j.Id==id);
        if(job is null) return NotFound();
        var user=User.IsInRole("Student")?await users.GetUserAsync(User):null;
        ViewBag.Tracked=user is not null&&await db.Applications.AnyAsync(x=>x.StudentId==user.Id&&x.InternshipId==id);
        return View(new JobCard(job,match.Score(user,job)));
    }
}
