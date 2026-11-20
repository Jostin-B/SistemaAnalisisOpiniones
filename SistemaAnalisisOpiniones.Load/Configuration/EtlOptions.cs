namespace SistemaAnalisisOpiniones.Load.Configuration;

public sealed class EtlOptions
{
    public int BatchSize { get; set; } = 250;
    public string ReportDirectory { get; set; } = "Reports";
    public string[] DateFormats { get; set; } = ["yyyy-MM-dd"];
    public string ClientPrefix { get; set; } = "C";
    public string ProductPrefix { get; set; } = "P";
    public Dictionary<string, string> SourceMappings { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, string> SourceTypeMappings { get; set; } = new(StringComparer.OrdinalIgnoreCase);
}
