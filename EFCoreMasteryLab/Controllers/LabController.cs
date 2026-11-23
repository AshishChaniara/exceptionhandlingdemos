using EFCoreMasteryLab.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EFCoreMasteryLab.Controllers;

public sealed record EmployeeDto(int Id, string Name, string Department);
public sealed record ConflictSnapshot(int Id, Guid Version, string Title);
public sealed record LabTable(string Title, string[] Headings, IReadOnlyList<string[]> Rows);

public sealed class LabPage(string title, string tab, SqlTrace trace)
{
    public string Title { get; } = title;
    public string Tab { get; } = tab;
    public SqlTrace Trace { get; } = trace;
    public string? Message { get; set; }
    public Dictionary<string, string> Stats { get; } = [];
    public List<LabTable> Tables { get; } = [];
    public List<Employee> Employees { get; } = [];
    public List<Department> Departments { get; } = [];
    public ConflictSnapshot? Conflict { get; set; }
    public bool ShowDeleted { get; set; }
    public string Mode { get; set; } = "";
}

public sealed class LabController(AppDbContext db, DbContextOptions<AppDbContext> options, SqlTrace trace) : Controller
{
    public async Task<IActionResult> Index()
    {
        var page = new LabPage("Database dashboard", "Index", trace);
        page.Stats["Active employees"] = (await db.Employees.CountAsync()).ToString();
        page.Stats["Departments"] = (await db.Departments.CountAsync()).ToString();
        page.Stats["Projects"] = (await db.Projects.CountAsync()).ToString();
        page.Stats["Audit entries"] = (await db.AuditLogs.CountAsync()).ToString();
        page.Stats["Provider"] = db.Database.ProviderName ?? "Unknown";
        return View("Workbench", page);
    }

    public async Task<IActionResult> Crud(bool showDeleted = false) => await EmployeePage(showDeleted);

    [HttpPost]
    public async Task<IActionResult> SaveEmployee(int id, string? name, string? title, int departmentId, bool showDeleted)
    {
        if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(title) ||
            name.Length > 100 || title.Length > 100 || !await db.Departments.AnyAsync(d => d.Id == departmentId))
            return await EmployeePage(showDeleted, "Enter a name, title, and valid department.");

        var employee = id == 0 ? new Employee() : await db.Employees.FindAsync(id);
        if (employee is null || employee.IsDeleted)
            return await EmployeePage(showDeleted, "The active employee could not be found.");
        employee.Name = name.Trim();
        employee.Title = title.Trim();
        employee.DepartmentId = departmentId;
        if (id == 0) db.Employees.Add(employee);
        await db.SaveChangesAsync();
        return await EmployeePage(showDeleted, id == 0 ? "Employee added." : "Employee updated.");
    }

    [HttpPost]
    public async Task<IActionResult> SetDeleted(int id, bool deleted)
    {
        var employee = await db.Employees.IgnoreQueryFilters().SingleOrDefaultAsync(e => e.Id == id);
        if (employee is null) return await EmployeePage(!deleted, "Employee could not be found.");
        employee.IsDeleted = deleted;
        await db.SaveChangesAsync();
        return await EmployeePage(!deleted, deleted ? "Employee soft-deleted." : "Employee restored.");
    }

    private async Task<IActionResult> EmployeePage(bool showDeleted, string? message = null)
    {
        var page = new LabPage("Employee CRUD", "Crud", trace) { ShowDeleted = showDeleted, Message = message };
        var query = showDeleted ? db.Employees.IgnoreQueryFilters() : db.Employees;
        page.Employees.AddRange(await query.AsNoTracking().OrderBy(e => e.Id).ToListAsync());
        page.Departments.AddRange(await db.Departments.AsNoTracking().OrderBy(d => d.Name).ToListAsync());
        return View("Workbench", page);
    }

    public async Task<IActionResult> Relationships(string mode = "eager")
    {
        var page = new LabPage("Relationships & loading", "Relationships", trace) { Mode = mode };
        List<Department> departments;
        if (mode == "explicit")
        {
            departments = await db.Departments.OrderBy(d => d.Id).ToListAsync();
            foreach (var department in departments)
            {
                await db.Entry(department).Collection(d => d.Employees).LoadAsync();
                foreach (var employee in department.Employees)
                {
                    await db.Entry(employee).Reference(e => e.Profile).LoadAsync();
                    await db.Entry(employee).Collection(e => e.Assignments).Query().Include(a => a.Project).LoadAsync();
                }
            }
        }
        else
        {
            IQueryable<Department> query = db.Departments.OrderBy(d => d.Id)
                .Include(d => d.Employees).ThenInclude(e => e.Profile)
                .Include(d => d.Employees).ThenInclude(e => e.Assignments).ThenInclude(a => a.Project);
            departments = await (mode == "split" ? query.AsSplitQuery() : query.AsSingleQuery()).ToListAsync();
        }

        page.Tables.Add(new("Department roster", ["Department", "Employee", "Profile location", "Project assignments"],
            departments.SelectMany(d => d.Employees.Select(e => new[]
            {
                d.Name, e.Name, e.Profile?.Location ?? "—",
                string.Join(", ", e.Assignments.Select(a => $"{a.Project.Name} ({a.Role}, {a.AssignedAt:yyyy-MM-dd})"))
            })).ToArray()));
        return View("Workbench", page);
    }

    public async Task<IActionResult> Tracking()
    {
        var page = new LabPage("Tracking & projections", "Tracking", trace);
        var query = db.Employees.Include(e => e.Department).OrderBy(e => e.Id);
        var tracked = await query.ToListAsync();
        var detached = await query.AsNoTracking().ToListAsync();
        var identity = await query.AsNoTrackingWithIdentityResolution().ToListAsync();
        var projection = await db.Employees.OrderBy(e => e.Id)
            .Select(e => new EmployeeDto(e.Id, e.Name, e.Department.Name)).ToListAsync();

        string[] Row(string label, List<Employee> rows) =>
            [label, rows.Count.ToString(), rows.FirstOrDefault() is { } first ? db.Entry(first).State.ToString() : "—",
                rows.GroupBy(e => e.DepartmentId).FirstOrDefault(g => g.Count() > 1) is { } group
                    ? (ReferenceEquals(group.First().Department, group.Skip(1).First().Department) ? "Yes" : "No") : "—"];
        page.Tables.Add(new("Query comparison", ["Mode", "Results", "Entity state", "Shared department instance"],
            [Row("Tracking", tracked), Row("AsNoTracking", detached), Row("Identity resolution", identity),
                ["Select DTO", projection.Count.ToString(), "No entity", "—"]]));

        var added = db.Add(new BatchItem { Description = "Unsaved tracker demo" });
        var samples = await db.Departments.OrderBy(d => d.Id).Take(3).ToListAsync();
        samples[0].Name += " (pending)";
        db.Remove(samples[1]);
        db.ChangeTracker.DetectChanges();
        page.Tables.Add(new("Change tracker sandbox", ["Sample", "State"],
            [[added.Entity.Description, added.State.ToString()], ["Renamed department", db.Entry(samples[0]).State.ToString()],
            ["Removed department", db.Entry(samples[1]).State.ToString()], ["Untouched department", db.Entry(samples[2]).State.ToString()],
            ["New untracked instance", db.Entry(new BatchItem()).State.ToString()]]));
        return View("Workbench", page);
    }

    public async Task<IActionResult> Concurrency()
    {
        var page = new LabPage("Optimistic concurrency", "Concurrency", trace);
        page.Employees.AddRange(await db.Employees.AsNoTracking().OrderBy(e => e.Id).ToListAsync());
        return View("Workbench", page);
    }

    [HttpPost]
    public async Task<IActionResult> Conflict(int id, string? clientTitle)
    {
        var page = new LabPage("Optimistic concurrency", "Concurrency", trace);
        await using var other = new AppDbContext(options);
        var client = await db.Employees.SingleOrDefaultAsync(e => e.Id == id);
        if (client is null || string.IsNullOrWhiteSpace(clientTitle) || clientTitle.Length > 100)
        {
            page.Message = "Select an active employee and enter a client title up to 100 characters.";
        }
        else
        {
            var server = await other.Employees.SingleAsync(e => e.Id == id);
            var original = client.Title;
            var originalVersion = client.Version;
            server.Title = original == "Server revision A" ? "Server revision B" : "Server revision A";
            await other.SaveChangesAsync();
            client.Title = clientTitle.Trim();
            db.Entry(client).Property(e => e.Title).IsModified = true;
            try
            {
                await db.SaveChangesAsync();
                page.Message = "The client saved without a concurrency conflict.";
            }
            catch (DbUpdateConcurrencyException ex)
            {
                var entry = ex.Entries.Single();
                var database = await entry.GetDatabaseValuesAsync();
                if (database is null)
                {
                    page.Message = "The employee was removed during the edit.";
                }
                else
                {
                    var databaseTitle = database.GetValue<string>(nameof(Employee.Title));
                    page.Tables.Add(new("Conflicting versions", ["Snapshot", "Title", "Version"],
                        [["Original", original, originalVersion.ToString()],
                         ["Database", databaseTitle, database.GetValue<Guid>(nameof(Employee.Version)).ToString()],
                         ["Client", client.Title, originalVersion.ToString()]]));
                    page.Conflict = new(client.Id, database.GetValue<Guid>(nameof(Employee.Version)), client.Title);
                    page.Message = "Conflict caught. Compare the snapshots and choose which title to keep.";
                }
            }
        }
        page.Employees.AddRange(await db.Employees.AsNoTracking().OrderBy(e => e.Id).ToListAsync());
        return View("Workbench", page);
    }

    [HttpPost]
    public async Task<IActionResult> Resolve(int id, Guid version, string? clientTitle, string? resolution)
    {
        var page = new LabPage("Optimistic concurrency", "Concurrency", trace);
        var employee = await db.Employees.SingleOrDefaultAsync(e => e.Id == id);
        if (employee is null || employee.Version != version)
        {
            page.Message = "The record changed again. Run the conflict simulation again to compare current values.";
        }
        else if (resolution == "database")
        {
            page.Message = "The database title was retained.";
        }
        else if (resolution == "client" && !string.IsNullOrWhiteSpace(clientTitle) && clientTitle.Length <= 100)
        {
            employee.Title = clientTitle.Trim();
            try
            {
                await db.SaveChangesAsync();
                page.Message = "The client title was saved against the latest database version.";
            }
            catch (DbUpdateConcurrencyException)
            {
                page.Message = "The record changed again before the client title could be saved.";
            }
        }
        else
        {
            return BadRequest();
        }
        page.Employees.AddRange(await db.Employees.AsNoTracking().OrderBy(e => e.Id).ToListAsync());
        return View("Workbench", page);
    }

    public async Task<IActionResult> Bulk() => await BulkPage();

    private sealed class SimulatedTransactionException : Exception;

    [HttpPost]
    public async Task<IActionResult> Transaction(bool rollback)
    {
        await using (var transaction = await db.Database.BeginTransactionAsync())
        {
            db.BatchItems.Add(new BatchItem { Description = "Rebuild search index" });
            await db.SaveChangesAsync();
            try
            {
                if (rollback) throw new SimulatedTransactionException();
                db.BatchItems.Add(new BatchItem { Description = "Publish search index" });
                await db.SaveChangesAsync();
                await transaction.CommitAsync();
            }
            catch (SimulatedTransactionException)
            {
                await transaction.RollbackAsync();
                db.ChangeTracker.Clear();
            }
        }
        return await BulkPage(rollback ? "Simulated error. The first insert and its audit row were rolled back."
            : "Both inserts and their audit rows committed together.");
    }

    [HttpPost]
    public async Task<IActionResult> Batch(string operation)
    {
        string message;
        switch (operation)
        {
            case "update":
                var now = DateTime.UtcNow;
                var updated = await db.BatchItems.Where(i => !i.Processed)
                    .ExecuteUpdateAsync(s => s.SetProperty(i => i.Processed, true).SetProperty(i => i.UpdatedAt, now));
                message = $"ExecuteUpdateAsync processed {updated} rows.";
                break;
            case "delete":
                var deleted = await db.BatchItems.Where(i => i.Processed).ExecuteDeleteAsync();
                message = $"ExecuteDeleteAsync removed {deleted} processed rows.";
                break;
            case "seed":
                db.BatchItems.AddRange(SeedData.NewBatch());
                await db.SaveChangesAsync();
                message = "Added four sample batch items.";
                break;
            default:
                return BadRequest();
        }
        return await BulkPage(message);
    }

    public async Task<IActionResult> Raw(string? term)
    {
        var search = "%" + (term ?? "").Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_") + "%";
        var rows = await db.Employees
            .FromSqlInterpolated($"SELECT * FROM Employees WHERE Name LIKE {search} ESCAPE '\\'")
            .AsNoTracking().OrderBy(e => e.Id).ToListAsync();
        var page = new LabPage("Audit & SQL inspector", "Inspector", trace);
        page.Tables.Add(new("Parameterized search", ["ID", "Employee", "Title"],
            rows.Select(e => new[] { e.Id.ToString(), e.Name, e.Title }).ToArray()));
        return await AuditPage(page);
    }

    private async Task<IActionResult> BulkPage(string? message = null)
    {
        var page = new LabPage("Bulk operations & transactions", "Bulk", trace) { Message = message };
        var rows = await db.BatchItems.AsNoTracking().OrderBy(i => i.Id).ToListAsync();
        page.Tables.Add(new("Batch queue", ["ID", "Description", "State", "Last updated (UTC)"],
            rows.Select(i => new[] { i.Id.ToString(), i.Description, i.Processed ? "Processed" : "Pending",
                i.UpdatedAt.ToString("u") }).ToArray()));
        return View("Workbench", page);
    }

    public Task<IActionResult> Inspector() => AuditPage(new("Audit & SQL inspector", "Inspector", trace));

    private async Task<IActionResult> AuditPage(LabPage page)
    {
        var audits = await db.AuditLogs.AsNoTracking().OrderByDescending(a => a.Id).Take(40).ToListAsync();
        page.Tables.Add(new("Latest audit entries", ["UTC time", "Entity", "Operation", "Details"],
            audits.Select(a => new[] { a.At.ToString("u"), a.Entity, a.Operation, a.Details }).ToArray()));
        return View("Workbench", page);
    }

    [HttpPost]
    public async Task<IActionResult> Reset()
    {
        await SeedData.ResetAsync(db);
        return await Index();
    }
}
