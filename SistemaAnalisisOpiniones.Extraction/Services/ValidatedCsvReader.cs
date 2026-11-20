using System.Globalization;
using System.Runtime.CompilerServices;
using CsvHelper;
using CsvHelper.Configuration;
using Microsoft.Extensions.Logging;

namespace SistemaAnalisisOpiniones.Extraction.Services;

public sealed class ValidatedCsvReader(
    ICsvFileService files,
    ILogger<ValidatedCsvReader> logger) : IValidatedCsvReader
{
    public async IAsyncEnumerable<CsvReadResult<T>> ReadAsync<T>(
        string file,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (string.IsNullOrWhiteSpace(file))
            throw new InvalidDataException("Nombre de archivo no configurado.");

        using var reader = new StreamReader(files.GetFullPath(file));
        using var csv = new CsvReader(reader, new CsvConfiguration(CultureInfo.InvariantCulture)
        {
            ExceptionMessagesContainRawData = false
        });

        var hasHeader = await csv.ReadAsync();
        cancellationToken.ThrowIfCancellationRequested();
        if (!hasHeader)
            throw new InvalidDataException("CSV vacío: faltan encabezados.");

        csv.ReadHeader();
        csv.ValidateHeader<T>();
        var headers = csv.HeaderRecord!;
        if (headers.Distinct(StringComparer.Ordinal).Count() != headers.Length)
            throw new InvalidDataException("Encabezados repetidos.");

        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var hasRow = await csv.ReadAsync();
            cancellationToken.ThrowIfCancellationRequested();
            if (!hasRow)
                yield break;

            var row = csv.Parser.Row;
            CsvReadResult<T> result;
            try
            {
                if (csv.Parser.Count != headers.Length)
                    throw new InvalidDataException("Número de columnas incorrecto.");

                result = new CsvReadResult<T>(row, csv.GetRecord<T>(), null);
            }
            catch (Exception ex) when (ex is CsvHelperException or InvalidDataException)
            {
                var error = ex is InvalidDataException ? ex.Message : "Registro CSV mal formado.";
                logger.LogDebug("CSV {Archivo}, fila {Fila}: {Motivo}", file, row, error);
                result = new CsvReadResult<T>(row, default, error);
            }

            yield return result;
        }
    }
}
