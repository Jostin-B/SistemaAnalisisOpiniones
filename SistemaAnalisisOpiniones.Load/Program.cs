using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SistemaAnalisisOpiniones.Data.Models;
using SistemaAnalisisOpiniones.Extraction.Abstractions;
using SistemaAnalisisOpiniones.Extraction.Configuration;
using SistemaAnalisisOpiniones.Extraction.Extractors;
using SistemaAnalisisOpiniones.Extraction.Models;
using SistemaAnalisisOpiniones.Extraction.Orchestration;
using SistemaAnalisisOpiniones.Extraction.Services;
using SistemaAnalisisOpiniones.Extraction.Staging;
using SistemaAnalisisOpiniones.Load;
using SistemaAnalisisOpiniones.Load.Configuration;
using SistemaAnalisisOpiniones.Load.Dimensions;
using SistemaAnalisisOpiniones.Load.Facts;
using SistemaAnalisisOpiniones.Load.Processors;
using SistemaAnalisisOpiniones.Load.Services;
using SistemaAnalisisOpiniones.Load.Validators;

var runLegacyEtl = args.Contains("--run-legacy-etl", StringComparer.Ordinal);
var loadDimensions = args.Contains("--load-dimensions", StringComparer.Ordinal);
var loadFacts = args.Contains("--load-facts", StringComparer.Ordinal);
var configurationArgs = args.Where(arg => arg != "--verify-api-extraction"
    && arg != "--verify-database-extraction"
    && arg != "--verify-csv-extraction"
    && arg != "--verify-extraction-pipeline"
    && arg != "--load-dimensions"
    && arg != "--load-facts"
    && arg != "--run-legacy-etl").ToArray();
var builder = Host.CreateApplicationBuilder(configurationArgs);

builder.Services.Configure<CsvFilesOptions>(builder.Configuration.GetSection("CsvFiles"));
builder.Services.AddOptions<EtlOptions>()
    .Bind(builder.Configuration.GetSection("Etl"))
    .Validate(
        x => x.BatchSize > 0
            && !string.IsNullOrWhiteSpace(x.ReportDirectory)
            && x.DateFormats.Length > 0,
        "Configuración ETL inválida")
    .ValidateOnStart();

builder.Services.AddSingleton<ICsvFileService, CsvFileService>();
builder.Services.AddSingleton<IClienteCsvValidator, ClienteCsvValidator>();
builder.Services.AddSingleton<IRecordValidator, RecordValidator>();
builder.Services.AddSingleton<IKeywordClassifier, KeywordClassifier>();
builder.Services.AddSingleton<OpinionNormalization>();

builder.Services.AddScoped<EtlReport>();
builder.Services.AddScoped<IValidatedCsvReader, ValidatedCsvReader>();
builder.Services.AddScoped<IExtractor<EncuestaExtractDto>, CsvExtractor>();
builder.Services.AddOptions<ExtractionStagingOptions>()
    .Bind(builder.Configuration.GetSection("ExtractionStaging"))
    .Validate(options => !string.IsNullOrWhiteSpace(options.BasePath), "Falta la ruta staging.")
    .Validate(options => new[] { options.EncuestasFile, options.ResenasFile, options.ComentariosFile }
        .All(name => !string.IsNullOrWhiteSpace(name) && name == Path.GetFileName(name)
            && name.IndexOfAny(Path.GetInvalidFileNameChars()) < 0 && name is not "." and not ".."),
        "Los archivos staging deben tener nombres simples válidos.")
    .Validate(options => new[] { options.EncuestasFile, options.ResenasFile, options.ComentariosFile }
        .Distinct(StringComparer.OrdinalIgnoreCase).Count() == 3,
        "Cada fuente debe tener un archivo staging diferente.");
builder.Services.AddScoped<IStagingWriter, JsonStagingWriter>();
builder.Services.AddScoped<ExtractionOrchestrator>();
builder.Services.AddScoped<BatchWriter>();

builder.Services.AddScoped<ICsvProcessor, ClienteProcessor>();
builder.Services.AddScoped<ICsvProcessor, ProductoProcessor>();
builder.Services.AddScoped<ICsvProcessor, FuenteDatosProcessor>();
builder.Services.AddScoped<ICsvProcessor, EncuestaProcessor>();
builder.Services.AddScoped<ICsvProcessor, ResenaWebProcessor>();
builder.Services.AddScoped<ICsvProcessor, ComentarioSocialProcessor>();

builder.Services.AddScoped<IOpinionProcessor, OpinionProcessor>();
builder.Services.AddScoped<IEtlOrchestrator, EtlOrchestrator>();

var connectionString = builder.Configuration.GetConnectionString("SistemaAnalisisOpiniones")
    ?? throw new InvalidOperationException("Falta la conexión configurada SistemaAnalisisOpiniones.");
var warehouseConnectionString = builder.Configuration.GetConnectionString("DWAnalisisOpiniones")
    ?? throw new InvalidOperationException("Falta la conexión configurada DWAnalisisOpiniones.");

builder.Services.AddOptions<DimensionLoaderOptions>()
    .Configure(options =>
    {
        options.SourceConnectionString = connectionString;
        options.WarehouseConnectionString = warehouseConnectionString;
    })
    .Validate(options => !string.IsNullOrWhiteSpace(options.SourceConnectionString)
        && !string.IsNullOrWhiteSpace(options.WarehouseConnectionString),
        "Faltan conexiones para la carga dimensional.");
builder.Services.AddScoped<IDimensionLoader, DimensionLoader>();
builder.Services.AddOptions<FactLoaderOptions>()
    .Configure(options =>
    {
        options.SourceConnectionString = connectionString;
        options.WarehouseConnectionString = warehouseConnectionString;
    })
    .Validate(options => !string.IsNullOrWhiteSpace(options.SourceConnectionString)
        && !string.IsNullOrWhiteSpace(options.WarehouseConnectionString),
        "Faltan conexiones para la carga de Facts.");
builder.Services.AddScoped<IFactLoader, FactLoader>();

builder.Services.AddOptions<DatabaseExtractionOptions>()
    .Configure(options => options.ConnectionString = connectionString)
    .Validate(options => !string.IsNullOrWhiteSpace(options.ConnectionString), "Falta la conexión relacional.");
builder.Services.AddScoped<IExtractor<ResenaExtractDto>, DatabaseExtractor>();
builder.Services.AddDbContext<SistemaAnalisisOpinionesContext>(options =>
    options.UseSqlServer(connectionString));

builder.Services.AddOptions<ComentariosApiOptions>()
    .Bind(builder.Configuration.GetSection("ExternalApis:Comentarios"))
    .Validate(options => Uri.TryCreate(options.BaseUrl, UriKind.Absolute, out var uri)
        && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps),
        "ExternalApis:Comentarios:BaseUrl debe ser una URL HTTP o HTTPS absoluta.")
    .Validate(options => double.IsFinite(options.TimeoutSeconds)
        && options.TimeoutSeconds > 0 && options.TimeoutSeconds <= int.MaxValue / 1000d,
        "ExternalApis:Comentarios:TimeoutSeconds debe ser un tiempo positivo válido.");
builder.Services.AddHttpClient(ApiExtractor.ClientName, (services, client) =>
{
    var options = services.GetRequiredService<IOptions<ComentariosApiOptions>>().Value;
    client.BaseAddress = new Uri(options.BaseUrl.TrimEnd('/') + "/");
    client.Timeout = TimeSpan.FromSeconds(options.TimeoutSeconds);
});
builder.Services.AddScoped<IExtractor<ComentarioExtractDto>, ApiExtractor>();
if (loadFacts)
{
    using var host = builder.Build();
    await using var scope = host.Services.CreateAsyncScope();
    using var cancellation = new CancellationTokenSource();
    ConsoleCancelEventHandler cancelHandler = (_, eventArgs) =>
    {
        eventArgs.Cancel = true;
        cancellation.Cancel();
    };
    Console.CancelKeyPress += cancelHandler;

    try
    {
        var loader = scope.ServiceProvider.GetRequiredService<IFactLoader>();
        var result = await loader.LoadAsync(cancellation.Token);
        foreach (var fact in new[] { result.Opinions, result.Satisfaction })
        {
            Console.WriteLine(
                $"{fact.Fact}: leídos={fact.Read}; válidos={fact.Valid}; rechazados={fact.Rejected}; " +
                $"cargados={fact.Loaded}; insertados={fact.Inserted}; actualizados={fact.Updated}; " +
                $"sin_cambios={fact.Unchanged}; total_final={fact.FinalTotal}");
        }

        foreach (var group in result.Rejections
                     .GroupBy(item => new { item.Fact, item.Reason })
                     .OrderBy(group => group.Key.Fact)
                     .ThenBy(group => group.Key.Reason))
        {
            Console.WriteLine(
                $"RECHAZOS: fact={group.Key.Fact}; motivo={group.Key.Reason}; cantidad={group.Count()}");
        }

        Console.WriteLine($"CARGA_FACTS_OK; duración={result.Duration.TotalMilliseconds:F2} ms; código_salida=0.");
        Environment.ExitCode = 0;
    }
    catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
    {
        Console.Error.WriteLine("Carga de Facts cancelada; código_salida=130.");
        Environment.ExitCode = 130;
    }
    catch (Exception ex)
    {
        Console.Error.WriteLine($"Carga de Facts fallida: {ex.GetType().Name}; código_salida=1.");
        Environment.ExitCode = 1;
    }
    finally
    {
        Console.CancelKeyPress -= cancelHandler;
    }

    return;
}

if (loadDimensions)
{
    using var host = builder.Build();
    await using var scope = host.Services.CreateAsyncScope();
    using var cancellation = new CancellationTokenSource();
    ConsoleCancelEventHandler cancelHandler = (_, eventArgs) =>
    {
        eventArgs.Cancel = true;
        cancellation.Cancel();
    };
    Console.CancelKeyPress += cancelHandler;

    try
    {
        var loader = scope.ServiceProvider.GetRequiredService<IDimensionLoader>();
        var result = await loader.LoadAsync(cancellation.Token);
        foreach (var dimension in result.Dimensions)
        {
            Console.WriteLine(
                $"{dimension.Dimension}: insertados={dimension.Inserted}; actualizados={dimension.Updated}; " +
                $"sin_cambios={dimension.Unchanged}; total_final={dimension.FinalTotal}");
        }

        Console.WriteLine($"CARGA_DIMENSIONAL_OK; duración={result.Duration.TotalMilliseconds:F2} ms.");
        Environment.ExitCode = 0;
    }
    catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
    {
        Console.Error.WriteLine("Carga dimensional cancelada.");
        Environment.ExitCode = 130;
    }
    catch (Exception ex)
    {
        Console.Error.WriteLine($"Carga dimensional fallida: {ex.GetType().Name}.");
        Environment.ExitCode = 1;
    }
    finally
    {
        Console.CancelKeyPress -= cancelHandler;
    }

    return;
}

if (args.Contains("--verify-database-extraction", StringComparer.Ordinal))
{
    using var host = builder.Build();
    await using var scope = host.Services.CreateAsyncScope();
    using var cancellation = new CancellationTokenSource();
    ConsoleCancelEventHandler cancelHandler = (_, eventArgs) =>
    {
        eventArgs.Cancel = true;
        cancellation.Cancel();
    };
    Console.CancelKeyPress += cancelHandler;

    try
    {
        var extractor = scope.ServiceProvider.GetRequiredService<IExtractor<ResenaExtractDto>>();
        long count = 0;
        await foreach (var review in extractor.ExtractAsync(cancellation.Token))
            count++;

        Console.WriteLine($"Verificación de solo lectura: {count} reseñas extraídas.");
    }
    finally
    {
        Console.CancelKeyPress -= cancelHandler;
    }

    return;
}

if (args.Contains("--verify-api-extraction", StringComparer.Ordinal))
{
    using var host = builder.Build();
    await using var scope = host.Services.CreateAsyncScope();
    using var cancellation = new CancellationTokenSource();
    ConsoleCancelEventHandler cancelHandler = (_, eventArgs) =>
    {
        eventArgs.Cancel = true;
        cancellation.Cancel();
    };
    Console.CancelKeyPress += cancelHandler;

    try
    {
        var extractor = scope.ServiceProvider.GetRequiredService<IExtractor<ComentarioExtractDto>>();
        long count = 0;
        long nullClients = 0;
        await foreach (var comment in extractor.ExtractAsync(cancellation.Token))
        {
            count++;
            if (comment.IdClienteOrigen is null)
                nullClients++;
        }

        Console.WriteLine(
            $"Verificación de solo lectura: {count} comentarios extraídos; {nullClients} clientes NULL.");
    }
    finally
    {
        Console.CancelKeyPress -= cancelHandler;
    }

    return;
}

if (args.Contains("--verify-csv-extraction", StringComparer.Ordinal))
{
    using var host = builder.Build();
    await using var scope = host.Services.CreateAsyncScope();
    using var cancellation = new CancellationTokenSource();
    ConsoleCancelEventHandler cancelHandler = (_, eventArgs) =>
    {
        eventArgs.Cancel = true;
        cancellation.Cancel();
    };
    Console.CancelKeyPress += cancelHandler;

    try
    {
        var extractor = scope.ServiceProvider.GetRequiredService<IExtractor<EncuestaExtractDto>>();
        long count = 0;
        await foreach (var survey in extractor.ExtractAsync(cancellation.Token))
            count++;

        Console.WriteLine($"Verificación de solo lectura: {count} encuestas extraídas.");
    }
    finally
    {
        Console.CancelKeyPress -= cancelHandler;
    }

    return;
}

if (args.Contains("--verify-extraction-pipeline", StringComparer.Ordinal))
{
    using var host = builder.Build();
    await using var scope = host.Services.CreateAsyncScope();
    using var cancellation = new CancellationTokenSource();
    ConsoleCancelEventHandler cancelHandler = (_, eventArgs) =>
    {
        eventArgs.Cancel = true;
        cancellation.Cancel();
    };
    Console.CancelKeyPress += cancelHandler;

    try
    {
        var orchestrator = scope.ServiceProvider.GetRequiredService<ExtractionOrchestrator>();
        var result = await orchestrator.RunAsync(cancellation.Token);
        foreach (var source in new[] { result.Csv, result.Database, result.Api })
        {
            Console.WriteLine(
                $"{source.SourceName}: éxito={source.Success}; registros={source.Records}; " +
                $"duración={source.Duration.TotalMilliseconds:F2} ms; archivo={source.OutputPath ?? "(no publicado)"}");
            if (source.Error is not null)
                Console.Error.WriteLine($"Error en {source.SourceName}: {source.Error.GetType().Name}");
        }

        Console.WriteLine(
            $"TOTAL: {result.TotalRecords}; éxito={result.Success}; duración global={result.Duration.TotalMilliseconds:F2} ms.");
        Environment.ExitCode = result.Success ? 0 : 1;
    }
    finally
    {
        Console.CancelKeyPress -= cancelHandler;
    }

    return;
}

if (runLegacyEtl)
    builder.Services.AddHostedService<LegacyEtlWorker>();
else
    builder.Services.AddHostedService<Worker>();

await builder.Build().RunAsync();
