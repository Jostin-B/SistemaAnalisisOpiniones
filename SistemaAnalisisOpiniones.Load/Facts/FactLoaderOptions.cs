namespace SistemaAnalisisOpiniones.Load.Facts;

public sealed class FactLoaderOptions
{
    public string SourceConnectionString { get; set; } = string.Empty;
    public string WarehouseConnectionString { get; set; } = string.Empty;
}
