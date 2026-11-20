using CsvHelper.Configuration.Attributes;

namespace SistemaAnalisisOpiniones.Load.CsvModels;

public sealed class ProductoCsvRecord
{
    public string IdProducto { get; set; } = "";
    public string Nombre { get; set; } = "";

    [Name("Categoría")]
    public string Categoria { get; set; } = "";
}

public sealed class FuenteCsvRecord
{
    public string IdFuente { get; set; } = "";
    public string TipoFuente { get; set; } = "";
    public string FechaCarga { get; set; } = "";
}

public sealed class ResenaCsvRecord
{
    public string IdReview { get; set; } = "";
    public string IdCliente { get; set; } = "";
    public string IdProducto { get; set; } = "";
    public string Fecha { get; set; } = "";
    public string Comentario { get; set; } = "";
    public string Rating { get; set; } = "";
}

public sealed class SocialCsvRecord
{
    public string IdComment { get; set; } = "";
    public string IdCliente { get; set; } = "";
    public string IdProducto { get; set; } = "";
    public string Fuente { get; set; } = "";
    public string Fecha { get; set; } = "";
    public string Comentario { get; set; } = "";
}
