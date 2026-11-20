using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SistemaAnalisisOpiniones.Data.Models;
using SistemaAnalisisOpiniones.Extraction.Configuration;
using SistemaAnalisisOpiniones.Extraction.Services;
using SistemaAnalisisOpiniones.Load.CsvModels;
using SistemaAnalisisOpiniones.Load.Services;
using SistemaAnalisisOpiniones.Load.Validators;

namespace SistemaAnalisisOpiniones.Load.Processors;

public sealed class ClienteProcessor(
    IValidatedCsvReader reader,
    EtlReport report,
    BatchWriter writer,
    SistemaAnalisisOpinionesContext db,
    IOptions<CsvFilesOptions> files,
    IClienteCsvValidator validator,
    IRecordValidator v) : CsvProcessor<ClienteCsvRecord, Cliente>(reader, report, writer)
{
    protected override string FileName => files.Value.Clientes;
    protected override bool Identity => true;

    private Dictionary<int, Cliente> existing = [];
    private HashSet<string?> emails = new(StringComparer.OrdinalIgnoreCase);

    protected override async Task PrepareAsync(CancellationToken ct)
    {
        existing = await db.Clientes.AsNoTracking().ToDictionaryAsync(x => x.IdCliente, ct);
        emails = existing.Values.Select(x => (string?)x.Email).ToHashSet(StringComparer.OrdinalIgnoreCase);
    }

    protected override Cliente? Transform(ClienteCsvRecord r)
    {
        if (!validator.IsValid(r, out var error))
            throw new InvalidDataException(error);
        var e = new Cliente
        {
            IdCliente = v.Id(r.IdCliente, "IdCliente"),
            Nombre = v.Text(r.Nombre, "Nombre", 150),
            Email = string.IsNullOrWhiteSpace(r.Email) ? null! : r.Email.Trim().ToLowerInvariant()
        };
        if (existing.TryGetValue(e.IdCliente, out var old))
        {
            if (old.Nombre != e.Nombre || !string.Equals(old.Email, e.Email, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("IdCliente repetido con datos diferentes.");
            return null;
        }

        if (!emails.Add(e.Email))
            throw new InvalidDataException(e.Email is null
                ? "La restricción uq_cliente_email permite un solo cliente con email NULL; ya existe uno."
                : "Email ya asociado a otro cliente.");
        existing.Add(e.IdCliente, e);
        return e;
    }
}

public sealed class ProductoProcessor(
    IValidatedCsvReader reader,
    EtlReport report,
    BatchWriter writer,
    SistemaAnalisisOpinionesContext db,
    IOptions<CsvFilesOptions> files,
    IRecordValidator v) : CsvProcessor<ProductoCsvRecord, Producto>(reader, report, writer)
{
    protected override string FileName => files.Value.Productos;
    protected override bool Identity => true;

    private Dictionary<int, Producto> existing = [];
    private Dictionary<string, Categorium> categories = new(StringComparer.OrdinalIgnoreCase);

    protected override async Task PrepareAsync(CancellationToken ct)
    {
        existing = await db.Productos.AsNoTracking().Include(x => x.IdCategoriaNavigation).ToDictionaryAsync(
            x => x.IdProducto, ct);
        categories = (await db.Categoria.AsNoTracking().ToListAsync(ct))
            .ToDictionary(x => v.Text(x.NombreCategoria, "Categoría", 100), StringComparer.OrdinalIgnoreCase);
    }

    protected override Producto? Transform(ProductoCsvRecord r)
    {
        var id = v.Id(r.IdProducto, "IdProducto");
        var name = v.Text(r.Nombre, "Nombre", 150);
        var category = v.Text(r.Categoria, "Categoría", 100);
        if (existing.TryGetValue(id, out var old))
        {
            if (old.Nombre != name || !string.Equals(old.IdCategoriaNavigation.NombreCategoria, category,
                StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("IdProducto repetido con datos diferentes.");
            return null;
        }

        if (!categories.TryGetValue(category, out var cat))
        {
            cat = new Categorium
            {
                NombreCategoria = category
            };
            categories.Add(category, cat);
        }

        var e = new Producto
        {
            IdProducto = id,
            Nombre = name,
            IdCategoria = cat.IdCategoria,
            IdCategoriaNavigation = cat
        };
        existing.Add(id, e);
        return e;
    }
}

public sealed class FuenteDatosProcessor(
    IValidatedCsvReader reader,
    EtlReport report,
    BatchWriter writer,
    SistemaAnalisisOpinionesContext db,
    IOptions<CsvFilesOptions> files,
    IRecordValidator v) : CsvProcessor<FuenteCsvRecord, FuenteDato>(reader, report, writer)
{
    protected override string FileName => files.Value.FuentesDatos;

    private Dictionary<string, FuenteDato> existing = new(StringComparer.OrdinalIgnoreCase);
    private Dictionary<string, TipoFuente> types = new(StringComparer.OrdinalIgnoreCase);

    protected override async Task PrepareAsync(CancellationToken ct)
    {
        existing = (await db.FuenteDatos.AsNoTracking().Include(x => x.IdTipoFuenteNavigation).ToListAsync(ct))
            .ToDictionary(x => x.IdFuente, StringComparer.OrdinalIgnoreCase);
        types = (await db.TipoFuentes.AsNoTracking().ToListAsync(ct))
            .ToDictionary(x => v.Text(x.NombreTipoFuente, "TipoFuente", 100), StringComparer.OrdinalIgnoreCase);
    }

    protected override FuenteDato? Transform(FuenteCsvRecord r)
    {
        var id = v.Text(r.IdFuente, "IdFuente", 20);
        var type = v.Text(r.TipoFuente, "TipoFuente", 100);
        var date = v.Date(r.FechaCarga);
        if (existing.TryGetValue(id, out var old))
        {
            if (old.FechaCarga != date || !string.Equals(old.IdTipoFuenteNavigation.NombreTipoFuente, type,
                StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("IdFuente repetido con datos diferentes.");
            return null;
        }

        if (!types.TryGetValue(type, out var t))
        {
            t = new TipoFuente
            {
                NombreTipoFuente = type
            };
            types.Add(type, t);
        }

        var e = new FuenteDato
        {
            IdFuente = id,
            FechaCarga = date,
            IdTipoFuente = t.IdTipoFuente,
            IdTipoFuenteNavigation = t
        };
        existing.Add(id, e);
        return e;
    }
}
