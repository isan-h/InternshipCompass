using InternshipCompass.Data;
using InternshipCompass.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
namespace InternshipCompass.Controllers;
[Authorize(Roles="Student")]
public class JourneyController(AppDbContext db,UserManager<ApplicationUser> users) : Controller
{
    private string StudentId=>users.GetUserId(User)!;
    public async Task<IActionResult> Index() => View(await db.Applications.AsNoTracking().Include(a=>a.Internship).ThenInclude(j=>j.Company).Where(a=>a.StudentId==StudentId).OrderByDescending(a=>a.UpdatedAt).ToListAsync());
    [HttpPost] public async Task<IActionResult> Save(int internshipId)
    {
        var existing=await db.Applications.FirstOrDefaultAsync(a=>a.StudentId==StudentId&&a.InternshipId==internshipId);
        if(existing is not null) return RedirectToAction(nameof(Details),new {id=existing.Id});
        if(!await db.Internships.AnyAsync(j=>j.Id==internshipId&&j.IsActive&&(j.Deadline==null||j.Deadline>=DateTime.UtcNow.Date))) return NotFound();
        var app=new Application{StudentId=StudentId,InternshipId=internshipId,Status=ApplicationStatus.Saved};
        db.Applications.Add(app);
        try { await db.SaveChangesAsync(); } catch(DbUpdateException) { db.Entry(app).State=EntityState.Detached; existing=await db.Applications.FirstOrDefaultAsync(a=>a.StudentId==StudentId&&a.InternshipId==internshipId); if(existing is null) throw; return RedirectToAction(nameof(Details),new{id=existing.Id}); }
        return RedirectToAction(nameof(Details),new{id=app.Id});
    }
    public async Task<IActionResult> Details(int id)
    {
        var app=await db.Applications.AsNoTracking().Include(a=>a.Internship).ThenInclude(j=>j.Company).Include(a=>a.Entries).FirstOrDefaultAsync(a=>a.Id==id&&a.StudentId==StudentId);
        return app is null?NotFound():View(app);
    }
    [HttpPost] public async Task<IActionResult> Update(StatusInput input)
    {
        var app=await db.Applications.FirstOrDefaultAsync(a=>a.Id==input.Id&&a.StudentId==StudentId);
        if(app is null)return NotFound();
        if(!ModelState.IsValid){TempData["Error"]="Choose a valid status and use at most 1,200 characters for notes.";return RedirectToAction(nameof(Details),new{id=input.Id});}
        app.Status=input.Status;app.Notes=input.Notes;app.UpdatedAt=DateTime.UtcNow;
        await db.SaveChangesAsync(); TempData["Success"]="Journey updated.";
        return RedirectToAction(nameof(Details),new{id=input.Id});
    }
    [HttpPost] public async Task<IActionResult> AddEntry(JournalInput input)
    {
        var app=await db.Applications.FirstOrDefaultAsync(a=>a.Id==input.ApplicationId&&a.StudentId==StudentId);
        if(app is null)return NotFound();
        if(!ModelState.IsValid){TempData["Error"]="Enter a journal note of up to 1,000 characters.";return RedirectToAction(nameof(Details),new{id=input.ApplicationId});}
        db.JournalEntries.Add(new JournalEntry{ApplicationId=app.Id,Content=input.Content});app.UpdatedAt=DateTime.UtcNow;
        await db.SaveChangesAsync();return RedirectToAction(nameof(Details),new{id=app.Id});
    }
}
