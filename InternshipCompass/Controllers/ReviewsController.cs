using InternshipCompass.Data;
using InternshipCompass.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
namespace InternshipCompass.Controllers;
[Authorize(Roles="Student")]
public class ReviewsController(AppDbContext db,UserManager<ApplicationUser> users) : Controller
{
    [HttpGet] public async Task<IActionResult> Create(int? companyId,int? fieldId)
    {
        await OptionsAsync();
        return View(new ReviewInput { CompanyId=companyId??0, FieldId=fieldId??0 });
    }
    [HttpPost, RequestSizeLimit(6_000_000), RequestFormLimits(MultipartBodyLengthLimit=6_000_000)]
    public async Task<IActionResult> Create(ReviewInput input)
    {
        var company=await db.Companies.FindAsync(input.CompanyId);
        if(company is null) ModelState.AddModelError(nameof(input.CompanyId),"Select a valid company.");
        if(!await db.Fields.AnyAsync(f=>f.Id==input.FieldId)) ModelState.AddModelError(nameof(input.FieldId),"Select a valid field.");
        byte[]? bytes=null; string? type=null;
        if(input.Proof is not null)
        {
            if(input.Proof.Length<=0||input.Proof.Length>5_000_000) ModelState.AddModelError(nameof(input.Proof),"Upload a file up to 5 MB.");
            else
            {
                using var stream=new MemoryStream();
                await input.Proof.CopyToAsync(stream); bytes=stream.ToArray();
                type=DetectProof(bytes);
                if(type is null) ModelState.AddModelError(nameof(input.Proof),"Only PDF, JPG and PNG files are accepted.");
            }
        }
        if(!ModelState.IsValid){await OptionsAsync();return View(input);}
        var studentId=users.GetUserId(User)!;
        var r=new Review { CompanyId=input.CompanyId,FieldId=input.FieldId,StudentId=studentId,Title=input.Title,Experience=input.Experience,Pros=input.Pros,Cons=input.Cons,Promised=input.Promised,Reality=input.Reality,Technologies=input.Technologies,City=input.City,Type=input.Type,DurationMonths=input.DurationMonths,Difficulty=input.Difficulty,Compensation=input.Compensation, WorkEnvironment=input.WorkEnvironment,Supervision=input.Supervision,Learning=input.Learning,Tasks=input.Tasks,CompensationRating=input.CompensationRating,Workload=input.Workload,Recruitment=input.Recruitment,IsAnonymous=input.IsAnonymous,Verification=bytes is null?ProofStatus.NotSubmitted:ProofStatus.Pending };
        if(bytes is not null) r.Proof=new ReviewProof { Bytes=bytes,ContentType=type! };
        db.Reviews.Add(r); await db.SaveChangesAsync();
        TempData["Success"]="Review submitted for moderation. Your proof is private.";
        return RedirectToAction(nameof(Mine));
    }
    [HttpGet] public async Task<IActionResult> Mine() => View(await db.Reviews.AsNoTracking().Include(r=>r.Company).Include(r=>r.Field).Where(r=>r.StudentId==users.GetUserId(User)).OrderByDescending(r=>r.CreatedAt).ToListAsync());
    [HttpPost] public async Task<IActionResult> Withdraw(int id)
    {
        var review=await db.Reviews.Include(r=>r.Proof).FirstOrDefaultAsync(r=>r.Id==id&&r.StudentId==users.GetUserId(User));
        if(review is null) return NotFound();
        review.Status=ReviewStatus.Withdrawn;
        if(review.Proof is not null) db.ReviewProofs.Remove(review.Proof);
        review.Verification=ProofStatus.NotSubmitted;
        await db.SaveChangesAsync(); TempData["Success"]="Review withdrawn and proof deleted.";
        return RedirectToAction(nameof(Mine));
    }
    private async Task OptionsAsync()
    {
        ViewBag.Companies=new SelectList(await db.Companies.OrderBy(c=>c.Name).ToListAsync(),"Id","Name");
        ViewBag.Fields=new SelectList(await db.Fields.OrderBy(f=>f.Name).ToListAsync(),"Id","Name");
    }
    private static string? DetectProof(byte[] b) => b.AsSpan().StartsWith("%PDF-"u8) ? "application/pdf"
        : b.AsSpan().StartsWith(new byte[] {0x89,0x50,0x4e,0x47,0x0d,0x0a,0x1a,0x0a}) ? "image/png"
        : b.AsSpan().StartsWith(new byte[] {0xff,0xd8,0xff}) ? "image/jpeg" : null;
}
