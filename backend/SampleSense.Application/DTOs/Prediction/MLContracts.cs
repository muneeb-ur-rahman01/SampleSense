namespace SampleSense.Application.DTOs.Prediction;

// Contract between ASP.NET Core and the Python ML service (contract version "v1").
// Only information known AT COLLECTION TIME is sent. Deliberately excluded:
//   - HEMOLYSIS_INDEX (post-collection measurement -> leakage)
//   - draw site (agreed exclusion, 97% missing), patient race (agreed exclusion)
//   - patient / specimen / order identifiers (minimum necessary data)

public sealed record MLSpecimenFeatures(
    string SpecimenType,
    string EncounterType,
    string NursingUnit,
    string MedicalService,
    string? CollectorCode,
    IReadOnlyList<string> Orderables,
    int CollectionDayOfMonth,
    string CollectionTime,
    int? PatientAgeYears,
    string PatientAgeCategory,
    string PatientSex);

public sealed record MLPredictionRequest(string ContractVersion, MLSpecimenFeatures Features)
{
    public const string CurrentContractVersion = "v1";
}

/// <summary>Response of POST /predict.</summary>
public sealed record MLPredictionResponse(
    string ModelVersion,
    string PredictionStatus,
    string? RiskLevel,
    decimal? RiskProbability,
    string PredictedRedrawRisk,
    bool IsCalibrated,
    string? Message);

/// <summary>Response of GET /model-info.</summary>
public sealed record MLModelInfoResponse(
    string ModelVersion,
    string Algorithm,
    string TargetDefinition,
    string FeatureSetVersion,
    bool IsCalibrated,
    DateTime TrainedAt,
    System.Text.Json.JsonElement Metrics,
    string ArtifactSha256,
    string? Notes);

public enum MLCallOutcome
{
    Success,
    Unavailable,
    Failed,
}

/// <summary>Result of calling the ML service. Payload is set only when Outcome == Success.</summary>
public sealed record MLCallResult<T>(MLCallOutcome Outcome, T? Payload, string? Error)
{
    public static MLCallResult<T> Ok(T payload) => new(MLCallOutcome.Success, payload, null);
    public static MLCallResult<T> Unavailable(string error) => new(MLCallOutcome.Unavailable, default, error);
    public static MLCallResult<T> Failed(string error) => new(MLCallOutcome.Failed, default, error);
}
