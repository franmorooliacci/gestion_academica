using GestionAcademica.Application.Common;
using GestionAcademica.Application.UseCases.GestionAcademica;
using GestionAcademica.Domain.Entities;
using GestionAcademica.Domain.Exceptions;
using GestionAcademica.Infrastructure.Persistence;
using GestionAcademica.Shared.Contracts.Constants;
using GestionAcademica.Shared.Contracts.DTOs;
using GestionAcademica.Shared.Contracts.Enums;
using Xunit;

namespace GestionAcademica.IntegrationTests;

/// <summary>
/// Reglas de inscripción a final: alcanza con tener aprobadas las correlativas
/// (se puede rendir libre, sin cursada regular) y la condición regular/libre se
/// deriva de la cursada del alumno.
/// </summary>
[Collection(MySqlCollection.Name)]
public sealed class InscripcionExamenReglasTests
{
    private readonly MySqlDatabaseFixture _fixture;

    public InscripcionExamenReglasTests(MySqlDatabaseFixture fixture) => _fixture = fixture;

    [Fact]
    public async Task Puede_rendir_libre_sin_cursada_previa()
    {
        await using var db = _fixture.CreateContext();
        var inscripcion = await NuevaInscripcionAsync(db);
        var examen = await NuevoExamenAsync(db, _fixture.IdMateria);

        var dto = await InscribirEnExamenAsync(db, inscripcion, examen);

        Assert.Equal(CondicionCursada.Libre, dto.Condicion);
    }

    [Fact]
    public async Task Con_cursada_regularizada_queda_en_condicion_regular()
    {
        await using var db = _fixture.CreateContext();
        var inscripcion = await NuevaInscripcionAsync(db);
        await AgregarCursadaAsync(db, inscripcion, _fixture.IdMateria, CondicionCursada.Regular);
        var examen = await NuevoExamenAsync(db, _fixture.IdMateria);

        var dto = await InscribirEnExamenAsync(db, inscripcion, examen);

        Assert.Equal(CondicionCursada.Regular, dto.Condicion);
    }

    [Fact]
    public async Task Con_cursada_libre_queda_libre()
    {
        await using var db = _fixture.CreateContext();
        var inscripcion = await NuevaInscripcionAsync(db);
        await AgregarCursadaAsync(db, inscripcion, _fixture.IdMateria, CondicionCursada.Libre);
        var examen = await NuevoExamenAsync(db, _fixture.IdMateria);

        var dto = await InscribirEnExamenAsync(db, inscripcion, examen);

        Assert.Equal(CondicionCursada.Libre, dto.Condicion);
    }

    [Fact]
    public async Task La_condicion_se_expone_en_el_acta_y_en_el_expediente_del_alumno()
    {
        await using var db = _fixture.CreateContext();
        var inscripcion = await NuevaInscripcionAsync(db);
        await AgregarCursadaAsync(db, inscripcion, _fixture.IdMateria, CondicionCursada.Regular);
        var examen = await NuevoExamenAsync(db, _fixture.IdMateria);
        await InscribirEnExamenAsync(db, inscripcion, examen);

        var acta = await new GetInscripcionesExamenQueryHandler(db).Handle(
            new GetInscripcionesExamenQuery(examen.IdExamen, new Solicitante(inscripcion.IdPersona, AppRoles.Alumno)),
            CancellationToken.None);

        Assert.Equal(CondicionCursada.Regular, Assert.Single(acta).Condicion);

        var estado = await new GetMiEstadoAcademicoQueryHandler(db).Handle(
            new GetMiEstadoAcademicoQuery(new Solicitante(inscripcion.IdPersona, AppRoles.Alumno)),
            CancellationToken.None);

        Assert.Equal(CondicionCursada.Regular, Assert.Single(estado.Notas).Condicion);
    }

    [Fact]
    public async Task Rechaza_si_falta_aprobar_una_correlativa()
    {
        await using var db = _fixture.CreateContext();
        var inscripcion = await NuevaInscripcionAsync(db);
        var escenario = await PrepararConCorrelativaAsync(db);
        var examen = await NuevoExamenAsync(db, escenario.IdMateria);

        await Assert.ThrowsAsync<CorrelativaIncumplidaException>(
            () => InscribirEnExamenAsync(db, inscripcion, examen));
    }

    [Fact]
    public async Task Una_correlativa_solo_regularizada_no_habilita_el_final()
    {
        await using var db = _fixture.CreateContext();
        var inscripcion = await NuevaInscripcionAsync(db);
        var escenario = await PrepararConCorrelativaAsync(db);
        await AgregarCursadaAsync(db, inscripcion, escenario.IdMateriaRequisito, CondicionCursada.Regular);
        var examen = await NuevoExamenAsync(db, escenario.IdMateria);

        await Assert.ThrowsAsync<CorrelativaIncumplidaException>(
            () => InscribirEnExamenAsync(db, inscripcion, examen));
    }

    [Fact]
    public async Task Con_las_correlativas_aprobadas_puede_rendir_libre()
    {
        await using var db = _fixture.CreateContext();
        var inscripcion = await NuevaInscripcionAsync(db);
        var escenario = await PrepararConCorrelativaAsync(db);
        await AprobarMateriaAsync(db, inscripcion, escenario.IdMateriaRequisito);
        var examen = await NuevoExamenAsync(db, escenario.IdMateria);

        var dto = await InscribirEnExamenAsync(db, inscripcion, examen);

        Assert.Equal(CondicionCursada.Libre, dto.Condicion);
    }

    [Fact]
    public async Task Rechaza_inscribirse_a_una_materia_ya_aprobada()
    {
        await using var db = _fixture.CreateContext();
        var inscripcion = await NuevaInscripcionAsync(db);
        await AprobarMateriaAsync(db, inscripcion, _fixture.IdMateria);
        var examen = await NuevoExamenAsync(db, _fixture.IdMateria);

        var ex = await Assert.ThrowsAsync<ReglaDeNegocioException>(
            () => InscribirEnExamenAsync(db, inscripcion, examen));

        Assert.Contains("aprobada", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    // ---------- Helpers ----------

    private async Task<InscripcionCarrera> NuevaInscripcionAsync(GestionAcademicaDbContext db)
    {
        var sufijo = Guid.NewGuid().ToString("N")[..8];
        var persona = new Persona
        {
            Nombre = "Alumno",
            Apellido = "Examen",
            Dni = $"E{sufijo}",
            Sexo = Sexo.PrefieroNoDecir,
            FechaNacimiento = new DateOnly(2000, 1, 1),
            Email = $"e{sufijo}@test.local",
            Username = $"e{sufijo}",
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
            AnioUltimaReinscripcion = 2030,
            Estado = EstadoInscripcionCarrera.Activa,
        };
        db.InscripcionesCarrera.Add(inscripcion);
        await db.SaveChangesAsync();
        return inscripcion;
    }

    private async Task<Examen> NuevoExamenAsync(GestionAcademicaDbContext db, int idMateria)
    {
        var examen = new Examen
        {
            IdMateria = idMateria,
            IdPeriodo = _fixture.IdPeriodo,
            Fecha = DateTime.Today.AddDays(10).AddHours(9),
            Aula = "A1",
        };
        db.Examenes.Add(examen);
        await db.SaveChangesAsync();
        return examen;
    }

    private async Task AgregarCursadaAsync(
        GestionAcademicaDbContext db,
        InscripcionCarrera inscripcion,
        int idMateria,
        CondicionCursada condicion)
    {
        var comision = new Comision
        {
            IdMateria = idMateria,
            IdPeriodo = _fixture.IdPeriodo,
            Codigo = $"C{Guid.NewGuid().ToString("N")[..6]}",
            Turno = Turno.Noche,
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
            Condicion = condicion,
            FechaInscripcion = DateTime.UtcNow,
        });
        await db.SaveChangesAsync();
    }

    private async Task AprobarMateriaAsync(
        GestionAcademicaDbContext db,
        InscripcionCarrera inscripcion,
        int idMateria)
    {
        var examen = new Examen
        {
            IdMateria = idMateria,
            IdPeriodo = _fixture.IdPeriodo,
            Fecha = DateTime.Today.AddDays(-30),
            Aula = "A1",
        };
        db.Examenes.Add(examen);
        await db.SaveChangesAsync();

        db.InscripcionesExamen.Add(new InscripcionExamen
        {
            IdInscripcionCarrera = inscripcion.IdInscripcionCarrera,
            IdExamen = examen.IdExamen,
            Estado = EstadoInscripcionExamen.Presente,
            Nota = 6m,
            FechaInscripcion = DateTime.UtcNow,
        });
        await db.SaveChangesAsync();
    }

    private sealed record EscenarioCorrelativa(int IdMateria, int IdMateriaRequisito);

    private async Task<EscenarioCorrelativa> PrepararConCorrelativaAsync(GestionAcademicaDbContext db)
    {
        var sufijo = Guid.NewGuid().ToString("N")[..8];
        var requisito = NuevaMateria($"R{sufijo[..5]}", "Requisito", anio: 1);
        var materia = NuevaMateria($"M{sufijo[..5]}", "Materia con correlativa", anio: 2);
        db.Materias.AddRange(requisito, materia);
        await db.SaveChangesAsync();

        db.Correlatividades.Add(new Correlatividad
        {
            IdMateria = materia.IdMateria,
            IdMateriaRequisito = requisito.IdMateria,
        });
        await db.SaveChangesAsync();

        return new EscenarioCorrelativa(materia.IdMateria, requisito.IdMateria);
    }

    private Materia NuevaMateria(string codigo, string nombre, short anio) => new()
    {
        IdCarrera = _fixture.IdCarrera,
        Codigo = codigo,
        Nombre = nombre,
        AnioEnCarrera = anio,
        RegimenCursada = RegimenCursada.Cuatrimestral,
        CargaHorariaTotal = 32,
        Activa = true,
    };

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
