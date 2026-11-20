using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using SistemaAnalisisOpiniones.Extraction.Configuration;

namespace SistemaAnalisisOpiniones.Extraction.Services;

public class CsvFileService : ICsvFileService
{
    private readonly CsvFilesOptions _options;
    private readonly IHostEnvironment _environment;

    public CsvFileService(IOptions<CsvFilesOptions> options, IHostEnvironment environment)
    {
        _options = options.Value;
        _environment = environment;
    }

    public string GetFullPath(string fileName)
    {
        return Path.Combine(_environment.ContentRootPath, _options.BasePath, fileName);
    }
}
