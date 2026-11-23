using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EFCoreMasteryLab.Data;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Department> Departments => Set<Department>();
    public DbSet<Employee> Employees => Set<Employee>();
    public DbSet<Project> Projects => Set<Project>();
    public DbSet<BatchItem> BatchItems => Set<BatchItem>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void OnModelCreating(ModelBuilder model)
        => model.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
}

public sealed class EmployeeConfiguration : IEntityTypeConfiguration<Employee>
{
    public void Configure(EntityTypeBuilder<Employee> employee)
    {
        employee.HasQueryFilter(e => !e.IsDeleted);
        employee.HasOne(e => e.Department).WithMany(d => d.Employees)
            .HasForeignKey(e => e.DepartmentId);
        employee.HasOne(e => e.Profile).WithOne()
            .HasForeignKey<EmployeeProfile>(p => p.EmployeeId);
        employee.HasMany(e => e.Projects).WithMany(p => p.Employees)
            .UsingEntity<Assignment>(
                j => j.HasOne(a => a.Project).WithMany(p => p.Assignments).HasForeignKey(a => a.ProjectId),
                j => j.HasOne(a => a.Employee).WithMany(e => e.Assignments).HasForeignKey(a => a.EmployeeId));
    }
}

public sealed class ProfileConfiguration : IEntityTypeConfiguration<EmployeeProfile>
{
    public void Configure(EntityTypeBuilder<EmployeeProfile> profile)
    {
        profile.HasKey(p => p.EmployeeId);
        profile.Property(p => p.Location).IsRequired();
    }
}

public sealed class AssignmentConfiguration : IEntityTypeConfiguration<Assignment>
{
    public void Configure(EntityTypeBuilder<Assignment> assignment)
    {
        assignment.HasKey(a => new { a.EmployeeId, a.ProjectId });
        assignment.Property(a => a.Role).IsRequired();
    }
}
