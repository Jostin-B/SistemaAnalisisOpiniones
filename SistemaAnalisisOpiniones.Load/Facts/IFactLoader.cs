namespace SistemaAnalisisOpiniones.Load.Facts;

public interface IFactLoader
{
    Task<FactLoadResult> LoadAsync(CancellationToken cancellationToken = default);
}

public sealed record FactLoadSummary(
    string Fact,
    int Read,
    int Valid,
    int Rejected,
    int Inserted,
    int Updated,
    int Unchanged,
    long FinalTotal)
{
    public int Loaded => Inserted + Updated;
}

public sealed record FactRejection(string Fact, string SourceType, string OriginId, string Reason);

public sealed record FactLoadResult(
    FactLoadSummary Opinions,
    FactLoadSummary Satisfaction,
    IReadOnlyList<FactRejection> Rejections,
    TimeSpan Duration);
