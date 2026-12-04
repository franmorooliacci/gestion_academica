using GestionAcademica.Application.Common;
using GestionAcademica.Application.UseCases.Auth;
using GestionAcademica.Application.UseCases.GestionAcademica;
using GestionAcademica.Domain.Entities;
using GestionAcademica.Domain.Exceptions;
using GestionAcademica.Infrastructure.Persistence;
using GestionAcademica.Infrastructure.Security;
using GestionAcademica.Shared.Contracts.Constants;
using GestionAcademica.Shared.Contracts.DTOs;
using GestionAcademica.Shared.Contracts.Enums;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace GestionAcademica.IntegrationTests;

/// <summary>
/// Cambio de contraseña del propio usuario y armado del expediente completo de una
/// persona (inscripciones a carrera, cursadas, notas y asignaciones docentes).
/// </summary>
[Collection(MySqlCollection.Name)]
public sealed class CuentaYPerfilTests
{
    private readonly MySqlDatabaseFixture _fixture;

    public CuentaYPerfilTests(MySqlDatabaseFixture fixture) => _fixture = fixture;

    [Fact]
    public async Task Cambiar_contrasena_actualiza_el_hash_si_la_actual_es_correcta()
    {
        await using var db = _fixture.CreateContext();
        var hasher = new PasswordHasher();
        var persona = await NuevaPersonaAsync(db, "clave");

        var handler = new CambiarContrasenaCommandHandler(db, hasher);
        await handler.Handle(
            new CambiarContrasenaCommand(
                persona.IdPersona,
                new CambiarContrasenaRequest("clave", "NuevaClave123")),
            CancellationToken.None);

        var actualizada = await db.Personas.IgnoreQueryFilters()
            .FirstAsync(p => p.IdPersona == persona.IdPersona);

        Assert.True(hasher.Verify("NuevaClave123", actualizada.PasswordHash));
        Assert.False(hasher.Verify("clave", actualizada.PasswordHash));
    }

    [Fact]
    public async Task Cambiar_contrasena_falla_si_la_actual_no_coincide()
    {
        await using var db = _fixture.CreateContext();
        var hasher = new PasswordHasher();
        var persona = await NuevaPersonaAsync(db, "clave");

        var handler = new CambiarContrasenaCommandHandler(db, hasher);

        await Assert.ThrowsAsync<ReglaDeNegocioException>(() => handler.Handle(
            new CambiarContrasenaCommand(
                persona.IdPersona,
                new CambiarContrasenaRequest("incorrecta", "NuevaClave123")),
            CancellationToken.None));

        var original = await db.Personas.IgnoreQueryFilters()
            .FirstAsync(p => p.IdPersona == persona.IdPersona);
        Assert.True(hasher.Verify("clave", original.PasswordHash));
    }

    [Fact]
    public async Task El_perfil_reune_inscripciones_cursadas_notas_y_asignaciones()
    {
        await using var db = _fixture.CreateContext();
        var persona = await NuevaPersonaAsync(db, "clave");

        var inscripcion = new InscripcionCarrera
        {
            IdPersona = persona.IdPersona,
            IdCarrera = _fixture.IdCarrera,
            FechaInscripcion = DateTime.UtcNow,
            Estado = EstadoInscripcionCarrera.Activa,
        };
        db.InscripcionesCarrera.Add(inscripcion);

        var comision = new Comision
        {
            IdMateria = _fixture.IdMateria,
            IdPeriodo = _fixture.IdPeriodo,
            Codigo = "P101",
            Turno = Turno.Maniana,
            ModalidadDictado = ModalidadDictado.Presencial,
            Activo = true,
        };
        db.Comisiones.Add(comision);
        await db.SaveChangesAsync();

        db.InscripcionesComision.Add(new InscripcionComision
        {
            IdInscripcionCarrera = inscripcion.IdInscripcionCarrera,
            IdComision = comision.IdComision,
            Estado = EstadoInscripcionComision.Inscripto,
            Condicion = CondicionCursada.Regular,
            FechaInscripcion = DateTime.UtcNow,
        });

        var examen = new Examen
        {
            IdMateria = _fixture.IdMateria,
            IdPeriodo = _fixture.IdPeriodo,
            Fecha = new DateTime(2030, 6, 1, 9, 0, 0, DateTimeKind.Unspecified),
            Aula = "A1",
        };
        db.Examenes.Add(examen);

        db.AsignacionesDocentes.Add(new AsignacionDocente
        {
            IdMateria = _fixture.IdMateria,
            IdPersona = persona.IdPersona,
            Cargo = CargoDocente.ProfesorAdjunto,
            FechaDesde = new DateOnly(2030, 1, 1),
            Activo = true,
        });

        await db.SaveChangesAsync();

        db.InscripcionesExamen.Add(new InscripcionExamen
        {
            IdInscripcionCarrera = inscripcion.IdInscripcionCarrera,
            IdExamen = examen.IdExamen,
            Estado = EstadoInscripcionExamen.Presente,
            Nota = 8m,
            FechaInscripcion = DateTime.UtcNow,
        });
        await db.SaveChangesAsync();

        var handler = new GetPersonaPerfilQueryHandler(db);
        var perfil = await handler.Handle(
            new GetPersonaPerfilQuery(
                persona.IdPersona,
                new Solicitante(1, AppRoles.Administrativo)),
            CancellationToken.None);

        Assert.Equal(persona.IdPersona, perfil.Persona.Id);
        Assert.Single(perfil.InscripcionesCarrera);
        Assert.Single(perfil.Cursadas);
        Assert.Single(perfil.Notas);
        Assert.Equal(8m, perfil.Notas[0].Nota);
        Assert.Equal(_fixture.IdMateria, perfil.Cursadas[0].IdMateria);
        Assert.Equal(_fixture.IdCarrera, perfil.Cursadas[0].IdCarrera);
        Assert.Equal(_fixture.IdMateria, perfil.Notas[0].IdMateria);
        Assert.Single(perfil.AsignacionesDocentes);

        Assert.Equal(1, perfil.Resumen.InscripcionesActivas);
        Assert.Equal(1, perfil.Resumen.MateriasRegularizadas);
        Assert.Equal(1, perfil.Resumen.MateriasAprobadas);
        Assert.Equal(1, perfil.Resumen.FinalesAprobados);
        Assert.Equal(8m, perfil.Resumen.PromedioAprobadas);
        Assert.Equal(1, perfil.Resumen.AsignacionesActivas);
    }

    // ---------- Helpers ----------

    private static async Task<Persona> NuevaPersonaAsync(
        GestionAcademicaDbContext db, string password)
    {
        var sufijo = Guid.NewGuid().ToString("N")[..8];
        var persona = new Persona
        {
            Nombre = "Cuenta",
            Apellido = "Integración",
            Dni = $"C{sufijo}",
            Sexo = Sexo.PrefieroNoDecir,
            FechaNacimiento = new DateOnly(2000, 1, 1),
            Email = $"c{sufijo}@test.local",
            Username = $"c{sufijo}",
            PasswordHash = new PasswordHasher().Hash(password),
            Activo = true,
            FechaRegistro = DateTime.UtcNow,
        };
        db.Personas.Add(persona);
        await db.SaveChangesAsync();
        return persona;
    }
}
