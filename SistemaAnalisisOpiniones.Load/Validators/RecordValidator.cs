using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Options;
using SistemaAnalisisOpiniones.Load.Configuration;

namespace SistemaAnalisisOpiniones.Load.Validators;

public interface IRecordValidator
{
    string Text(string? value, string field, int max = int.MaxValue, bool optional = false);
    int Id(string value, string field);
    long LongId(string value, string field);
    DateOnly Date(string value);
    short Score(string value);
    string SourceId(string value, bool client, bool optional = false);
}

public sealed class RecordValidator(IOptions<EtlOptions> options) : IRecordValidator
{
    public string Text(string? value, string field, int max = int.MaxValue, bool optional = false)
    {
        var text = Regex.Replace(value?.Trim() ?? "", @"\s+", " ");
        if ((!optional && text.Length == 0) || text.Length > max)
            throw new InvalidDataException($"{field}: obligatorio o longitud máxima {max} excedida.");
        return text;
    }

    public int Id(string value, string field) =>
        int.TryParse(value.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out var id) && id > 0
            ? id
            : throw new InvalidDataException($"{field}: identificador inválido.");

    public long LongId(string value, string field) =>
        long.TryParse(value.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out var id) && id > 0
            ? id
            : throw new InvalidDataException($"{field}: identificador inválido.");

    public DateOnly Date(string value) =>
        DateOnly.TryParseExact(value.Trim(), options.Value.DateFormats, CultureInfo.InvariantCulture,
            DateTimeStyles.None, out var date)
            ? date
            : throw new InvalidDataException("Fecha inválida.");

    public short Score(string value) =>
        short.TryParse(value.Trim(), out var n) && n is >= 1 and <= 5
            ? n
            : throw new InvalidDataException("Puntaje fuera de 1–5.");

    public string SourceId(string value, bool client, bool optional = false)
    {
        var text = Text(value, client ? "IdCliente" : "IdProducto", 30, optional);
        if (optional && text.Length == 0)
            return text;
        var prefix = client ? options.Value.ClientPrefix : options.Value.ProductPrefix;
        var number = prefix.Length > 0 && text.StartsWith(prefix, StringComparison.Ordinal)
            ? text[prefix.Length..]
            : text;
        Id(number, client ? "IdCliente" : "IdProducto");
        return text;
    }
}
