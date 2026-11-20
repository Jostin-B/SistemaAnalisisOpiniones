namespace SistemaAnalisisOpiniones.Extraction.Configuration;

public class CsvFilesOptions
{
    public string BasePath { get; set; } = string.Empty;
    public string Clientes { get; set; } = string.Empty;
    public string Productos { get; set; } = string.Empty;
    public string FuentesDatos { get; set; } = string.Empty;
    public string Encuestas { get; set; } = string.Empty;
    public string ResenasWeb { get; set; } = string.Empty;
    public string ComentariosSociales { get; set; } = string.Empty;
}
