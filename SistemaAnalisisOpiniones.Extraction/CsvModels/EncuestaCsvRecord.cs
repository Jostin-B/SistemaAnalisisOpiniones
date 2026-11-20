using CsvHelper.Configuration.Attributes;

namespace SistemaAnalisisOpiniones.Extraction.CsvModels;

public sealed class EncuestaCsvRecord
{
    public string IdOpinion { get; set; } = "";
    public string IdCliente { get; set; } = "";
    public string IdProducto { get; set; } = "";
    public string Fecha { get; set; } = "";
    public string Comentario { get; set; } = "";

    [Name("Clasificación")]
    public string Clasificacion { get; set; } = "";

    [Name("PuntajeSatisfacción")]
    public string Puntaje { get; set; } = "";
    public string Fuente { get; set; } = "";
}
