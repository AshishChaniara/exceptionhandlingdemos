using System.Collections.Concurrent;
using Microsoft.EntityFrameworkCore;

namespace EFCoreMasteryLab.Data;

public sealed class SqlTrace
{
    public ConcurrentQueue<string> Entries { get; } = new();
    public void Write(string entry) => Entries.Enqueue(entry);
}

public static class SeedData
{
    public static async Task InitializeAsync(AppDbContext db)
    {
        await db.Database.EnsureCreatedAsync();
        if (!await db.Departments.AnyAsync()) await PopulateAsync(db);
    }

    public static async Task ResetAsync(AppDbContext db)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();
        await db.Employees.IgnoreQueryFilters().ExecuteDeleteAsync();
        await db.Projects.ExecuteDeleteAsync();
        await db.Departments.ExecuteDeleteAsync();
        await db.BatchItems.ExecuteDeleteAsync();
        await db.AuditLogs.ExecuteDeleteAsync();
        await PopulateAsync(db);
        await transaction.CommitAsync();
    }

    private static async Task PopulateAsync(AppDbContext db)
    {
        var platform = new Department { Name = "Platform Engineering" };
        var product = new Department { Name = "Product Design" };
        var operations = new Department { Name = "Customer Operations" };
        var portal = new Project { Name = "Customer Portal" };
        var telemetry = new Project { Name = "Telemetry Refresh" };
        var onboarding = new Project { Name = "Onboarding Studio" };

        db.AddRange(
            Employee("Maya Chen", "Staff Engineer", platform, "Seattle", (portal, "Lead"), (telemetry, "Reviewer")),
            Employee("Arjun Rao", "Software Engineer", platform, "Bengaluru", (telemetry, "Owner"), (portal, "Contributor")),
            Employee("Elena García", "Product Designer", product, "Madrid", (portal, "Design lead"), (onboarding, "Contributor")),
            Employee("Noah Williams", "UX Researcher", product, "Toronto", (onboarding, "Research lead")),
            Employee("Amara Okafor", "Operations Lead", operations, "Lagos", (onboarding, "Sponsor")),
            Employee("Liam Murphy", "Support Engineer", operations, "Dublin", (portal, "Reviewer")));
        var archived = Employee("Sofia Marin", "Former Support Analyst", operations, "Lisbon", (portal, "Analyst"));
        archived.IsDeleted = true;
        db.Employees.Add(archived);
        db.BatchItems.AddRange(NewBatch());
        await db.SaveChangesAsync();
    }

    public static BatchItem[] NewBatch() => new[] { "Import tickets", "Refresh catalog", "Export metrics", "Reconcile invoices" }
        .Select(description => new BatchItem { Description = description }).ToArray();

    private static Employee Employee(string name, string title, Department department, string location,
        params (Project Project, string Role)[] projects) => new()
    {
        Name = name, Title = title, Department = department,
        Profile = new EmployeeProfile { Location = location },
        Assignments = projects.Select(p => new Assignment
        {
            Project = p.Project, Role = p.Role, AssignedAt = new DateTime(2025, 6, 1, 0, 0, 0, DateTimeKind.Utc)
        }).ToList()
    };
}
