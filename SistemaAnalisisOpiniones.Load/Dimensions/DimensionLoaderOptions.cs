namespace SistemaAnalisisOpiniones.Load.Dimensions;

public sealed class DimensionLoaderOptions
{
    public string SourceConnectionString { get; set; } = string.Empty;
    public string WarehouseConnectionString { get; set; } = string.Empty;
}
