using SampleSense.Domain.Common;

namespace SampleSense.Domain.Entities;

// Master-data (lookup) entities. They are deactivated with IsActive, never deleted.

public class NursingUnit : AuditableEntity, ILookupEntity
{
    public int Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;

    string ILookupEntity.LookupValue { get => Code; set => Code = value; }
}

public class EncounterType : AuditableEntity, ILookupEntity
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;

    string ILookupEntity.LookupValue { get => Name; set => Name = value; }
}

public class MedicalService : AuditableEntity, ILookupEntity
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;

    string ILookupEntity.LookupValue { get => Name; set => Name = value; }
}

public class SpecimenType : AuditableEntity, ILookupEntity
{
    public int Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;

    string ILookupEntity.LookupValue { get => Code; set => Code = value; }
}

public class DrawSite : AuditableEntity, ILookupEntity
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;

    string ILookupEntity.LookupValue { get => Name; set => Name = value; }
}

public class Orderable : AuditableEntity, ILookupEntity
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;

    string ILookupEntity.LookupValue { get => Name; set => Name = value; }

    public ICollection<HemolysisThreshold> Thresholds { get; set; } = new List<HemolysisThreshold>();
}

public class Collector : AuditableEntity
{
    public int Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string? DisplayName { get; set; }
    public bool IsActive { get; set; } = true;
}
