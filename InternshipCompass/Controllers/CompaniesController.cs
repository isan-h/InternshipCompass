using InternshipCompass.Data;
using InternshipCompass.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
namespace InternshipCompass.Controllers;
public class CompaniesController(AppDbContext db) : Controller
{
    public async Task<IActionResult> Index(string? q, string? city, string? industry, int? fieldId, InternshipType? type, int? duration)
    {
        var query=db.Companies.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(q)) query=query.Where(c=>c.Name.Contains(q)||c.Description.Contains(q)||c.Technologies.Contains(q)||c.Departments.Contains(q));
        if (!string.IsNullOrWhiteSpace(city)) query=query.Where(c=>c.City==city);
        if (!string.IsNullOrWhiteSpace(industry)) query=query.Where(c=>c.Industry==industry);
        if (fieldId.HasValue || type.HasValue || duration.HasValue)
            query=query.Where(c=>c.Internships.Any(j=>(!fieldId.HasValue||j.FieldId==fieldId)&&(!type.HasValue||j.Type==type)&&(!duration.HasValue||j.DurationMonths==duration))
                ||c.Reviews.Any(r=>r.Status==ReviewStatus.Published&&(!fieldId.HasValue||r.FieldId==fieldId)&&(!type.HasValue||r.Type==type)&&(!duration.HasValue||r.DurationMonths==duration)));
        var companies=await query.Include(c=>c.Reviews.Where(r=>r.Status==ReviewStatus.Published)).OrderBy(c=>c.Name).ToListAsync();
        ViewBag.Fields=new SelectList(await db.Fields.OrderBy(f=>f.Name).ToListAsync(),"Id","Name",fieldId);
        ViewBag.Cities=new SelectList(await db.Companies.Select(c=>c.City).Distinct().OrderBy(x=>x).ToListAsync(),city);
        ViewBag.Industries=new SelectList(await db.Companies.Select(c=>c.Industry).Distinct().OrderBy(x=>x).ToListAsync(),industry);
        ViewBag.Query=q; ViewBag.Type=type; ViewBag.Duration=duration;
        return View(companies.Select(c=>new CompanyCard(c,c.Reviews.Count,c.Reviews.Count>0?c.Reviews.Average(r=>r.Overall):null)).ToList());
    }
    public async Task<IActionResult> Details(int id,int? fieldId,string? city,InternshipType? type,int? duration,bool verified=false)
    {
        var company=await db.Companies.AsNoTracking().FirstOrDefaultAsync(c=>c.Id==id);
        if(company is null) return NotFound();
        var query=db.Reviews.AsNoTracking().Include(r=>r.Field).Include(r=>r.Student).Where(r=>r.CompanyId==id && r.Status==ReviewStatus.Published);
        if(fieldId.HasValue) query=query.Where(r=>r.FieldId==fieldId);
        if(!string.IsNullOrWhiteSpace(city)) query=query.Where(r=>r.City==city);
        if(type.HasValue) query=query.Where(r=>r.Type==type);
        if(duration.HasValue) query=query.Where(r=>r.DurationMonths==duration);
        if(verified) query=query.Where(r=>r.Verification==ProofStatus.Verified);
        var reviews=await query.OrderByDescending(r=>r.CreatedAt).ToListAsync();
        var jobs=await db.Internships.AsNoTracking().Include(j=>j.Company).Include(j=>j.Field).Where(j=>j.CompanyId==id&&j.IsActive&&(j.Deadline==null||j.Deadline>=DateTime.UtcNow.Date)).ToListAsync();
        ViewBag.Fields=new SelectList(await db.Fields.OrderBy(f=>f.Name).ToListAsync(),"Id","Name",fieldId);
        ViewBag.Cities=new SelectList(await db.Reviews.Where(r=>r.CompanyId==id&&r.Status==ReviewStatus.Published).Select(r=>r.City).Distinct().ToListAsync(),city);
        ViewBag.Type=type; ViewBag.Duration=duration; ViewBag.Verified=verified;
        return View(new CompanyDetails(company,reviews,jobs));
    }
}
