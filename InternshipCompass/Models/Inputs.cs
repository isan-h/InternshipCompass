using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;
using InternshipCompass.Services;

namespace InternshipCompass.Models;
public class HttpUrlAttribute : ValidationAttribute
{
    public override bool IsValid(object? value) => value is null || value is string s &&
        (string.IsNullOrWhiteSpace(s) || Uri.TryCreate(s, UriKind.Absolute, out var uri) &&
         (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp) && !string.IsNullOrEmpty(uri.Host));
}
public class RegisterInput
{
    [Required, StringLength(100), Display(Name="Display name")] public string DisplayName { get; set; } = "";
    [Required, EmailAddress, StringLength(256)] public string Email { get; set; } = "";
    [Required, DataType(DataType.Password), StringLength(100, MinimumLength=8)] public string Password { get; set; } = "";
    [Required, DataType(DataType.Password), Compare(nameof(Password)), Display(Name="Confirm password")] public string ConfirmPassword { get; set; } = "";
}
public class LoginInput
{
    [Required, EmailAddress] public string Email { get; set; } = "";
    [Required, DataType(DataType.Password)] public string Password { get; set; } = "";
    [Display(Name="Remember me")] public bool RememberMe { get; set; }
    public string? ReturnUrl { get; set; }
}
public class ProfileInput
{
    [Required, StringLength(100)] public string DisplayName { get; set; } = "";
    [StringLength(120)] public string? School { get; set; }
    [StringLength(100)] public string? City { get; set; }
    [StringLength(400)] public string? Skills { get; set; }
    [StringLength(400)] public string? Interests { get; set; }
    public int? PreferredFieldId { get; set; }
    [EnumDataType(typeof(WorkMode))] public WorkMode? PreferredMode { get; set; }
}
public class ReviewInput : IValidatableObject
{
    [Range(1, int.MaxValue)] public int CompanyId { get; set; }
    [Range(1, int.MaxValue)] public int FieldId { get; set; }
    [Required, StringLength(120)] public string Title { get; set; } = "";
    [Required, StringLength(1500, MinimumLength=20)] public string Experience { get; set; } = "";
    [Required, StringLength(800)] public string Pros { get; set; } = "";
    [Required, StringLength(800)] public string Cons { get; set; } = "";
    [StringLength(800)] public string? Promised { get; set; }
    [StringLength(800)] public string? Reality { get; set; }
    [StringLength(400)] public string? Technologies { get; set; }
    [Required, StringLength(100)] public string City { get; set; } = "";
    [EnumDataType(typeof(InternshipType))] public InternshipType Type { get; set; }
    [Range(1,24)] public int DurationMonths { get; set; } = 3;
    [EnumDataType(typeof(Difficulty))] public Difficulty Difficulty { get; set; }
    [EnumDataType(typeof(CompensationKind))] public CompensationKind Compensation { get; set; } = CompensationKind.Unknown;
    [Range(1,5)] public int WorkEnvironment { get; set; } = 3;
    [Range(1,5)] public int Supervision { get; set; } = 3;
    [Range(1,5)] public int Learning { get; set; } = 3;
    [Range(1,5)] public int Tasks { get; set; } = 3;
    [Range(1,5)] public int CompensationRating { get; set; } = 3;
    [Range(1,5)] public int Workload { get; set; } = 3;
    [Range(1,5)] public int Recruitment { get; set; } = 3;
    public bool IsAnonymous { get; set; }
    public IFormFile? Proof { get; set; }
    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        if (string.IsNullOrWhiteSpace(Promised) != string.IsNullOrWhiteSpace(Reality))
            yield return new ValidationResult("Provide both the promise and the reality, or leave both empty.", [nameof(Promised), nameof(Reality)]);
    }
}
public class CompanyInput
{
    public int Id { get; set; }
    [Required, StringLength(120)] public string Name { get; set; } = "";
    [Required, StringLength(100)] public string Industry { get; set; } = "";
    [Required, StringLength(100)] public string City { get; set; } = "";
    [Required, StringLength(2000)] public string Description { get; set; } = "";
    [Required, StringLength(400)] public string Departments { get; set; } = "";
    [StringLength(400)] public string Technologies { get; set; } = "";
    [StringLength(400), HttpUrl(ErrorMessage="Enter an absolute HTTP or HTTPS URL.")] public string? Website { get; set; }
}
public class InternshipInput
{
    public int Id { get; set; }
    [Range(1,int.MaxValue)] public int CompanyId { get; set; }
    [Range(1,int.MaxValue)] public int FieldId { get; set; }
    [Required, StringLength(150)] public string Title { get; set; } = "";
    [Required, StringLength(2000)] public string Description { get; set; } = "";
    [Required, StringLength(100)] public string City { get; set; } = "";
    [StringLength(400)] public string Skills { get; set; } = "";
    [EnumDataType(typeof(WorkMode))] public WorkMode Mode { get; set; }
    [EnumDataType(typeof(InternshipType))] public InternshipType Type { get; set; }
    [Range(1,24)] public int DurationMonths { get; set; } = 3;
    [EnumDataType(typeof(CompensationKind))] public CompensationKind Compensation { get; set; } = CompensationKind.Unknown;
    [DataType(DataType.Date)] public DateTime? Deadline { get; set; }
    [StringLength(400), HttpUrl(ErrorMessage="Enter an absolute HTTP or HTTPS URL.")] public string? ApplicationUrl { get; set; }
    public bool IsActive { get; set; } = true;
}
public class PostInput
{
    [Range(1,int.MaxValue)] public int FieldId { get; set; }
    public int? CompanyId { get; set; }
    [EnumDataType(typeof(PostKind))] public PostKind Kind { get; set; }
    [Required, StringLength(150)] public string Title { get; set; } = "";
    [Required, StringLength(3000, MinimumLength=10)] public string Body { get; set; } = "";
    [StringLength(400), HttpUrl(ErrorMessage="Enter an absolute HTTP or HTTPS URL.")] public string? ResourceUrl { get; set; }
}
public class JournalInput
{
    [Range(1,int.MaxValue)] public int ApplicationId { get; set; }
    [Required, StringLength(1000)] public string Content { get; set; } = "";
}
public class StatusInput
{
    [Range(1,int.MaxValue)] public int Id { get; set; }
    [EnumDataType(typeof(ApplicationStatus))] public ApplicationStatus Status { get; set; }
    [StringLength(1200)] public string? Notes { get; set; }
}
public record CompanyCard(Company Company, int ReviewCount, double? Average);
public record CompanyDetails(Company Company, List<Review> Reviews, List<Internship> Internships);
public record JobCard(Internship Job, MatchResult? Match);
public record DashboardModel(List<CompanyCard> Companies, List<JobCard> Jobs, List<Application> Applications, ApplicationUser? Student, int CompanyCount, int FieldCount, int ReviewCount);
public record AdminModel(List<Company> Companies, List<Internship> Internships, List<Review> Reviews, List<CommunityPost> Posts, List<CommunityComment> Comments, List<InternshipField> Fields);
