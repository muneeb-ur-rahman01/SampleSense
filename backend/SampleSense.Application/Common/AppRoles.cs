namespace SampleSense.Application.Common;

public static class AppRoles
{
    public const string Admin = "Admin";
    public const string LabManager = "LabManager";
    public const string LabTechnician = "LabTechnician";
    public const string Viewer = "Viewer";

    public static readonly IReadOnlyList<string> All = [Admin, LabManager, LabTechnician, Viewer];

    public static bool IsValid(string role) => All.Contains(role, StringComparer.Ordinal);
}

public static class AppPolicies
{
    /// <summary>Administration: users, master data, thresholds, dataset imports.</summary>
    public const string AdminOnly = nameof(AdminOnly);

    /// <summary>Laboratory data entry: patients, specimens, hemolysis results.</summary>
    public const string LabStaff = nameof(LabStaff);

    /// <summary>Recording VERIFIED laboratory outcomes (ActualSampleStatus).</summary>
    public const string OutcomeVerifiers = nameof(OutcomeVerifiers);

    /// <summary>Staff-related analytics (collector statistics).</summary>
    public const string Managers = nameof(Managers);

    public static readonly string[] LabStaffRoles = [AppRoles.Admin, AppRoles.LabManager, AppRoles.LabTechnician];
    public static readonly string[] OutcomeVerifierRoles = [AppRoles.Admin, AppRoles.LabManager];
}
