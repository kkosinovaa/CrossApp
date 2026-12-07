namespace Core.Reports;

public sealed record BenchmarkResult(
    int Count,
    double WithoutIntermediateToListMs,
    double WithIntermediateToListMs,
    decimal SumWithout,
    decimal SumWith);
