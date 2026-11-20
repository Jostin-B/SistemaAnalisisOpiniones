namespace SistemaAnalisisOpiniones.Extraction.Models;

public sealed class ResenaExtractDto
{
    public string IdReview { get; init; } = string.Empty;
    public string? IdClienteOrigen { get; init; }
    public string? IdProductoOrigen { get; init; }
    public DateTime Fecha { get; init; }
    public string Comentario { get; init; } = string.Empty;
    public int? Rating { get; init; }
}
