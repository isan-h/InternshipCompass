using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace InternshipCompass.Models;

public enum WorkMode { OnSite, Hybrid, Remote }
public enum InternshipType { PFA, PFE, Summer, [Display(Name="Observation")] Observation, Other }
public enum Difficulty { Beginner, Intermediate, Advanced }
public enum CompensationKind { Unpaid, Paid, Benefits, Unknown }
public enum ReviewStatus { Pending, Published, Rejected, Withdrawn }
public enum ProofStatus { NotSubmitted, Pending, Verified, Rejected }
public enum ApplicationStatus { Saved, Applied, Interview, Accepted, InProgress, Completed, Rejected, Withdrawn }
public enum PostKind { Question, Experience, Technical, Resource, Advice, Template }

public class ApplicationUser : IdentityUser
{
    [MaxLength(100)] public string DisplayName { get; set; } = "";
    [MaxLength(120)] public string? School { get; set; }
    [MaxLength(100)] public string? City { get; set; }
    [MaxLength(400)] public string? Skills { get; set; }
    [MaxLength(400)] public string? Interests { get; set; }
    public WorkMode? PreferredMode { get; set; }
    public int? PreferredFieldId { get; set; }
    public InternshipField? PreferredField { get; set; }
}
public class InternshipField
{
    public int Id { get; set; }
    [MaxLength(80)] public string Name { get; set; } = "";
    [MaxLength(250)] public string Description { get; set; } = "";
}
public class Company
{
    public int Id { get; set; }
    [MaxLength(120)] public string Name { get; set; } = "";
    [MaxLength(100)] public string Industry { get; set; } = "";
    [MaxLength(100)] public string City { get; set; } = "";
    [MaxLength(2000)] public string Description { get; set; } = "";
    [MaxLength(400)] public string Departments { get; set; } = "";
    [MaxLength(400)] public string Technologies { get; set; } = "";
    [MaxLength(400)] public string? Website { get; set; }
    public bool IsDemo { get; set; }
    public List<Internship> Internships { get; set; } = [];
    public List<Review> Reviews { get; set; } = [];
}
public class Internship
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    public Company Company { get; set; } = null!;
    public int FieldId { get; set; }
    public InternshipField Field { get; set; } = null!;
    [MaxLength(150)] public string Title { get; set; } = "";
    [MaxLength(2000)] public string Description { get; set; } = "";
    [MaxLength(100)] public string City { get; set; } = "";
    [MaxLength(400)] public string Skills { get; set; } = "";
    public WorkMode Mode { get; set; }
    public InternshipType Type { get; set; }
    public int DurationMonths { get; set; }
    public CompensationKind Compensation { get; set; }
    public DateTime? Deadline { get; set; }
    [MaxLength(400)] public string? ApplicationUrl { get; set; }
    public bool IsActive { get; set; } = true;
    public bool IsDemo { get; set; }
}
public class Review
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    public Company Company { get; set; } = null!;
    public int FieldId { get; set; }
    public InternshipField Field { get; set; } = null!;
    public string StudentId { get; set; } = "";
    public ApplicationUser Student { get; set; } = null!;
    [MaxLength(120)] public string Title { get; set; } = "";
    [MaxLength(1500)] public string Experience { get; set; } = "";
    [MaxLength(800)] public string Pros { get; set; } = "";
    [MaxLength(800)] public string Cons { get; set; } = "";
    [MaxLength(800)] public string? Promised { get; set; }
    [MaxLength(800)] public string? Reality { get; set; }
    [MaxLength(400)] public string? Technologies { get; set; }
    [MaxLength(100)] public string City { get; set; } = "";
    public InternshipType Type { get; set; }
    public int DurationMonths { get; set; }
    public Difficulty Difficulty { get; set; }
    public CompensationKind Compensation { get; set; }
    public int WorkEnvironment { get; set; }
    public int Supervision { get; set; }
    public int Learning { get; set; }
    public int Tasks { get; set; }
    public int CompensationRating { get; set; }
    public int Workload { get; set; }
    public int Recruitment { get; set; }
    public bool IsAnonymous { get; set; }
    public ReviewStatus Status { get; set; } = ReviewStatus.Pending;
    public ProofStatus Verification { get; set; } = ProofStatus.NotSubmitted;
    public bool IsDemo { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    [MaxLength(1200)] public string? CompanyResponse { get; set; }
    public DateTime? ResponseAt { get; set; }
    public ReviewProof? Proof { get; set; }
    public double Overall => (WorkEnvironment + Supervision + Learning + Tasks + CompensationRating + Workload + Recruitment) / 7d;
}
// Deliberately separate table: public review queries never load proof bytes.
public class ReviewProof
{
    public int ReviewId { get; set; }
    public Review Review { get; set; } = null!;
    public byte[] Bytes { get; set; } = [];
    [MaxLength(80)] public string ContentType { get; set; } = "";
    public DateTime UploadedAt { get; set; } = DateTime.UtcNow;
}
public class Application
{
    public int Id { get; set; }
    public string StudentId { get; set; } = "";
    public ApplicationUser Student { get; set; } = null!;
    public int InternshipId { get; set; }
    public Internship Internship { get; set; } = null!;
    public ApplicationStatus Status { get; set; }
    [MaxLength(1200)] public string? Notes { get; set; }
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public List<JournalEntry> Entries { get; set; } = [];
}
public class JournalEntry
{
    public int Id { get; set; }
    public int ApplicationId { get; set; }
    public Application Application { get; set; } = null!;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    [MaxLength(1000)] public string Content { get; set; } = "";
}
public class CommunityPost
{
    public int Id { get; set; }
    public string StudentId { get; set; } = "";
    public ApplicationUser Student { get; set; } = null!;
    public int FieldId { get; set; }
    public InternshipField Field { get; set; } = null!;
    public int? CompanyId { get; set; }
    public Company? Company { get; set; }
    public PostKind Kind { get; set; }
    [MaxLength(150)] public string Title { get; set; } = "";
    [MaxLength(3000)] public string Body { get; set; } = "";
    [MaxLength(400)] public string? ResourceUrl { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public bool IsHidden { get; set; }
    public List<CommunityComment> Comments { get; set; } = [];
}
public class CommunityComment
{
    public int Id { get; set; }
    public int PostId { get; set; }
    public CommunityPost Post { get; set; } = null!;
    public string StudentId { get; set; } = "";
    public ApplicationUser Student { get; set; } = null!;
    [MaxLength(1200)] public string Body { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public bool IsHidden { get; set; }
}
