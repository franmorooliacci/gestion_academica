using GestionAcademica.Application.Common;
using GestionAcademica.Application.Interfaces;
using GestionAcademica.Shared.Contracts.DTOs;
using MediatR;

namespace GestionAcademica.Application.UseCases.GestionAcademica;

// La identidad de estos casos de uso sale siempre del token (Solicitante). No existe
// un parámetro con el id de otra persona, así que el cliente no puede pedir datos ajenos.

public sealed record GetMiPersonaQuery(Solicitante Solicitante) : IRequest<PersonaDto>;

public sealed class GetMiPersonaQueryHandler : IRequestHandler<GetMiPersonaQuery, PersonaDto>
{
    private readonly IApplicationDbContext _db;
    public GetMiPersonaQueryHandler(IApplicationDbContext db) => _db = db;

    public Task<PersonaDto> Handle(GetMiPersonaQuery request, CancellationToken ct)
        => PersonaMapper.LoadDtoAsync(_db, request.Solicitante.IdPersona, ct);
}

/// <summary>
/// Edición de los datos propios. Fuerza <c>IdsRoles = null</c> y <c>Activo = null</c>:
/// el usuario no puede cambiar sus roles ni darse de baja a sí mismo.
/// </summary>
public sealed record UpdateMiPersonaCommand(Solicitante Solicitante, ActualizarPersonaRequest Request)
    : IRequest<PersonaDto>;

public sealed class UpdateMiPersonaCommandHandler : IRequestHandler<UpdateMiPersonaCommand, PersonaDto>
{
    private readonly IApplicationDbContext _db;
    public UpdateMiPersonaCommandHandler(IApplicationDbContext db) => _db = db;

    public Task<PersonaDto> Handle(UpdateMiPersonaCommand command, CancellationToken ct)
    {
        var request = command.Request with { IdsRoles = null, Activo = null };
        return PersonaReglas.ActualizarAsync(_db, command.Solicitante.IdPersona, request, ct);
    }
}

/// <summary>
/// Estado académico del propio alumno: una vista acotada del expediente, sin
/// asignaciones docentes ni datos de terceros.
/// </summary>
public sealed record GetMiEstadoAcademicoQuery(Solicitante Solicitante) : IRequest<EstadoAcademicoDto>;

public sealed class GetMiEstadoAcademicoQueryHandler
    : IRequestHandler<GetMiEstadoAcademicoQuery, EstadoAcademicoDto>
{
    private readonly IApplicationDbContext _db;
    public GetMiEstadoAcademicoQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<EstadoAcademicoDto> Handle(
        GetMiEstadoAcademicoQuery request, CancellationToken ct)
    {
        // Reutiliza el armado del expediente y el resumen calculado con las reglas de
        // dominio. La consulta es de titularidad propia, nunca del expediente ajeno.
        var perfil = await new GetPersonaPerfilQueryHandler(_db).Handle(
            new GetPersonaPerfilQuery(request.Solicitante.IdPersona, request.Solicitante), ct);

        var resumen = new EstadoAcademicoResumenDto(
            perfil.Resumen.InscripcionesActivas,
            perfil.Resumen.MateriasRegularizadas,
            perfil.Resumen.MateriasAprobadas,
            perfil.Resumen.FinalesAprobados,
            perfil.Resumen.PromedioAprobadas);

        return new EstadoAcademicoDto(
            resumen,
            perfil.InscripcionesCarrera,
            perfil.Cursadas,
            perfil.Notas);
    }
}
