namespace SistemaAnalisisOpiniones.Extraction.Models;

public sealed class ComentarioExtractDto
{
    public string IdComment { get; init; } = string.Empty;
    public string? IdClienteOrigen { get; init; }
    public string IdProductoOrigen { get; init; } = string.Empty;
    public string? FuenteOrigen { get; init; }
    public DateTime Fecha { get; init; }
    public string Comentario { get; init; } = string.Empty;
}
