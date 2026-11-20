namespace SistemaAnalisisOpiniones.Extraction.Models;

public sealed class EncuestaExtractDto
{
    public string IdOpinion { get; init; } = string.Empty;
    public string IdCliente { get; init; } = string.Empty;
    public string IdProducto { get; init; } = string.Empty;
    public string Fecha { get; init; } = string.Empty;
    public string Comentario { get; init; } = string.Empty;
    public string Clasificacion { get; init; } = string.Empty;
    public string Puntaje { get; init; } = string.Empty;
    public string Fuente { get; init; } = string.Empty;
}
