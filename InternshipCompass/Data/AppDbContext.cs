using InternshipCompass.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace InternshipCompass.Data;
public class AppDbContext(DbContextOptions<AppDbContext> options) : IdentityDbContext<ApplicationUser>(options)
{
    public DbSet<Company> Companies => Set<Company>();
    public DbSet<InternshipField> Fields => Set<InternshipField>();
    public DbSet<Internship> Internships => Set<Internship>();
    public DbSet<Review> Reviews => Set<Review>();
    public DbSet<ReviewProof> ReviewProofs => Set<ReviewProof>();
    public DbSet<Application> Applications => Set<Application>();
    public DbSet<JournalEntry> JournalEntries => Set<JournalEntry>();
    public DbSet<CommunityPost> Posts => Set<CommunityPost>();
    public DbSet<CommunityComment> Comments => Set<CommunityComment>();
    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b);
        b.Entity<InternshipField>().HasIndex(x => x.Name).IsUnique();
        b.Entity<Company>().HasIndex(x => new { x.Name, x.City }).IsUnique();
        b.Entity<Application>().HasIndex(x => new { x.StudentId, x.InternshipId }).IsUnique();
        b.Entity<Review>().HasIndex(x => new { x.CompanyId, x.Status });
        b.Entity<Review>().Ignore(x => x.Overall);
        b.Entity<ReviewProof>().HasKey(x => x.ReviewId);
        b.Entity<Review>().HasOne(x => x.Proof).WithOne(x => x.Review).HasForeignKey<ReviewProof>(x => x.ReviewId);
        // Avoid SQL Server multiple cascade paths for domain entities.
        foreach (var entity in b.Model.GetEntityTypes().Where(x => x.ClrType.Namespace == typeof(Company).Namespace))
            foreach (var fk in entity.GetForeignKeys())
                fk.DeleteBehavior = DeleteBehavior.Restrict;
    }
}
