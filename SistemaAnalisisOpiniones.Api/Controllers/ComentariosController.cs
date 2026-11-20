using Microsoft.AspNetCore.Mvc;
using SistemaAnalisisOpiniones.Api.Models;
using SistemaAnalisisOpiniones.Api.Services;

namespace SistemaAnalisisOpiniones.Api.Controllers;

[ApiController]
[Route("api/comentarios")]
public sealed class ComentariosController(IComentarioService service) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<ComentarioDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<IReadOnlyList<ComentarioDto>>> Get(CancellationToken cancellationToken)
    {
        var comments = await service.GetAsync(cancellationToken);
        return Ok(comments);
    }
}
