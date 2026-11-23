using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace EFCoreMasteryLab.Data;

public sealed class AuditingInterceptor : SaveChangesInterceptor
{
    public override InterceptionResult<int> SavingChanges(DbContextEventData data, InterceptionResult<int> result)
    {
        Stamp(data.Context);
        return result;
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData data, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        Stamp(data.Context);
        return ValueTask.FromResult(result);
    }

    private static void Stamp(DbContext? db)
    {
        if (db is null) return;
        var now = DateTime.UtcNow;
        // A failed save can leave pending audit rows on a context that is about to retry.
        foreach (var pending in db.ChangeTracker.Entries<AuditLog>().Where(e => e.State == EntityState.Added).ToArray())
            pending.State = EntityState.Detached;

        foreach (var entry in db.ChangeTracker.Entries<Audited>()
                     .Where(e => e.State is EntityState.Added or EntityState.Modified or EntityState.Deleted).ToArray())
        {
            var operation = entry.State.ToString();
            if (entry.State == EntityState.Added) entry.Entity.CreatedAt = now;
            if (entry.State is EntityState.Added or EntityState.Modified) entry.Entity.UpdatedAt = now;
            if (entry.State == EntityState.Modified && entry.Entity is Employee)
                entry.Property(nameof(Employee.Version)).CurrentValue = Guid.NewGuid();

            db.Add(new AuditLog
            {
                At = now,
                Entity = entry.Metadata.ClrType.Name,
                Operation = operation,
                Details = string.Join(", ", entry.Properties
                    .Where(p => p.IsModified || p.Metadata.IsPrimaryKey() || p.Metadata.Name == "Name")
                    .Select(p => p.IsTemporary ? $"{p.Metadata.Name}=<generated>" : $"{p.Metadata.Name}={p.CurrentValue}"))
            });
        }
    }
}
