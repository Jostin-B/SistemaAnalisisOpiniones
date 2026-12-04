namespace SistemaAnalisisOpiniones.Load.Facts;

public sealed record FactOpinionRow(
    int ProductId,
    int? ClientId,
    int DateId,
    int SourceId,
    int ClassificationId,
    string OriginId,
    int OpinionCount);
