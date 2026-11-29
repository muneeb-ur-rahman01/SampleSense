namespace SampleSense.Infrastructure.Persistence.Configurations;

/// <summary>Helpers for building SQL CHECK constraint expressions.</summary>
internal static class SqlCheck
{
    /// <summary>Produces: [Column] IN ('A', 'B', ...) from the enum's names.</summary>
    public static string InEnum<TEnum>(string column) where TEnum : struct, Enum
    {
        var values = string.Join(", ", Enum.GetNames<TEnum>().Select(name => $"'{name}'"));
        return $"[{column}] IN ({values})";
    }

    public static string Name(string table, string rule) => $"CK_{table}_{rule}";
}
