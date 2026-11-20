using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Options;
using SistemaAnalisisOpiniones.Load.Configuration;

namespace SistemaAnalisisOpiniones.Load.Services;

public interface IKeywordClassifier
{
    string Classify(string text);
}

public sealed class KeywordClassifier : IKeywordClassifier
{
    public string Classify(string text)
    {
        var normalized = string.Concat(text.Normalize(NormalizationForm.FormD)
            .Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark))
            .ToLowerInvariant();
        var negative = Regex.Matches(normalized,
            @"\b(mal[oa]?|pesim[oa]|insatisfecho|defectuoso|rompio|decepcion\w*|no cumple|no recomiendo|no funciona)\b")
            .Count;
        var positive = Regex.Matches(normalized,
            @"\b(excelente|perfect[oa]|recomendable|satisfecho|encant[oa]|gran|bueno|buena)\b")
            .Count;
        return negative > positive ? "Negativa" : positive > negative ? "Positiva" : "Neutra";
    }
}

public sealed class OpinionNormalization(IOptions<EtlOptions> options)
{
    public int? Identifier(string? raw, HashSet<int> keys, bool client, bool optional = false)
    {
        var value = raw?.Trim() ?? "";
        if (value.Length == 0 && optional)
            return null;
        var prefix = client ? options.Value.ClientPrefix : options.Value.ProductPrefix;
        if (prefix.Length > 0 && value.StartsWith(prefix, StringComparison.Ordinal))
            value = value[prefix.Length..];
        if (!Regex.IsMatch(value, @"^[0-9]+$") || !int.TryParse(value, out var id) || id <= 0 || !keys.Contains(id))
            throw new InvalidDataException(
                $"{(client ? "Cliente" : "Producto")} de origen '{raw}' no corresponde a una PK existente.");
        return id;
    }

    public string Source(
        string raw,
        HashSet<string> keys,
        IReadOnlyDictionary<string, string>? sourceTypes = null)
    {
        var value = raw.Trim();
        if (keys.TryGetValue(value, out var direct))
            return direct;
        var matches = options.Value.SourceMappings.Where(x => string.Equals(x.Key, value,
            StringComparison.OrdinalIgnoreCase))
            .ToList();
        if (matches.Count == 1 && keys.TryGetValue(matches[0].Value, out var mapped))
            return mapped;
        var typeMapping = options.Value.SourceTypeMappings.Where(x => string.Equals(x.Key, value,
            StringComparison.OrdinalIgnoreCase))
            .ToList();
        if (typeMapping.Count == 1 && sourceTypes != null)
        {
            var candidates = sourceTypes.Where(x => string.Equals(x.Value.Trim(), typeMapping[0].Value,
                StringComparison.OrdinalIgnoreCase))
                .Select(x => x.Key)
                .ToList();
            if (candidates.Count == 1)
                return candidates[0];
            if (candidates.Count > 1)
                throw new InvalidDataException(
                    $"IdFuente ambiguo: '{value}' corresponde al tipo '{typeMapping[0].Value}', con {candidates.Count} fuentes candidatas.");
            throw new InvalidDataException($"No existe IdFuente del tipo '{typeMapping[0].Value}'.");
        }

        throw new InvalidDataException(
            $"Fuente '{value}': falta correspondencia explícita e inequívoca con fuente_datos. Configurar Etl:SourceMappings.");
    }
}
