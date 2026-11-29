using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;
using SampleSense.Application.Interfaces;
using SampleSense.Domain.Entities;
using SampleSense.Infrastructure.Identity;

namespace SampleSense.Infrastructure.Persistence.Interceptors;

/// <summary>Lets a unit of work (e.g. the bulk dataset import) switch automatic auditing off.</summary>
public sealed class AuditScope
{
    public bool IsSuppressed { get; private set; }

    public IDisposable Suppress()
    {
        IsSuppressed = true;
        return new Restore(this);
    }

    private sealed class Restore(AuditScope scope) : IDisposable
    {
        public void Dispose() => scope.IsSuppressed = false;
    }
}

/// <summary>
/// Writes an AuditLog row for every insert, update and delete of application data, user accounts and
/// role assignments: who (user id), what (entity, key, old and new values), when, and the request correlation id.
/// Password hashes are never written; bookkeeping fields (stamps, lockout counters, UpdatedAt) are ignored.
/// </summary>
public sealed class AuditLogInterceptor(ICurrentUser currentUser, AuditScope scope, TimeProvider clock) : SaveChangesInterceptor
{
    private static readonly HashSet<string> MaskedProperties = ["PasswordHash"];
    private static readonly HashSet<string> IgnoredProperties =
        ["SecurityStamp", "ConcurrencyStamp", "AccessFailedCount", "LockoutEnd", "UpdatedAt", "CreatedAt"];
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private List<PendingAudit>? _pending;

    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        _pending = Capture(eventData.Context);
        return result;
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        _pending = Capture(eventData.Context);
        return ValueTask.FromResult(result);
    }

    public override int SavedChanges(SaveChangesCompletedEventData eventData, int result)
    {
        if (TakeLogs(eventData.Context) is { } context) context.SaveChanges();
        return result;
    }

    public override async ValueTask<int> SavedChangesAsync(
        SaveChangesCompletedEventData eventData, int result, CancellationToken cancellationToken = default)
    {
        if (TakeLogs(eventData.Context) is { } context) await context.SaveChangesAsync(cancellationToken);
        return result;
    }

    public override void SaveChangesFailed(DbContextErrorEventData eventData) => _pending = null;

    public override Task SaveChangesFailedAsync(DbContextErrorEventData eventData, CancellationToken cancellationToken = default)
    {
        _pending = null;
        return Task.CompletedTask;
    }

    private List<PendingAudit>? Capture(DbContext? context)
    {
        if (context is null || scope.IsSuppressed) return null;

        var pending = new List<PendingAudit>();
        foreach (var entry in context.ChangeTracker.Entries())
        {
            if (entry.Entity is AuditLog || !IsAudited(entry.Entity)) continue;
            if (entry.State is not (EntityState.Added or EntityState.Modified or EntityState.Deleted)) continue;

            var changed = entry.State == EntityState.Modified
                ? entry.Properties.Where(p => p.IsModified && !IgnoredProperties.Contains(p.Metadata.Name)).ToList()
                : [];
            if (entry.State == EntityState.Modified && changed.Count == 0) continue; // only bookkeeping changed

            pending.Add(new PendingAudit(
                entry,
                entry.State switch { EntityState.Added => "Create", EntityState.Deleted => "Delete", _ => "Update" },
                entry.State == EntityState.Modified ? Values(changed, original: true)
                    : entry.State == EntityState.Deleted ? Values(entry.Properties, original: true) : null,
                changed.Select(p => p.Metadata.Name).ToList(),
                entry.State == EntityState.Deleted ? KeyOf(entry) : null));
        }
        return pending.Count == 0 ? null : pending;
    }

    /// <summary>Builds the audit rows (keys of inserted rows are known only after saving) and queues them.</summary>
    private DbContext? TakeLogs(DbContext? context)
    {
        var pending = _pending;
        _pending = null;
        if (context is null || pending is null) return null;

        var now = clock.GetUtcNow().UtcDateTime;
        foreach (var item in pending)
        {
            var newValues = item.Action switch
            {
                "Create" => Values(item.Entry.Properties, original: false),
                "Update" => Values(item.Entry.Properties.Where(p => item.ChangedProperties.Contains(p.Metadata.Name)), original: false),
                _ => null,
            };
            context.Set<AuditLog>().Add(new AuditLog
            {
                UserId = currentUser.UserId,
                Action = item.Action,
                EntityName = EntityName(item.Entry.Entity),
                EntityId = item.DeletedKey ?? KeyOf(item.Entry),
                OldValuesJson = item.OldValues,
                NewValuesJson = newValues,
                CorrelationId = currentUser.CorrelationId,
                OccurredAt = now,
            });
        }
        return context;
    }

    private static bool IsAudited(object entity) =>
        entity.GetType().Namespace == typeof(Specimen).Namespace ||
        entity is ApplicationUser or ApplicationRole or IdentityUserRole<Guid>;

    private static string EntityName(object entity) => entity switch
    {
        IdentityUserRole<Guid> => "UserRole",
        _ => entity.GetType().Name,
    };

    private static string? KeyOf(EntityEntry entry)
    {
        // Role assignments have a composite (UserId, RoleId) key; record the user, the role id is in the values.
        if (entry.Entity is IdentityUserRole<Guid> userRole) return userRole.UserId.ToString();

        var key = entry.Metadata.FindPrimaryKey();
        return key is null ? null : string.Join(",", key.Properties.Select(p => entry.Property(p.Name).CurrentValue));
    }

    private static string Values(IEnumerable<PropertyEntry> properties, bool original) =>
        JsonSerializer.Serialize(
            properties
                .Where(p => !IgnoredProperties.Contains(p.Metadata.Name))
                .ToDictionary(
                    p => p.Metadata.Name,
                    p => MaskedProperties.Contains(p.Metadata.Name) ? "***" : (original ? p.OriginalValue : p.CurrentValue)),
            Json);

    private sealed record PendingAudit(
        EntityEntry Entry, string Action, string? OldValues, List<string> ChangedProperties, string? DeletedKey);
}
