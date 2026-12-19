using InternshipCompass.Data;
using InternshipCompass.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
namespace InternshipCompass.Controllers;
public class CommunityController(AppDbContext db,UserManager<ApplicationUser> users) : Controller
{
    public async Task<IActionResult> Index(string? q,int? fieldId,PostKind? kind,int? companyId)
    {
        var query=db.Posts.AsNoTracking().Include(p=>p.Student).Include(p=>p.Field).Include(p=>p.Company).Include(p=>p.Comments.Where(c=>!c.IsHidden)).Where(p=>!p.IsHidden);
        if(!string.IsNullOrWhiteSpace(q)) query=query.Where(p=>p.Title.Contains(q)||p.Body.Contains(q));
        if(fieldId.HasValue) query=query.Where(p=>p.FieldId==fieldId);
        if(kind.HasValue)query=query.Where(p=>p.Kind==kind);
        if(companyId.HasValue)query=query.Where(p=>p.CompanyId==companyId);
        ViewBag.Fields=new SelectList(await db.Fields.OrderBy(f=>f.Name).ToListAsync(),"Id","Name",fieldId);
        ViewBag.Companies=new SelectList(await db.Companies.OrderBy(c=>c.Name).ToListAsync(),"Id","Name",companyId);
        ViewBag.Query=q;ViewBag.Kind=kind;
        return View(await query.OrderByDescending(p=>p.CreatedAt).ToListAsync());
    }
    public async Task<IActionResult> Details(int id)
    {
        var p=await db.Posts.AsNoTracking().Include(p=>p.Student).Include(p=>p.Field).Include(p=>p.Company).Include(p=>p.Comments.Where(c=>!c.IsHidden)).ThenInclude(c=>c.Student).FirstOrDefaultAsync(p=>p.Id==id&&!p.IsHidden);
        return p is null?NotFound():View(p);
    }
    [Authorize(Roles="Student"),HttpGet] public async Task<IActionResult> Create(int? companyId)
    {
        await OptionsAsync();
        return View(new PostInput {CompanyId=companyId});
    }
    [Authorize(Roles="Student"),HttpPost] public async Task<IActionResult> Create(PostInput input)
    {
        if(!await db.Fields.AnyAsync(f=>f.Id==input.FieldId)) ModelState.AddModelError(nameof(input.FieldId),"Choose a valid field.");
        if(input.CompanyId.HasValue&&!await db.Companies.AnyAsync(c=>c.Id==input.CompanyId)) ModelState.AddModelError(nameof(input.CompanyId),"Choose a valid company.");
        if(!ModelState.IsValid){await OptionsAsync();return View(input);}
        var post=new CommunityPost{StudentId=users.GetUserId(User)!,FieldId=input.FieldId,CompanyId=input.CompanyId,Kind=input.Kind,Title=input.Title,Body=input.Body,ResourceUrl=input.ResourceUrl};
        db.Posts.Add(post);await db.SaveChangesAsync();return RedirectToAction(nameof(Details),new{id=post.Id});
    }
    [Authorize(Roles="Student"),HttpPost] public async Task<IActionResult> Comment(int id,string? body)
    {
        if(!await db.Posts.AnyAsync(p=>p.Id==id&&!p.IsHidden))return NotFound();
        if(string.IsNullOrWhiteSpace(body)||body.Length>1200){TempData["Error"]="Write a comment between 1 and 1,200 characters.";return RedirectToAction(nameof(Details),new{id});}
        db.Comments.Add(new CommunityComment{PostId=id,StudentId=users.GetUserId(User)!,Body=body.Trim()});await db.SaveChangesAsync();
        return RedirectToAction(nameof(Details),new{id});
    }
    private async Task OptionsAsync()
    {
        ViewBag.Fields=new SelectList(await db.Fields.OrderBy(x=>x.Name).ToListAsync(),"Id","Name");
        ViewBag.Companies=new SelectList(await db.Companies.OrderBy(x=>x.Name).ToListAsync(),"Id","Name");
    }
}
