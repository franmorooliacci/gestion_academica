using GestionAcademica.Api.Authorization;
using GestionAcademica.Application.UseCases.GestionAcademica;
using GestionAcademica.Shared.Contracts.DTOs;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GestionAcademica.Api.Controllers;

[ApiController]
[Route("api/examenes")]
public sealed class ExamenesController : ApiControllerBase
{
    private readonly ISender _sender;
    public ExamenesController(ISender sender) => _sender = sender;

    // ---------- Mesas de examen ----------

    [HttpGet]
    [Authorize]
    public async Task<ActionResult<List<ExamenDto>>> GetAll(
        [FromQuery] int? idMateria, [FromQuery] int? idPeriodo, CancellationToken ct)
        => Ok(await _sender.Send(new GetExamenesQuery(idMateria, idPeriodo), ct));

    [HttpGet("{id:int}")]
    [Authorize]
    public async Task<ActionResult<ExamenDto>> GetById(int id, CancellationToken ct)
        => Ok(await _sender.Send(new GetExamenByIdQuery(id), ct));

    // Inscripciones del propio alumno a todos los finales, para mostrar el estado
    // en la lista de mesas sin una llamada por mesa.
    [HttpGet("mis-inscripciones")]
    [Authorize(Policy = Policies.Alumno)]
    public async Task<ActionResult<List<InscripcionExamenDto>>> GetMisInscripciones(CancellationToken ct)
        => Ok(await _sender.Send(new GetInscripcionesExamenQuery(null, SolicitanteActual), ct));

    [HttpPost]
    [Authorize(Policy = Policies.Administrativo)]
    public async Task<ActionResult<ExamenDto>> Create([FromBody] CrearExamenRequest request, CancellationToken ct)
    {
        var dto = await _sender.Send(new CreateExamenCommand(request), ct);
        return CreatedAtAction(nameof(GetById), new { id = dto.Id }, dto);
    }

    [HttpPut("{id:int}")]
    [Authorize(Policy = Policies.Administrativo)]
    public async Task<ActionResult<ExamenDto>> Update(int id, [FromBody] ActualizarExamenRequest request, CancellationToken ct)
        => Ok(await _sender.Send(new UpdateExamenCommand(id, request), ct));

    [HttpDelete("{id:int}")]
    [Authorize(Policy = Policies.Administrativo)]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        await _sender.Send(new DeleteExamenCommand(id), ct);
        return NoContent();
    }

    // ---------- Inscripciones a final ----------

    [HttpGet("{id:int}/inscripciones")]
    [Authorize]
    public async Task<ActionResult<List<InscripcionExamenDto>>> GetInscripciones(int id, CancellationToken ct)
        => Ok(await _sender.Send(
            new GetInscripcionesExamenQuery(id, SolicitanteActual), ct));

    [HttpPost("{id:int}/inscripciones")]
    [Authorize(Policy = Policies.Alumno)]
    public async Task<ActionResult<InscripcionExamenDto>> Inscribir(
        int id, [FromBody] CrearInscripcionExamenRequest request, CancellationToken ct)
        => Ok(await _sender.Send(
            new CreateInscripcionExamenCommand(request with { IdExamen = id }, SolicitanteActual), ct));

    [HttpDelete("{id:int}/inscripciones/{idInscripcion:int}")]
    [Authorize(Policy = Policies.Alumno)]
    public async Task<IActionResult> DarDeBaja(int id, int idInscripcion, CancellationToken ct)
    {
        await _sender.Send(new BajaInscripcionExamenCommand(idInscripcion, SolicitanteActual), ct);
        return NoContent();
    }

    // ---------- Cierre de acta ----------

    [HttpPatch("{id:int}/acta")]
    [Authorize(Policy = Policies.Profesor)]
    public async Task<ActionResult<List<InscripcionExamenDto>>> CerrarActa(
        int id, [FromBody] CerrarActaExamenRequest request, CancellationToken ct)
        => Ok(await _sender.Send(
            new CerrarActaExamenCommand(id, request, SolicitanteActual), ct));

    /// <summary>Acta oficial en PDF (server-side). Solo el profesor asignado a la materia.</summary>
    [HttpGet("{id:int}/acta/pdf")]
    [Authorize(Policy = Policies.Profesor)]
    public async Task<IActionResult> DescargarActa(int id, CancellationToken ct)
    {
        var archivo = await _sender.Send(
            new DescargarActaExamenPdfQuery(id, SolicitanteActual), ct);

        return File(archivo.Contenido, archivo.ContentType, archivo.NombreArchivo);
    }
}
