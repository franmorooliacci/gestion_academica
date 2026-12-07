using GestionAcademica.Application.Common;
using GestionAcademica.Application.UseCases.GestionAcademica;
using GestionAcademica.Domain.Entities;
using GestionAcademica.Domain.Exceptions;
using GestionAcademica.Infrastructure.Persistence;
using GestionAcademica.Infrastructure.Services;
using GestionAcademica.Shared.Contracts.Constants;
using GestionAcademica.Shared.Contracts.DTOs;
using GestionAcademica.Shared.Contracts.Enums;
using Xunit;

namespace GestionAcademica.IntegrationTests;

/// <summary>
/// Verifica que la reinscripción para el año académico sea precondición para anotarse en
/// comisiones y exámenes, y que el expediente deba estar activo. El período del fixture
/// es el año 2030 y tiene abiertas ambas ventanas de inscripción.
/// </summary>
[Collection(MySqlCollection.Name)]
public sealed class ReinscripcionGatesTests
{
    private const short AnioAcademico = 2030;

    private readonly MySqlDatabaseFixture _fixture;

    public ReinscripcionGatesTests(MySqlDatabaseFixture fixture) => _fixture = fixture;

    // ---------- Inscripción a comisión ----------

    [Fact]
    public async Task Rechaza_la_comision_si_el_alumno_no_esta_reinscripto()
    {
        await using var db = _fixture.CreateContext();
        var inscripcion = await NuevaInscripcionAsync(db, anioAcademico: null);
        var comision = await NuevaComisionAsync(db);

        var ex = await Assert.ThrowsAsync<ReglaDeNegocioException>(
            () => InscribirEnComisionAsync(db, inscripcion, comision));

        Assert.Contains("reinscripto", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Rechaza_la_comision_si_el_anio_no_coincide()
    {
        await using var db = _fixture.CreateContext();
        var inscripcion = await NuevaInscripcionAsync(db, anioAcademico: 2029);
        var comision = await NuevaComisionAsync(db);

        var ex = await Assert.ThrowsAsync<ReglaDeNegocioException>(
            () => InscribirEnComisionAsync(db, inscripcion, comision));

        Assert.Contains("reinscripto", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Rechaza_la_comision_si_el_expediente_no_esta_activo()
    {
        await using var db = _fixture.CreateContext();
        var inscripcion = await NuevaInscripcionAsync(
            db, AnioAcademico, EstadoInscripcionCarrera.Inactiva);
        var comision = await NuevaComisionAsync(db);

        var ex = await Assert.ThrowsAsync<ReglaDeNegocioException>(
            () => InscribirEnComisionAsync(db, inscripcion, comision));

        Assert.Contains("no está activo", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Acepta_la_comision_si_esta_reinscripto_y_activo()
    {
        await using var db = _fixture.CreateContext();
        var inscripcion = await NuevaInscripcionAsync(db, AnioAcademico);
        var comision = await NuevaComisionAsync(db);

        var dto = await InscribirEnComisionAsync(db, inscripcion, comision);

        Assert.Equal(EstadoInscripcionComision.Inscripto, dto.Estado);
    }

    // ---------- Inscripción a examen ----------

    [Fact]
    public async Task Rechaza_el_examen_si_el_alumno_no_esta_reinscripto()
    {
        await using var db = _fixture.CreateContext();
        var inscripcion = await NuevaInscripcionAsync(db, anioAcademico: null);
        var examen = await NuevoExamenAsync(db);

        var ex = await Assert.ThrowsAsync<ReglaDeNegocioException>(
            () => InscribirEnExamenAsync(db, inscripcion, examen));

        Assert.Contains("reinscripto", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Rechaza_el_examen_si_el_anio_no_coincide()
    {
        await using var db = _fixture.CreateContext();
        var inscripcion = await NuevaInscripcionAsync(db, anioAcademico: 2029);
        var examen = await NuevoExamenAsync(db);

        var ex = await Assert.ThrowsAsync<ReglaDeNegocioException>(
            () => InscribirEnExamenAsync(db, inscripcion, examen));

        Assert.Contains("reinscripto", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Rechaza_el_examen_si_el_expediente_no_esta_activo()
    {
        await using var db = _fixture.CreateContext();
        var inscripcion = await NuevaInscripcionAsync(
            db, AnioAcademico, EstadoInscripcionCarrera.Inactiva);
        var examen = await NuevoExamenAsync(db);

        var ex = await Assert.ThrowsAsync<ReglaDeNegocioException>(
            () => InscribirEnExamenAsync(db, inscripcion, examen));

        Assert.Contains("no está activo", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Acepta_el_examen_si_esta_reinscripto_y_regularizo_la_materia()
    {
        await using var db = _fixture.CreateContext();
        var inscripcion = await NuevaInscripcionAsync(db, AnioAcademico);
        await RegularizarMateriaAsync(db, inscripcion);
        var examen = await NuevoExamenAsync(db);

        var dto = await InscribirEnExamenAsync(db, inscripcion, examen);

        Assert.Equal(EstadoInscripcionExamen.Inscripto, dto.Estado);
    }

    [Fact]
    public async Task Rechaza_el_examen_el_dia_de_la_mesa()
    {
        await using var db = _fixture.CreateContext();
        var inscripcion = await NuevaInscripcionAsync(db, AnioAcademico);
        await RegularizarMateriaAsync(db, inscripcion);
        var examen = await NuevoExamenAsync(db, DateTime.Today.AddHours(9));

        var ex = await Assert.ThrowsAsync<VentanaInscripcionCerradaException>(
            () => InscribirEnExamenAsync(db, inscripcion, examen));

        Assert.Contains("venció", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Rechaza_el_examen_despues_de_la_mesa()
    {
        await using var db = _fixture.CreateContext();
        var inscripcion = await NuevaInscripcionAsync(db, AnioAcademico);
        await RegularizarMateriaAsync(db, inscripcion);
        var examen = await NuevoExamenAsync(db, DateTime.Today.AddDays(-1).AddHours(9));

        var ex = await Assert.ThrowsAsync<VentanaInscripcionCerradaException>(
            () => InscribirEnExamenAsync(db, inscripcion, examen));

        Assert.Contains("venció", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    // ---------- Reinscripción ----------

    [Fact]
    public async Task Rechaza_la_reinscripcion_si_el_anio_no_es_el_vigente()
    {
        await using var db = _fixture.CreateContext();
        var inscripcion = await NuevaInscripcionAsync(db, anioAcademico: null);

        var handler = new ReinscribirCommandHandler(db);
        var ex = await Assert.ThrowsAsync<ReglaDeNegocioException>(
            () => handler.Handle(
                new ReinscribirCommand(
                    inscripcion.IdInscripcionCarrera,
                    new ReinscribirRequest((short)2029),
                    new Solicitante(inscripcion.IdPersona, AppRoles.Alumno)),
                CancellationToken.None));

        Assert.Contains("2030", ex.Message);
    }

    [Fact]
    public async Task Reinscribir_con_el_anio_vigente_actualiza_el_expediente()
    {
        await using var db = _fixture.CreateContext();
        var inscripcion = await NuevaInscripcionAsync(
            db, anioAcademico: null, EstadoInscripcionCarrera.Inactiva);

        var handler = new ReinscribirCommandHandler(db);
        var dto = await handler.Handle(
            new ReinscribirCommand(
                inscripcion.IdInscripcionCarrera,
                new ReinscribirRequest(AnioAcademico),
                new Solicitante(inscripcion.IdPersona, AppRoles.Alumno)),
            CancellationToken.None);

        Assert.Equal(AnioAcademico, dto.AnioUltimaReinscripcion);
        Assert.Equal(EstadoInscripcionCarrera.Activa, dto.Estado);
    }

    // ---------- Helpers ----------

    private async Task<InscripcionCarrera> NuevaInscripcionAsync(
        GestionAcademicaDbContext db,
        short? anioAcademico,
        EstadoInscripcionCarrera estado = EstadoInscripcionCarrera.Activa)
    {
        var sufijo = Guid.NewGuid().ToString("N")[..8];
        var persona = new Persona
        {
            Nombre = "Reinscripción",
            Apellido = "Integración",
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

        var inscripcion = new InscripcionCarrera
        {
            IdPersona = persona.IdPersona,
            IdCarrera = _fixture.IdCarrera,
            FechaInscripcion = DateTime.UtcNow,
            AnioUltimaReinscripcion = anioAcademico,
            Estado = estado,
        };
        db.InscripcionesCarrera.Add(inscripcion);
        await db.SaveChangesAsync();

        return inscripcion;
    }

    private async Task<Comision> NuevaComisionAsync(GestionAcademicaDbContext db)
    {
        var comision = new Comision
        {
            IdMateria = _fixture.IdMateria,
            IdPeriodo = _fixture.IdPeriodo,
            Codigo = $"G{Guid.NewGuid().ToString("N")[..7]}",
            Turno = Turno.Noche,
            ModalidadDictado = ModalidadDictado.Presencial,
            Activo = true,
        };
        db.Comisiones.Add(comision);
        await db.SaveChangesAsync();
        return comision;
    }

    private async Task<Examen> NuevoExamenAsync(
        GestionAcademicaDbContext db, DateTime? fecha = null)
    {
        var examen = new Examen
        {
            IdMateria = _fixture.IdMateria,
            IdPeriodo = _fixture.IdPeriodo,
            Fecha = fecha ?? DateTime.Today.AddDays(10).AddHours(9),
            Aula = "A1",
        };
        db.Examenes.Add(examen);
        await db.SaveChangesAsync();
        return examen;
    }

    private async Task RegularizarMateriaAsync(
        GestionAcademicaDbContext db, InscripcionCarrera inscripcion)
    {
        var comision = await NuevaComisionAsync(db);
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

    private static Task<InscripcionComisionDto> InscribirEnComisionAsync(
        GestionAcademicaDbContext db,
        InscripcionCarrera inscripcion,
        Comision comision)
    {
        var handler = new CreateInscripcionComisionCommandHandler(
            db, new InscripcionComisionService(db));

        return handler.Handle(
            new CreateInscripcionComisionCommand(
                new CrearInscripcionComisionRequest(
                    inscripcion.IdInscripcionCarrera, comision.IdComision),
                new Solicitante(inscripcion.IdPersona, AppRoles.Alumno)),
            CancellationToken.None);
    }

    private static Task<InscripcionExamenDto> InscribirEnExamenAsync(
        GestionAcademicaDbContext db,
        InscripcionCarrera inscripcion,
        Examen examen)
    {
        var handler = new CreateInscripcionExamenCommandHandler(db);

        return handler.Handle(
            new CreateInscripcionExamenCommand(
                new CrearInscripcionExamenRequest(
                    inscripcion.IdInscripcionCarrera, examen.IdExamen),
                new Solicitante(inscripcion.IdPersona, AppRoles.Alumno)),
            CancellationToken.None);
    }
}
