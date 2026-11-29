using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using SampleSense.Application.DTOs.Audit;
using SampleSense.Application.DTOs.Common;
using SampleSense.Application.Interfaces;
using SampleSense.Domain.Entities;
using SampleSense.Infrastructure.Persistence;

namespace SampleSense.Infrastructure.Services;

public sealed class AuditLogService(AppDbContext db, ICurrentUser currentUser, TimeProvider clock) : IAuditLogService
{
    public async Task<PagedResult<AuditLogDto>> SearchAsync(AuditLogQuery query, CancellationToken ct)
    {
        var logs = db.AuditLogs.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(query.EntityName)) logs = logs.Where(l => l.EntityName == query.EntityName);
        if (!string.IsNullOrWhiteSpace(query.EntityId)) logs = logs.Where(l => l.EntityId == query.EntityId);
        if (!string.IsNullOrWhiteSpace(query.Action)) logs = logs.Where(l => l.Action == query.Action);
        if (query.UserId is { } userId) logs = logs.Where(l => l.UserId == userId);
        if (query.From is { } from) logs = logs.Where(l => l.OccurredAt >= from);
        if (query.To is { } to) logs = logs.Where(l => l.OccurredAt < to);

        var total = await logs.CountAsync(ct);
        var items = await logs
            .OrderByDescending(l => l.Id)
            .Skip(query.Skip).Take(query.PageSize)
            .Select(l => new AuditLogDto(
                l.Id, l.UserId,
                db.Users.Where(u => u.Id == l.UserId).Select(u => u.FullName).FirstOrDefault(),
                l.Action, l.EntityName, l.EntityId, l.OldValuesJson, l.NewValuesJson, l.CorrelationId, l.OccurredAt))
            .ToListAsync(ct);

        return new PagedResult<AuditLogDto>(items, query.Page, query.PageSize, total);
    }

    public async Task WriteEventAsync(string action, string entityName, string? entityId, Guid? userId, object? details, CancellationToken ct)
    {
        db.AuditLogs.Add(new AuditLog
        {
            UserId = userId ?? currentUser.UserId,
            Action = action,
            EntityName = entityName,
            EntityId = entityId,
            NewValuesJson = details is null ? null : JsonSerializer.Serialize(details, new JsonSerializerOptions(JsonSerializerDefaults.Web)),
            CorrelationId = currentUser.CorrelationId,
            OccurredAt = clock.GetUtcNow().UtcDateTime,
        });
        await db.SaveChangesAsync(ct);
    }
}
