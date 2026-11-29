namespace SampleSense.Domain.Common;

/// <summary>A value that is valid for a period [EffectiveFrom, EffectiveTo). Null From = baseline; null To = still in effect.</summary>
public interface IEffectiveDated
{
    DateOnly? EffectiveFrom { get; }
    DateOnly? EffectiveTo { get; set; }
}

/// <summary>Rules for effective-dated history (thresholds, redraw costs). Versions are never overwritten.</summary>
public static class EffectivePeriod
{
    /// <summary>True when the version applies on the given date. The end date is exclusive.</summary>
    public static bool IsInEffect(IEffectiveDated version, DateOnly date) =>
        (version.EffectiveFrom is null || version.EffectiveFrom <= date) &&
        (version.EffectiveTo is null || date < version.EffectiveTo);

    /// <summary>
    /// Prepares the existing history for a new version starting on <paramref name="newFrom"/>:
    /// the currently open version (if any) is closed on <paramref name="newFrom"/>.
    /// Throws <see cref="DomainRuleException"/> if the new version would overlap or rewrite history.
    /// </summary>
    /// <returns>The version that was closed, or null if there was none.</returns>
    public static T? CloseCurrentForNewVersion<T>(IReadOnlyCollection<T> existing, DateOnly newFrom)
        where T : class, IEffectiveDated
    {
        if (existing.Any(v => v.EffectiveFrom is not null && v.EffectiveFrom >= newFrom))
        {
            throw new DomainRuleException(
                $"A version starting on or after {newFrom:yyyy-MM-dd} already exists. History cannot be rewritten.");
        }

        if (existing.Any(v => v.EffectiveTo is not null && v.EffectiveTo > newFrom))
        {
            throw new DomainRuleException(
                $"A closed version is still in effect after {newFrom:yyyy-MM-dd}; the new version would overlap it.");
        }

        var open = existing.Where(v => v.EffectiveTo is null).ToList();
        if (open.Count > 1)
        {
            throw new DomainRuleException("History is inconsistent: more than one version is open-ended.");
        }

        var current = open.SingleOrDefault();
        if (current is not null)
        {
            current.EffectiveTo = newFrom;
        }

        return current;
    }
}
