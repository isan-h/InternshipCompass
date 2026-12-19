using InternshipCompass.Data;
using InternshipCompass.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
namespace InternshipCompass.Controllers;
[Authorize(Roles="Admin")]
public class AdminController(AppDbContext db) : Controller
{
    public async Task<IActionResult> Index() => View(new AdminModel(
        await db.Companies.AsNoTracking().OrderBy(c=>c.Name).ToListAsync(),
        await db.Internships.AsNoTracking().Include(j=>j.Company).OrderBy(j=>j.Title).ToListAsync(),
        await db.Reviews.AsNoTracking().Include(r=>r.Company).Include(r=>r.Student).Include(r=>r.Field).OrderByDescending(r=>r.CreatedAt).ToListAsync(),
        await db.Posts.AsNoTracking().Include(p=>p.Student).Include(p=>p.Field).OrderByDescending(p=>p.CreatedAt).ToListAsync(),
        await db.Comments.AsNoTracking().Include(c=>c.Student).Include(c=>c.Post).OrderByDescending(c=>c.CreatedAt).ToListAsync(),
        await db.Fields.AsNoTracking().OrderBy(f=>f.Name).ToListAsync()));
    [HttpGet] public async Task<IActionResult> CompanyForm(int? id)
    {
        if(!id.HasValue)return View(new CompanyInput());
        var c=await db.Companies.FindAsync(id.Value);
        return c is null?NotFound():View(new CompanyInput{Id=c.Id,Name=c.Name,City=c.City,Industry=c.Industry,Description=c.Description,Departments=c.Departments,Technologies=c.Technologies,Website=c.Website});
    }
    [HttpPost] public async Task<IActionResult> CompanyForm(CompanyInput input)
    {
        if(ModelState.IsValid && await db.Companies.AnyAsync(c=>c.Id!=input.Id&&c.Name==input.Name.Trim()&&c.City==input.City.Trim()))ModelState.AddModelError(nameof(input.Name),"That company already exists in this city.");
        if(!ModelState.IsValid)return View(input);
        Company? c=input.Id==0?new Company():await db.Companies.FindAsync(input.Id);
        if(c is null)return NotFound();
        c.Name=input.Name.Trim();c.City=input.City.Trim();c.Industry=input.Industry.Trim();c.Description=input.Description;c.Departments=input.Departments;c.Technologies=input.Technologies??"";c.Website=input.Website;
        if(input.Id==0)db.Companies.Add(c);
        await db.SaveChangesAsync();TempData["Success"]="Company saved.";return RedirectToAction(nameof(Index));
    }
    [HttpGet] public async Task<IActionResult> InternshipForm(int? id)
    {
        await OptionsAsync();
        if(!id.HasValue)return View(new InternshipInput());
        var j=await db.Internships.FindAsync(id.Value);
        return j is null?NotFound():View(new InternshipInput {Id=j.Id,CompanyId=j.CompanyId,FieldId=j.FieldId,Title=j.Title,Description=j.Description,City=j.City,Skills=j.Skills,Mode=j.Mode,Type=j.Type,DurationMonths=j.DurationMonths,Compensation=j.Compensation,Deadline=j.Deadline,ApplicationUrl=j.ApplicationUrl,IsActive=j.IsActive});
    }
    [HttpPost] public async Task<IActionResult> InternshipForm(InternshipInput input)
    {
        await OptionsAsync();
        if(!await db.Companies.AnyAsync(c=>c.Id==input.CompanyId))ModelState.AddModelError(nameof(input.CompanyId),"Choose a company.");
        if(!await db.Fields.AnyAsync(f=>f.Id==input.FieldId))ModelState.AddModelError(nameof(input.FieldId),"Choose a valid field.");
        if(!ModelState.IsValid)return View(input);
        Internship? j=input.Id==0?new Internship():await db.Internships.FindAsync(input.Id);
        if(j is null)return NotFound();
        j.CompanyId=input.CompanyId;j.FieldId=input.FieldId;j.Title=input.Title;j.Description=input.Description;j.City=input.City;j.Skills=input.Skills??"";j.Mode=input.Mode;j.Type=input.Type;j.DurationMonths=input.DurationMonths;j.Compensation=input.Compensation;j.Deadline=input.Deadline;j.ApplicationUrl=input.ApplicationUrl;j.IsActive=input.IsActive;
        if(input.Id==0)db.Internships.Add(j);
        await db.SaveChangesAsync();TempData["Success"]="Internship saved.";return RedirectToAction(nameof(Index));
    }
    [HttpPost] public async Task<IActionResult> AddField(string? name,string? description)
    {
        if(string.IsNullOrWhiteSpace(name)||name.Length>80||description?.Length>250||await db.Fields.AnyAsync(f=>f.Name==name.Trim())){TempData["Error"]="Choose a unique field name (up to 80 characters) and description up to 250 characters.";return RedirectToAction(nameof(Index));}
        db.Fields.Add(new InternshipField{Name=name.Trim(),Description=description??""});await db.SaveChangesAsync();return RedirectToAction(nameof(Index));
    }
    [HttpGet] public async Task<IActionResult> Review(int id)
    {
        var r=await db.Reviews.AsNoTracking().Include(x=>x.Company).Include(x=>x.Student).Include(x=>x.Field).FirstOrDefaultAsync(x=>x.Id==id);
        if(r is null)return NotFound();
        ViewBag.HasProof=await db.ReviewProofs.AnyAsync(p=>p.ReviewId==id);
        return View(r);
    }
    [HttpGet] public async Task<IActionResult> Proof(int id)
    {
        var p=await db.ReviewProofs.AsNoTracking().FirstOrDefaultAsync(x=>x.ReviewId==id);
        if(p is null)return NotFound();
        var ext=p.ContentType=="application/pdf"?".pdf":p.ContentType=="image/png"?".png":".jpg";
        Response.Headers.CacheControl="no-store";
        Response.Headers["X-Content-Type-Options"]="nosniff";
        return File(p.Bytes,"application/octet-stream","internship-proof-"+id+ext);
    }
    [HttpPost] public async Task<IActionResult> Moderate(int id,ReviewStatus status,ProofStatus verification)
    {
        var r=await db.Reviews.Include(x=>x.Proof).FirstOrDefaultAsync(x=>x.Id==id);
        if(r is null)return NotFound();
        if(!ModelState.IsValid||r.Status==ReviewStatus.Withdrawn||status is not(ReviewStatus.Pending or ReviewStatus.Published or ReviewStatus.Rejected)||!Enum.IsDefined(verification)
           ||(verification is ProofStatus.Verified or ProofStatus.Pending or ProofStatus.Rejected)&&r.Proof is null)
        {TempData["Error"]="Invalid moderation choice, missing proof, or withdrawn review.";return RedirectToAction(nameof(Review),new{id});}
        r.Status=status;r.Verification=verification;
        // Retain proof privately for moderator audit until withdrawal or explicit reset.
        if(r.Proof is not null&&verification==ProofStatus.NotSubmitted)db.ReviewProofs.Remove(r.Proof);
        await db.SaveChangesAsync();TempData["Success"]="Moderation saved.";return RedirectToAction(nameof(Review),new{id});
    }
    [HttpPost] public async Task<IActionResult> Respond(int id,string? response,bool confirmed)
    {
        var r=await db.Reviews.FindAsync(id);
        if(r is null)return NotFound();
        if(r.Status!=ReviewStatus.Published||!confirmed||string.IsNullOrWhiteSpace(response)||response.Length>1200)
        {TempData["Error"]="A published review, verified off-platform company representative and response up to 1,200 characters are required.";return RedirectToAction(nameof(Review),new{id});}
        r.CompanyResponse=response.Trim();r.ResponseAt=DateTime.UtcNow;await db.SaveChangesAsync();
        TempData["Success"]="Company response published by moderation team.";return RedirectToAction(nameof(Review),new{id});
    }
    [HttpPost] public async Task<IActionResult> HidePost(int id,bool hidden)
    {
        var p=await db.Posts.FindAsync(id);if(p is null)return NotFound();
        p.IsHidden=hidden;await db.SaveChangesAsync();return RedirectToAction(nameof(Index));
    }
    [HttpPost] public async Task<IActionResult> HideComment(int id,bool hidden)
    {
        var c=await db.Comments.FindAsync(id);if(c is null)return NotFound();
        c.IsHidden=hidden;await db.SaveChangesAsync();return RedirectToAction(nameof(Index));
    }
    private async Task OptionsAsync()
    {
        ViewBag.Fields=new SelectList(await db.Fields.OrderBy(f=>f.Name).ToListAsync(),"Id","Name");
        ViewBag.Companies=new SelectList(await db.Companies.OrderBy(c=>c.Name).ToListAsync(),"Id","Name");
    }
}
