namespace SistemaAnalisisOpiniones.Extraction.Models;

public sealed record ExtractionRunResult(
    StagingWriteResult Csv,
    StagingWriteResult Database,
    StagingWriteResult Api,
    TimeSpan Duration)
{
    public long TotalRecords => Csv.Records + Database.Records + Api.Records;
    public bool Success => Csv.Success && Database.Success && Api.Success;
}
