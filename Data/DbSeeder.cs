using Microsoft.EntityFrameworkCore;
using STI_VoterSystem.Models;
using STI_VoterSystem.Services;

namespace STI_VoterSystem.Data;

/// <summary>
/// Seeds default data (admin, sample students, positions, candidates and the
/// election window) the first time the application runs. Safe to call every
/// startup because it only inserts rows that do not already exist.
/// </summary>
public static class DbSeeder
{
    public static void Seed(ApplicationDbContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        var hasher = new PasswordService();

        // ----- Default Admin -----
        if (!context.Users.Any(u => u.StudentId == "ADMIN001" || u.Email == "admin@sti.edu"))
        {
            context.Users.Add(new User
            {
                StudentId = "ADMIN001",
                FullName = "System Administrator",
                Email = "admin@sti.edu",
                PasswordHash = hasher.Hash(RequiredPassword("STI_ADMIN_PASSWORD")),
                Role = "Admin",
                Course = string.Empty,
                YearLevel = "N/A",
                HasVoted = false,
                IsActive = true,
                CreatedAt = DateTime.Now
            });
            context.SaveChanges();
        }

        // ----- System Settings -----
        if (!context.SystemSettings.Any())
        {
            context.SystemSettings.Add(new SystemSetting
            {
                SiteUrl = "http://localhost:5000",
                UpdatedAt = DateTime.Now
            });
            context.SaveChanges();
        }

        // ----- Sample Students -----
        var students = new (string Id, string Name, string Email)[]
        {
            ("STI001", "Juan Dela Cruz", "student1@sti.edu"),
            ("STI002", "Maria Santos", "student2@sti.edu"),
            ("STI003", "Mark Reyes", "student3@sti.edu")
        };

        foreach (var s in students)
        {
            if (!context.Users.Any(u => u.StudentId == s.Id || u.Email == s.Email))
            {
                context.Users.Add(new User
                {
                    StudentId = s.Id,
                    FullName = s.Name,
                    Email = s.Email,
                    PasswordHash = hasher.Hash(RequiredPassword("STI_STUDENT_PASSWORD")),
                    Role = "Student",
                    Course = "BS Computer Science",
                    YearLevel = "4th Year",
                    HasVoted = false,
                    IsActive = true,
                    CreatedAt = DateTime.Now
                });
            }
        }
        context.SaveChanges();

        // ----- Positions -----
        var positionNames = new[]
        {
            "President",
            "Vice President",
            "Secretary",
            "Treasurer",
            "Auditor",
            "Public Information Officer",
            "Peace Officer"
        };

        var descriptions = new Dictionary<string, string>
        {
            { "President", "Leads the student council and represents the voice of all students." },
            { "Vice President", "Assists the President and assumes duties when the President is unavailable." },
            { "Secretary", "Manages records, minutes and official communications of the council." },
            { "Treasurer", "Handles the financial matters and fund allocation of the student council." },
            { "Auditor", "Reviews and verifies the financial and operational records of the council." },
            { "Public Information Officer", "Manages public information and social media communications." },
            { "Peace Officer", "Promotes order, discipline and a peaceful campus environment." }
        };

        foreach (var name in positionNames)
        {
            if (!context.Positions.Any(p => p.PositionName == name))
            {
                context.Positions.Add(new Position
                {
                    PositionName = name,
                    Description = descriptions[name],
                    MaxVotes = 1,
                    IsActive = true
                });
            }
        }
        context.SaveChanges();

        // ----- Candidates (created only if positions are present) -----
        if (context.Positions.Any())
        {
            var candidates = new[]
            {
                // Position name, candidate name, student id, course, year, party, platform
                ("President", "Juan Dela Cruz", "CAND001", "BS Computer Science", "4th Year", "Unity Party", "Academic excellence, transparent governance and a stronger student voice."),
                ("President", "Maria Santos", "CAND002", "BS Information Technology", "3rd Year", "Student First", "Student-centered programs, digital campus services and inclusive leadership."),
                ("Vice President", "Mark Reyes", "CAND003", "BS Computer Science", "3rd Year", "Unity Party", "Supporting student activities and ensuring every student is heard."),
                ("Vice President", "Angela Garcia", "CAND004", "BS Business Administration", "4th Year", "Student First", "Strong co-curricular programs and effective council coordination."),
                ("Secretary", "Kevin Ramos", "CAND005", "BS Computer Engineering", "2nd Year", "Unity Party", "Efficient documentation and transparent communication for the council."),
                ("Secretary", "Sofia Cruz", "CAND006", "BS Information Systems", "3rd Year", "Student First", "Accurate record keeping and timely updates to the student body."),
                ("Treasurer", "Daniel Flores", "CAND007", "BS Accountancy", "4th Year", "Unity Party", "Responsible management of student funds with full financial transparency."),
                ("Auditor", "James Mendoza", "CAND008", "BS Accountancy", "3rd Year", "Unity Party", "Independent and impartial audit of all council financial transactions."),
                ("Public Information Officer", "Nicole Aquino", "CAND009", "BS Information Technology", "2nd Year", "Student First", "Clear, timely and accurate public information through all platforms."),
                ("Peace Officer", "Patrick Garcia", "CAND010", "BS Criminology", "3rd Year", "Unity Party", "A safe, disciplined and harmonious campus environment for everyone.")
            };

            foreach (var c in candidates)
            {
                var position = context.Positions.First(p => p.PositionName == c.Item1);
                if (!context.Candidates.Any(x => x.StudentId == c.Item3))
                {
                    context.Candidates.Add(new Candidate
                    {
                        PositionId = position.PositionId,
                        FullName = c.Item2,
                        StudentId = c.Item3,
                        Course = c.Item4,
                        YearLevel = c.Item5,
                        PartyName = c.Item6,
                        Platform = c.Item7,
                        IsActive = true
                    });
                }
            }
        }

        // ----- Election Window -----
        if (!context.ElectionSettings.Any())
        {
            context.ElectionSettings.Add(new ElectionSetting
            {
                ElectionName = "STI Student Council Election 2026",
                Description = "Official online election for the STI College Student Council.",
                StartDate = DateTime.Today.AddDays(-2),
                EndDate = DateTime.Today.AddDays(14),
                IsActive = true
            });
        }

        context.SaveChanges();
    }

    private static string RequiredPassword(string variableName)
    {
        return Environment.GetEnvironmentVariable(variableName)
            ?? throw new InvalidOperationException($"Set {variableName} before running the application.");
    }
}
