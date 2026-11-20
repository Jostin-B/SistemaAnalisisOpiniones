namespace SistemaAnalisisOpiniones.Extraction.Services;

public sealed record CsvReadResult<T>(long Row, T? Record, string? Error);
