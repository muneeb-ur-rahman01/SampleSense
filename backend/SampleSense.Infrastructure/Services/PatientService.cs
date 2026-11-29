using Microsoft.EntityFrameworkCore;
using SampleSense.Application.Common.Exceptions;
using SampleSense.Application.DTOs.Common;
using SampleSense.Application.DTOs.Patient;
using SampleSense.Application.Interfaces;
using SampleSense.Domain.Entities;
using SampleSense.Infrastructure.Persistence;

namespace SampleSense.Infrastructure.Services;

/// <summary>Minimum-necessary patient records (pseudonymous code and sex).</summary>
public sealed class PatientService(AppDbContext db) : IPatientService
{
    public async Task<PagedResult<PatientDto>> SearchAsync(PatientQuery query, CancellationToken ct)
    {
        var patients = db.Patients.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim();
            patients = patients.Where(p => p.PatientCode.StartsWith(term));
        }

        var total = await patients.CountAsync(ct);
        var items = await patients.OrderBy(p => p.PatientCode)
            .Skip(query.Skip).Take(query.PageSize)
            .Select(p => new PatientDto(p.Id, p.PatientCode, p.Sex, p.Specimens.Count, p.CreatedAt))
            .ToListAsync(ct);

        return new PagedResult<PatientDto>(items, query.Page, query.PageSize, total);
    }

    public async Task<PatientDto> GetAsync(int id, CancellationToken ct) =>
        await db.Patients.AsNoTracking().Where(p => p.Id == id)
            .Select(p => new PatientDto(p.Id, p.PatientCode, p.Sex, p.Specimens.Count, p.CreatedAt))
            .SingleOrDefaultAsync(ct)
        ?? throw NotFoundException.For("Patient", id);

    public async Task<PatientDto> CreateAsync(CreatePatientRequest request, CancellationToken ct)
    {
        var code = request.PatientCode.Trim();
        if (await db.Patients.AnyAsync(p => p.PatientCode == code, ct))
            throw new ConflictException($"Patient code '{code}' already exists.");

        var patient = new Patient { PatientCode = code, Sex = request.Sex!.Value };
        db.Patients.Add(patient);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            throw new ConflictException($"Patient code '{code}' already exists.");
        }

        return new PatientDto(patient.Id, patient.PatientCode, patient.Sex, 0, patient.CreatedAt);
    }
}

/// <summary>Read-only collector list (full collector management is a later module).</summary>
public sealed class CollectorService(AppDbContext db) : ICollectorService
{
    public async Task<PagedResult<CollectorDto>> SearchAsync(CollectorQuery query, CancellationToken ct)
    {
        var collectors = db.Collectors.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim();
            collectors = collectors.Where(c => c.Code.StartsWith(term) || (c.DisplayName != null && c.DisplayName.StartsWith(term)));
        }

        var total = await collectors.CountAsync(ct);
        var items = await collectors.OrderBy(c => c.Code)
            .Skip(query.Skip).Take(query.PageSize)
            .Select(c => new CollectorDto(c.Id, c.Code, c.DisplayName, c.IsActive,
                db.Specimens.Count(s => s.CollectorId == c.Id)))
            .ToListAsync(ct);

        return new PagedResult<CollectorDto>(items, query.Page, query.PageSize, total);
    }

    public async Task<CollectorDto> UpdateAsync(int id, UpdateCollectorRequest request, CancellationToken ct)
    {
        var collector = await db.Collectors.FindAsync([id], ct) ?? throw NotFoundException.For("Collector", id);
        collector.DisplayName = string.IsNullOrWhiteSpace(request.DisplayName) ? null : request.DisplayName.Trim();
        await db.SaveChangesAsync(ct);
        return await GetAsync(id, ct);
    }

    public async Task<CollectorDto> SetActiveAsync(int id, bool isActive, CancellationToken ct)
    {
        var collector = await db.Collectors.FindAsync([id], ct) ?? throw NotFoundException.For("Collector", id);
        collector.IsActive = isActive;
        await db.SaveChangesAsync(ct);
        return await GetAsync(id, ct);
    }

    private async Task<CollectorDto> GetAsync(int id, CancellationToken ct) =>
        await db.Collectors.AsNoTracking().Where(c => c.Id == id)
            .Select(c => new CollectorDto(c.Id, c.Code, c.DisplayName, c.IsActive, db.Specimens.Count(s => s.CollectorId == c.Id)))
            .SingleAsync(ct);
}
