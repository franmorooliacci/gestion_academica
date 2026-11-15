using GestionAcademica.Application.UseCases.GestionAcademica;
using GestionAcademica.Domain.Entities;
using GestionAcademica.Infrastructure.Persistence;
using GestionAcademica.Shared.Contracts.Constants;
using GestionAcademica.Shared.Contracts.DTOs;
using GestionAcademica.Shared.Contracts.Enums;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace GestionAcademica.IntegrationTests;

/// <summary>
/// Verifica que una persona dada de baja lógica pueda reactivarse desde la edición,
/// sin que la validación de unicidad ni las reglas de roles lo impidan.
/// </summary>
[Collection(MySqlCollection.Name)]
public sealed class PersonaReactivacionTests
{
    private readonly MySqlDatabaseFixture _fixture;

    public PersonaReactivacionTests(MySqlDatabaseFixture fixture) => _fixture = fixture;

    [Fact]
    public async Task Una_persona_dada_de_baja_puede_reactivarse_desde_la_edicion()
    {
        await using var db = _fixture.CreateContext();
        var sufijo = Guid.NewGuid().ToString("N")[..8];

        await AsegurarRolAdministrativoAsync(db);

        var persona = new Persona
        {
            Nombre = "Reactivar",
            Apellido = "Persona",
            Dni = $"R{sufijo}",
            Sexo = Sexo.PrefieroNoDecir,
            FechaNacimiento = new DateOnly(2000, 1, 1),
            Email = $"r{sufijo}@test.local",
            Username = $"r{sufijo}",
            PasswordHash = "not-used",
            Activo = true,
            FechaRegistro = DateTime.UtcNow,
        };

        db.Personas.Add(persona);
        await db.SaveChangesAsync();

        var eliminar = new DeletePersonaCommandHandler(db);
        await eliminar.Handle(new DeletePersonaCommand(persona.IdPersona), CancellationToken.None);

        var inactiva = await db.Personas.IgnoreQueryFilters()
            .FirstAsync(p => p.IdPersona == persona.IdPersona);
        Assert.False(inactiva.Activo);

        var actualizar = new UpdatePersonaCommandHandler(db);
        var dto = await actualizar.Handle(
            new UpdatePersonaCommand(
                persona.IdPersona,
                new ActualizarPersonaRequest(
                    persona.Nombre,
                    persona.Apellido,
                    persona.Dni,
                    persona.Sexo,
                    persona.FechaNacimiento,
                    persona.Telefono,
                    persona.Domicilio,
                    persona.Email,
                    persona.Username,
                    IdsRoles: null,
                    Activo: true)),
            CancellationToken.None);

        Assert.True(dto.Activo);
    }

    private static async Task AsegurarRolAdministrativoAsync(GestionAcademicaDbContext db)
    {
        if (await db.Roles.IgnoreQueryFilters().AnyAsync(r => r.Nombre == AppRoles.Administrativo))
            return;

        db.Roles.Add(new Rol { Nombre = AppRoles.Administrativo, Activo = true });
        await db.SaveChangesAsync();
    }
}
