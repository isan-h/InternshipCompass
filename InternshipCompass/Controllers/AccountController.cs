using InternshipCompass.Data;
using InternshipCompass.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace InternshipCompass.Controllers;
public class AccountController(UserManager<ApplicationUser> users, SignInManager<ApplicationUser> signIn, AppDbContext db) : Controller
{
    [HttpGet] public IActionResult Register() => View(new RegisterInput());
    [HttpPost] public async Task<IActionResult> Register(RegisterInput input)
    {
        if (!ModelState.IsValid) return View(input);
        var user = new ApplicationUser { UserName=input.Email, Email=input.Email, DisplayName=input.DisplayName.Trim() };
        var result = await users.CreateAsync(user, input.Password);
        if (result.Succeeded)
        {
            var role = await users.AddToRoleAsync(user, "Student");
            if (!role.Succeeded)
            {
                await users.DeleteAsync(user);
                ModelState.AddModelError("", "Unable to assign your student role. Please try again.");
                return View(input);
            }
            await signIn.SignInAsync(user, false);
            return RedirectToAction(nameof(Profile));
        }
        AddErrors(result);
        return View(input);
    }
    [HttpGet] public IActionResult Login(string? returnUrl) => View(new LoginInput { ReturnUrl=returnUrl });
    [HttpPost] public async Task<IActionResult> Login(LoginInput input)
    {
        if (!ModelState.IsValid) return View(input);
        var result = await signIn.PasswordSignInAsync(input.Email, input.Password, input.RememberMe, lockoutOnFailure:true);
        if (result.Succeeded) return Url.IsLocalUrl(input.ReturnUrl) ? LocalRedirect(input.ReturnUrl!) : RedirectToAction("Index","Home");
        ModelState.AddModelError("", result.IsLockedOut ? "Too many attempts. Try again in 10 minutes." : "Invalid email or password.");
        return View(input);
    }
    [Authorize, HttpPost] public async Task<IActionResult> Logout()
    {
        await signIn.SignOutAsync();
        return RedirectToAction("Index","Home");
    }
    [HttpGet] public IActionResult Denied() => View();
    [Authorize(Roles="Student"), HttpGet] public async Task<IActionResult> Profile()
    {
        var user = await users.GetUserAsync(User);
        if (user is null) return Challenge();
        await FieldsAsync();
        return View(new ProfileInput { DisplayName=user.DisplayName, School=user.School, City=user.City, Skills=user.Skills, Interests=user.Interests, PreferredFieldId=user.PreferredFieldId, PreferredMode=user.PreferredMode });
    }
    [Authorize(Roles="Student"), HttpPost] public async Task<IActionResult> Profile(ProfileInput input)
    {
        await FieldsAsync();
        if (input.PreferredFieldId.HasValue && !await db.Fields.AnyAsync(x => x.Id == input.PreferredFieldId)) ModelState.AddModelError(nameof(input.PreferredFieldId), "Choose a valid field.");
        if (!ModelState.IsValid) return View(input);
        var user = await users.GetUserAsync(User);
        if (user is null) return Challenge();
        user.DisplayName=input.DisplayName.Trim(); user.School=input.School; user.City=input.City; user.Skills=input.Skills;
        user.Interests=input.Interests; user.PreferredFieldId=input.PreferredFieldId; user.PreferredMode=input.PreferredMode;
        var result = await users.UpdateAsync(user);
        if (!result.Succeeded) { AddErrors(result); return View(input); }
        TempData["Success"]="Profile saved. Your match scores are up to date.";
        return RedirectToAction(nameof(Profile));
    }
    private async Task FieldsAsync() => ViewBag.Fields = new SelectList(await db.Fields.OrderBy(x => x.Name).ToListAsync(),"Id","Name");
    private void AddErrors(IdentityResult result) { foreach (var error in result.Errors) ModelState.AddModelError("",error.Description); }
}
