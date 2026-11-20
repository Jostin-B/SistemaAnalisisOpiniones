namespace SistemaAnalisisOpiniones.Extraction.Models;

public sealed record StagingWriteResult(
    string SourceName,
    string? OutputPath,
    long Records,
    TimeSpan Duration,
    Exception? Error = null)
{
    public bool Success => Error is null;
}
