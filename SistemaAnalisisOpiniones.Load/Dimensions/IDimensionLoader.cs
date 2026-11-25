namespace SistemaAnalisisOpiniones.Load.Dimensions;

public interface IDimensionLoader
{
    Task<DimensionLoadResult> LoadAsync(CancellationToken cancellationToken = default);
}

public sealed record DimensionLoadSummary(
    string Dimension,
    int Inserted,
    int Updated,
    int Unchanged,
    long FinalTotal);

public sealed record DimensionLoadResult(
    IReadOnlyList<DimensionLoadSummary> Dimensions,
    TimeSpan Duration);
