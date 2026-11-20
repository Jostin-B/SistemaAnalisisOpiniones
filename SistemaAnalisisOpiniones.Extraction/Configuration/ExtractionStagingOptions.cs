namespace SistemaAnalisisOpiniones.Extraction.Configuration;

public sealed class ExtractionStagingOptions
{
    public string BasePath { get; set; } = "Staging";
    public string EncuestasFile { get; set; } = "encuestas.jsonl";
    public string ResenasFile { get; set; } = "resenas.jsonl";
    public string ComentariosFile { get; set; } = "comentarios.jsonl";
}
