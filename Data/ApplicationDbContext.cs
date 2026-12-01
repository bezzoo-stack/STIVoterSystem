using Microsoft.EntityFrameworkCore;
using STI_VoterSystem.Models;

namespace STI_VoterSystem.Data;

public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<User> Users => Set<User>();
    public DbSet<RegisteredStudent> RegisteredStudents => Set<RegisteredStudent>();
    public DbSet<Position> Positions => Set<Position>();
    public DbSet<Candidate> Candidates => Set<Candidate>();
    public DbSet<Vote> Votes => Set<Vote>();
    public DbSet<ElectionSetting> ElectionSettings => Set<ElectionSetting>();
    public DbSet<ElectionGraduate> ElectionGraduates => Set<ElectionGraduate>();
    public DbSet<SystemSetting> SystemSettings => Set<SystemSetting>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);
        base.OnModelCreating(modelBuilder);

        // ----- Users -----
        modelBuilder.Entity<User>()
            .HasIndex(u => u.StudentId)
            .IsUnique();

        modelBuilder.Entity<User>()
            .HasIndex(u => u.Email)
            .IsUnique();

        // ----- RegisteredStudents: the official student master list -----
        modelBuilder.Entity<RegisteredStudent>()
            .HasIndex(r => r.NormalizedName)
            .IsUnique();

        // ----- Candidate -> RegisteredStudent (optional for legacy rows) -----
        modelBuilder.Entity<Candidate>()
            .HasOne(c => c.RegisteredStudent)
            .WithMany(r => r.Candidates)
            .HasForeignKey(c => c.RegisteredStudentId)
            .OnDelete(DeleteBehavior.Restrict);

        // A registered student may only be filed once per position.
        modelBuilder.Entity<Candidate>()
            .HasIndex(c => new { c.RegisteredStudentId, c.PositionId })
            .IsUnique()
            .HasFilter("[RegisteredStudentId] IS NOT NULL");

        // ----- Audit logs: query by most-recent first -----
        modelBuilder.Entity<AuditLog>()
            .HasIndex(a => a.CreatedAt);

        modelBuilder.Entity<AuditLog>()
            .HasIndex(a => a.Action);

        // ----- Archived graduates belong to the election they were archived with -----
        modelBuilder.Entity<ElectionGraduate>()
            .HasOne(g => g.Election)
            .WithMany(e => e.Graduates)
            .HasForeignKey(g => g.ElectionId)
            .OnDelete(DeleteBehavior.Cascade);

        // ----- Votes: a student may only vote ONCE per position -----
        modelBuilder.Entity<Vote>()
            .HasIndex(v => new { v.UserId, v.PositionId })
            .IsUnique();

        // ----- Candidate -> Position (cascade) -----
        modelBuilder.Entity<Candidate>()
            .HasOne(c => c.Position)
            .WithMany(p => p.Candidates)
            .HasForeignKey(c => c.PositionId)
            .OnDelete(DeleteBehavior.Cascade);

        // Prevent SQL Server "multiple cascade paths" - votes reference users
        // (cascade) while candidate/position relationships are restricted so a
        // position/candidate that already received votes cannot be removed.
        modelBuilder.Entity<Vote>()
            .HasOne(v => v.User)
            .WithMany(u => u.Votes)
            .HasForeignKey(v => v.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Vote>()
            .HasOne(v => v.Candidate)
            .WithMany(c => c.Votes)
            .HasForeignKey(v => v.CandidateId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Vote>()
            .HasOne(v => v.Position)
            .WithMany(p => p.Votes)
            .HasForeignKey(v => v.PositionId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}