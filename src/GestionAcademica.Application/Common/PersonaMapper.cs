using GestionAcademica.Application.Interfaces;
using GestionAcademica.Domain.Entities;
using GestionAcademica.Shared.Contracts.DTOs;
using Microsoft.EntityFrameworkCore;

namespace GestionAcademica.Application.Common;

/// <summary>
/// Proyecciones compartidas de persona: DTO completo, carreras activas del expediente
/// y carga del DTO desde la base. Lo usan el CRUD de personas y el perfil de sesión.
/// </summary>
internal static class PersonaMapper
{
    public static PersonaDto ToDto(Persona p) => new(
        p.IdPersona,
        p.Nombre,
        p.Apellido,
        p.Dni,
        p.Sexo,
        p.FechaNacimiento,
        p.Telefono,
        p.Domicilio,
        p.Email,
        p.Username,
        p.Activo,
        p.PersonaRoles
            .Where(pr => pr.Activo && pr.Rol is not null)
            .Select(pr => new RolDto(pr.Rol.IdRol, pr.Rol.Nombre))
            .DistinctBy(r => r.Id)
            .ToList(),
        ToCarreras(p.InscripcionesCarrera));

    public static List<CarreraActivaDto> ToCarreras(IEnumerable<InscripcionCarrera> inscripciones)
        => inscripciones
            .Where(ic => ic.Carrera is not null)
            .Select(ic => new CarreraActivaDto(ic.IdInscripcionCarrera, ic.IdCarrera, ic.Carrera.Nombre, ic.Estado))
            .ToList();

    public static async Task<PersonaDto> LoadDtoAsync(
        IApplicationDbContext db, int idPersona, CancellationToken ct)
    {
        var persona = await db.Personas.IgnoreQueryFilters().AsNoTracking()
            .Include(p => p.PersonaRoles).ThenInclude(pr => pr.Rol)
            .Include(p => p.InscripcionesCarrera).ThenInclude(ic => ic.Carrera)
            .FirstAsync(p => p.IdPersona == idPersona, ct);
        return ToDto(persona);
    }
}
