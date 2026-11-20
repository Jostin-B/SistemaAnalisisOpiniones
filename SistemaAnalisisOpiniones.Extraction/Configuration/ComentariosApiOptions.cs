namespace SistemaAnalisisOpiniones.Extraction.Configuration;

public sealed class ComentariosApiOptions
{
    public string BaseUrl { get; set; } = string.Empty;
    public double TimeoutSeconds { get; set; } = 100;
}
