using Microsoft.EntityFrameworkCore;
using SampleSense.Application.Common.Exceptions;
using SampleSense.Application.DTOs.MasterData;
using SampleSense.Application.Interfaces;
using SampleSense.Domain.Common;
using SampleSense.Domain.Entities;
using SampleSense.Infrastructure.Persistence;

namespace SampleSense.Infrastructure.Services;

/// <summary>
/// Manages the simple lookup tables through one generic implementation.
/// Items are deactivated, never deleted, because clinical records reference them.
/// </summary>
public sealed class LookupService(AppDbContext db) : ILookupService
{
    // Key -> how to handle that table. KeyColumn is the real database column (Code or Name).
    private static readonly IReadOnlyDictionary<string, Func<AppDbContext, ILookupStore>> Stores =
        new Dictionary<string, Func<AppDbContext, ILookupStore>>(StringComparer.OrdinalIgnoreCase)
        {
            ["nursing-units"] = c => new LookupStore<NursingUnit>(c, "Nursing units", nameof(NursingUnit.Code), 50),
            ["encounter-types"] = c => new LookupStore<EncounterType>(c, "Encounter types", nameof(EncounterType.Name), 50),
            ["medical-services"] = c => new LookupStore<MedicalService>(c, "Medical services", nameof(MedicalService.Name), 100),
            ["specimen-types"] = c => new LookupStore<SpecimenType>(c, "Specimen types", nameof(SpecimenType.Code), 20),
            ["draw-sites"] = c => new LookupStore<DrawSite>(c, "Draw sites", nameof(DrawSite.Name), 100),
            ["orderables"] = c => new LookupStore<Orderable>(c, "Orderables", nameof(Orderable.Name), 100),
        };

    public IReadOnlyList<LookupTypeDto> GetTypes() =>
        Stores.Select(s => { var store = s.Value(db); return new LookupTypeDto(s.Key, store.DisplayName, store.MaxLength); })
              .ToList();

    public Task<IReadOnlyList<LookupItemDto>> ListAsync(string type, bool includeInactive, CancellationToken ct) =>
        Resolve(type).ListAsync(includeInactive, ct);

    public Task<LookupItemDto> GetAsync(string type, int id, CancellationToken ct) => Resolve(type).GetAsync(id, ct);

    public Task<LookupItemDto> CreateAsync(string type, string name, CancellationToken ct) =>
        Resolve(type).CreateAsync(name, ct);

    public Task<LookupItemDto> RenameAsync(string type, int id, string name, CancellationToken ct) =>
        Resolve(type).RenameAsync(id, name, ct);

    public Task<LookupItemDto> SetActiveAsync(string type, int id, bool isActive, CancellationToken ct) =>
        Resolve(type).SetActiveAsync(id, isActive, ct);

    private ILookupStore Resolve(string type) =>
        Stores.TryGetValue(type, out var factory)
            ? factory(db)
            : throw new NotFoundException(
                $"Unknown master-data type '{type}'. Valid types: {string.Join(", ", Stores.Keys)}.");

    private interface ILookupStore
    {
        string DisplayName { get; }
        int MaxLength { get; }
        Task<IReadOnlyList<LookupItemDto>> ListAsync(bool includeInactive, CancellationToken ct);
        Task<LookupItemDto> GetAsync(int id, CancellationToken ct);
        Task<LookupItemDto> CreateAsync(string name, CancellationToken ct);
        Task<LookupItemDto> RenameAsync(int id, string name, CancellationToken ct);
        Task<LookupItemDto> SetActiveAsync(int id, bool isActive, CancellationToken ct);
    }

    private sealed class LookupStore<T>(AppDbContext db, string displayName, string keyColumn, int maxLength)
        : ILookupStore where T : class, ILookupEntity, new()
    {
        public string DisplayName => displayName;
        public int MaxLength => maxLength;

        public async Task<IReadOnlyList<LookupItemDto>> ListAsync(bool includeInactive, CancellationToken ct) =>
            await db.Set<T>().AsNoTracking()
                .Where(e => includeInactive || e.IsActive)
                .OrderBy(e => EF.Property<string>(e, keyColumn))
                .Select(e => new LookupItemDto(e.Id, EF.Property<string>(e, keyColumn), e.IsActive))
                .ToListAsync(ct);

        public async Task<LookupItemDto> GetAsync(int id, CancellationToken ct) => ToDto(await FindAsync(id, ct));

        public async Task<LookupItemDto> CreateAsync(string name, CancellationToken ct)
        {
            var value = Normalise(name);
            await EnsureUniqueAsync(value, excludeId: null, ct);

            var entity = new T { LookupValue = value, IsActive = true };
            db.Set<T>().Add(entity);
            await SaveAsync(value, ct);
            return ToDto(entity);
        }

        public async Task<LookupItemDto> RenameAsync(int id, string name, CancellationToken ct)
        {
            var value = Normalise(name);
            var entity = await FindAsync(id, ct);
            await EnsureUniqueAsync(value, excludeId: id, ct);

            entity.LookupValue = value;
            db.Entry(entity).Property(keyColumn).IsModified = true; // LookupValue is an unmapped alias
            await SaveAsync(value, ct);
            return ToDto(entity);
        }

        public async Task<LookupItemDto> SetActiveAsync(int id, bool isActive, CancellationToken ct)
        {
            var entity = await FindAsync(id, ct);
            entity.IsActive = isActive;
            await db.SaveChangesAsync(ct);
            return ToDto(entity);
        }

        private string Normalise(string name)
        {
            var value = (name ?? string.Empty).Trim();
            if (value.Length == 0 || value.Length > maxLength)
            {
                throw new RequestValidationException("Name", $"Name is required and must be at most {maxLength} characters.");
            }
            return value;
        }

        private async Task EnsureUniqueAsync(string value, int? excludeId, CancellationToken ct)
        {
            var exists = await db.Set<T>().AnyAsync(
                e => EF.Property<string>(e, keyColumn) == value && (excludeId == null || e.Id != excludeId), ct);
            if (exists) throw Duplicate(value);
        }

        private async Task SaveAsync(string value, CancellationToken ct)
        {
            try
            {
                await db.SaveChangesAsync(ct);
            }
            catch (DbUpdateException ex) when (ex.IsUniqueViolation())
            {
                throw Duplicate(value); // another request inserted the same value concurrently
            }
        }

        private async Task<T> FindAsync(int id, CancellationToken ct) =>
            await db.Set<T>().FindAsync([id], ct) ?? throw NotFoundException.For(typeof(T).Name, id);

        private ConflictException Duplicate(string value) => new($"{displayName}: '{value}' already exists.");

        private static LookupItemDto ToDto(T entity) => new(entity.Id, entity.LookupValue, entity.IsActive);
    }
}
