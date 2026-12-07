namespace Core.Reports;

public static class ReportExtensions
{
    public static IReadOnlyList<T> TopBy<T, TKey>(
        this IEnumerable<T> source,
        Func<T, TKey> keySelector,
        int n,
        Func<T, string> tieBreaker)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(keySelector);
        ArgumentNullException.ThrowIfNull(tieBreaker);
        return source
            .OrderByDescending(keySelector)
            .ThenBy(tieBreaker, StringComparer.Ordinal)
            .Take(Math.Max(0, n))
            .ToList();
    }
}
