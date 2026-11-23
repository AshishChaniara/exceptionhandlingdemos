using System.ComponentModel.DataAnnotations;

namespace EFCoreMasteryLab.Data;

public abstract class Audited
{
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public sealed class Department : Audited
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public List<Employee> Employees { get; set; } = [];
}

public sealed class Employee : Audited
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Title { get; set; } = "";
    public int DepartmentId { get; set; }
    public Department Department { get; set; } = null!;
    public EmployeeProfile? Profile { get; set; }
    public List<Project> Projects { get; set; } = [];
    public List<Assignment> Assignments { get; set; } = [];
    public bool IsDeleted { get; set; }
    [ConcurrencyCheck]
    public Guid Version { get; set; } = Guid.NewGuid();
}

public sealed class EmployeeProfile : Audited
{
    public int EmployeeId { get; set; }
    public string Location { get; set; } = "";
}

public sealed class Project : Audited
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public List<Employee> Employees { get; set; } = [];
    public List<Assignment> Assignments { get; set; } = [];
}

public sealed class Assignment : Audited
{
    public int EmployeeId { get; set; }
    public Employee Employee { get; set; } = null!;
    public int ProjectId { get; set; }
    public Project Project { get; set; } = null!;
    public string Role { get; set; } = "";
    public DateTime AssignedAt { get; set; }
}

public sealed class BatchItem : Audited
{
    public int Id { get; set; }
    public string Description { get; set; } = "";
    public bool Processed { get; set; }
}

public sealed class AuditLog
{
    public int Id { get; set; }
    public DateTime At { get; set; }
    public string Entity { get; set; } = "";
    public string Operation { get; set; } = "";
    public string Details { get; set; } = "";
}
