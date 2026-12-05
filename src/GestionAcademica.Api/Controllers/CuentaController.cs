using GestionAcademica.Application.UseCases.GestionAcademica;
using GestionAcademica.Shared.Contracts.DTOs;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GestionAcademica.Api.Controllers;

/// <summary>
/// Operaciones del propio usuario autenticado. La identidad se resuelve siempre desde
/// el token, nunca desde un parámetro de la ruta o del cuerpo.
/// </summary>
[ApiController]
[Route("api/cuenta")]
[Authorize]
public sealed class CuentaController : ApiControllerBase
{
    private readonly ISender _sender;
    public CuentaController(ISender sender) => _sender = sender;

    [HttpGet("persona")]
    public async Task<ActionResult<PersonaDto>> GetPersona(CancellationToken ct)
        => Ok(await _sender.Send(new GetMiPersonaQuery(SolicitanteActual), ct));

    /// <summary>Actualiza los datos personales propios; no permite cambiar roles ni estado.</summary>
    [HttpPut("persona")]
    public async Task<ActionResult<PersonaDto>> UpdatePersona(
        [FromBody] ActualizarPersonaRequest request, CancellationToken ct)
        => Ok(await _sender.Send(new UpdateMiPersonaCommand(SolicitanteActual, request), ct));

    [HttpGet("estado-academico")]
    public async Task<ActionResult<EstadoAcademicoDto>> GetEstadoAcademico(CancellationToken ct)
        => Ok(await _sender.Send(new GetMiEstadoAcademicoQuery(SolicitanteActual), ct));
}
