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
        Assert.Equal(persona.Dni, perfil.InscripcionesCarrera[0].PersonaDni);
        Assert.Single(perfil.Cursadas);
        Assert.Single(perfil.Notas);
        Assert.Equal(8m, perfil.Notas[0].Nota);
        Assert.Equal(_fixture.IdMateria, perfil.Cursadas[0].IdMateria);
        Assert.Equal(_fixture.IdCarrera, perfil.Cursadas[0].IdCarrera);
        Assert.Equal((short)2030, perfil.Cursadas[0].PeriodoAnio);
        Assert.Equal(persona.Dni, perfil.Cursadas[0].PersonaDni);
        Assert.Equal(_fixture.IdMateria, perfil.Notas[0].IdMateria);
        Assert.Single(perfil.AsignacionesDocentes);
        Assert.Equal(persona.Dni, perfil.AsignacionesDocentes[0].PersonaDni);

        Assert.Equal(1, perfil.Resumen.InscripcionesActivas);
        Assert.Equal(1, perfil.Resumen.MateriasRegularizadas);
        Assert.Equal(1, perfil.Resumen.MateriasAprobadas);
        Assert.Equal(1, perfil.Resumen.FinalesAprobados);
        Assert.Equal(8m, perfil.Resumen.PromedioAprobadas);
        Assert.Equal(1, perfil.Resumen.AsignacionesActivas);
    }

    [Fact]
    public async Task Actualizar_mi_persona_no_cambia_roles_ni_estado()
    {
        await using var db = _fixture.CreateContext();
        await EnsureRolAsync(db, AppRoles.Administrativo);
        var rolAlumno = await EnsureRolAsync(db, AppRoles.Alumno);

        var persona = await NuevaPersonaAsync(db, "clave");
        db.PersonasRoles.Add(new PersonaRol
        {
            IdPersona = persona.IdPersona,
            IdRol = rolAlumno.IdRol,
            Activo = true,
        });
        await db.SaveChangesAsync();

        var numeroDni = (BitConverter.ToUInt32(Guid.NewGuid().ToByteArray(), 0) % 90_000_000 + 10_000_000).ToString();
        var dniConPuntos = $"{numeroDni[..2]}.{numeroDni[2..5]}.{numeroDni[5..]}";

        var handler = new UpdateMiPersonaCommandHandler(db);
        var dto = await handler.Handle(
            new UpdateMiPersonaCommand(
                new Solicitante(persona.IdPersona, AppRoles.Alumno),
                new ActualizarPerfilRequest(
                    "Nombre editado",
                    "Apellido editado",
                    dniConPuntos,
                    persona.Sexo,
                    persona.FechaNacimiento,
                    "1145678901",
                    "Av. Siempre Viva 742",
                    persona.Email)),
            CancellationToken.None);

        Assert.True(dto.Activo);
        Assert.Contains(dto.Roles, r => r.Nombre == AppRoles.Alumno);
        Assert.Equal(persona.Username, dto.Username);

        var actualizada = await db.Personas.IgnoreQueryFilters()
            .Include(p => p.PersonaRoles)
            .FirstAsync(p => p.IdPersona == persona.IdPersona);

        Assert.True(actualizada.Activo);
        Assert.Contains(actualizada.PersonaRoles, pr => pr.IdRol == rolAlumno.IdRol && pr.Activo);
        Assert.Equal("Nombre editado", actualizada.Nombre);
        Assert.Equal(numeroDni, dto.Dni);
        Assert.Equal(numeroDni, actualizada.Dni);
        Assert.Equal(persona.Username, actualizada.Username);
        Assert.Equal("1145678901", actualizada.Telefono);
        Assert.Equal("Av. Siempre Viva 742", actualizada.Domicilio);
    }

    [Fact]
    public async Task El_estado_academico_propio_solo_incluye_mi_expediente()
    {
        await using var db = _fixture.CreateContext();
        var propia = await NuevaPersonaAsync(db, "clave");
        var ajena = await NuevaPersonaAsync(db, "clave");

        await AgregarCursadaAsync(db, propia, "PROPIA");
        await AgregarCursadaAsync(db, ajena, "AJENA");

        var handler = new GetMiEstadoAcademicoQueryHandler(db);
        var estado = await handler.Handle(
            new GetMiEstadoAcademicoQuery(new Solicitante(propia.IdPersona, AppRoles.Alumno)),
            CancellationToken.None);

        Assert.Single(estado.InscripcionesCarrera);
        Assert.Equal(propia.IdPersona, estado.InscripcionesCarrera[0].IdPersona);
        Assert.Single(estado.Cursadas);
        Assert.Equal(propia.NombreCompleto, estado.Cursadas[0].PersonaNombre);
        Assert.Equal(1, estado.Resumen.InscripcionesActivas);
        Assert.Equal(1, estado.Resumen.MateriasRegularizadas);
    }

    [Fact]
    public async Task Un_alumno_no_puede_consultar_el_perfil_de_otra_persona()
    {
        await using var db = _fixture.CreateContext();
        var propia = await NuevaPersonaAsync(db, "clave");
        var ajena = await NuevaPersonaAsync(db, "clave");

        var handler = new GetPersonaPerfilQueryHandler(db);

        await Assert.ThrowsAsync<AccesoDenegadoException>(() => handler.Handle(
            new GetPersonaPerfilQuery(
                ajena.IdPersona,
                new Solicitante(propia.IdPersona, AppRoles.Alumno)),
            CancellationToken.None));

        var perfilPropio = await handler.Handle(
            new GetPersonaPerfilQuery(
                propia.IdPersona,
                new Solicitante(propia.IdPersona, AppRoles.Alumno)),
            CancellationToken.None);

        Assert.Equal(propia.IdPersona, perfilPropio.Persona.Id);
    }

    // ---------- Helpers ----------

    private static async Task<Rol> EnsureRolAsync(GestionAcademicaDbContext db, string nombre)
    {
        var rol = await db.Roles.IgnoreQueryFilters()
            .FirstOrDefaultAsync(r => r.Nombre == nombre);
        if (rol is not null)
            return rol;

        rol = new Rol { Nombre = nombre, Activo = true };
        db.Roles.Add(rol);
        await db.SaveChangesAsync();
        return rol;
    }

    private async Task AgregarCursadaAsync(
        GestionAcademicaDbContext db, Persona persona, string codigo)
    {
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
            Codigo = codigo,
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
        await db.SaveChangesAsync();
    }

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
            Telefono = "1145678901",
            Domicilio = "Av. Siempre Viva 742",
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
