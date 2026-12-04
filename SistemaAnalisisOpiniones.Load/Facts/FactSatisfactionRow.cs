namespace SistemaAnalisisOpiniones.Load.Facts;

public sealed record FactSatisfactionRow(
    int ProductId,
    int? ClientId,
    int DateId,
    int SourceId,
    string OriginId,
    decimal NormalizedScore,
    bool IsSatisfied,
    int EvaluationCount);
