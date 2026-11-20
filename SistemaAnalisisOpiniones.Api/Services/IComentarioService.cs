using SistemaAnalisisOpiniones.Api.Models;

namespace SistemaAnalisisOpiniones.Api.Services;

public interface IComentarioService
{
    Task<IReadOnlyList<ComentarioDto>> GetAsync(CancellationToken cancellationToken = default);
}
