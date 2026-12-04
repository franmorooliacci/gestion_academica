using GestionAcademica.Application.Common;
using GestionAcademica.Application.UseCases.GestionAcademica;
using GestionAcademica.Domain.Entities;
using GestionAcademica.Domain.Services;
using GestionAcademica.Infrastructure.Persistence;
using GestionAcademica.Shared.Contracts.Constants;
using GestionAcademica.Shared.Contracts.DTOs;
using GestionAcademica.Shared.Contracts.Enums;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace GestionAcademica.IntegrationTests;

/// <summary>
/// Verifica contra MySQL real que las reglas de <see cref="EstadoAcademicoService"/> se
/// traduzcan a SQL (se usan directo en consultas EF) y que la baja de exámenes sea lógica:
/// preserva el historial y oculta la mesa del listado.
/// </summary>
[Collection(MySqlCollection.Name)]
public sealed class EstadoAcademicoQueriesTests
{
    private readonly MySqlDatabaseFixture _fixture;

    public EstadoAcademicoQueriesTests(MySqlDatabaseFixture fixture) => _fixture = fixture;

    [Fact]
    public async Task Las_expresiones_de_acreditacion_se_traducen_y_filtran_correctamente()
    {
        await using var db = _fixture.CreateContext();
        var sufijo = NuevoSufijo();

        var inscripcionCarrera = await NuevaInscripcionCarreraAsync(db, sufijo);

        var vigente = NuevaComision($"V{sufijo[..7]}");
        var dadaDeBaja = NuevaComision($"B{sufijo[..7]}");
        db.Comisiones.AddRange(vigente, dadaDeBaja);
        await db.SaveChangesAsync();

        db.InscripcionesComision.AddRange(
            NuevaCursada(inscripcionCarrera.IdInscripcionCarrera, vigente.IdComision,
                EstadoInscripcionComision.Inscripto, CondicionCursada.Regular),
            NuevaCursada(inscripcionCarrera.IdInscripcionCarrera, dadaDeBaja.IdComision,
                EstadoInscripcionComision.Baja, CondicionCursada.Regular));
        await db.SaveChangesAsync();

        var examenAprobado = NuevoExamen();
        var examenDesaprobado = NuevoExamen();
        db.Examenes.AddRange(examenAprobado, examenDesaprobado);
        await db.SaveChangesAsync();

        db.InscripcionesExamen.AddRange(
            NuevaInscripcionExamen(inscripcionCarrera.IdInscripcionCarrera, examenAprobado.IdExamen, 6m),
            NuevaInscripcionExamen(inscripcionCarrera.IdInscripcionCarrera, examenDesaprobado.IdExamen, 3m));
        await db.SaveChangesAsync();

        var regularizadas = await db.InscripcionesComision.AsNoTracking()
            .Where(i => i.IdInscripcionCarrera == inscripcionCarrera.IdInscripcionCarrera)
            .Where(EstadoAcademicoService.Regularizada)
            .Select(i => i.IdComision)
            .ToListAsync();

        Assert.Equal(new[] { vigente.IdComision }, regularizadas);

        var aprobadas = await db.InscripcionesExamen.AsNoTracking()
            .Where(i => i.IdInscripcionCarrera == inscripcionCarrera.IdInscripcionCarrera)
            .Where(EstadoAcademicoService.FinalAprobado)
            .Select(i => i.Nota)
            .ToListAsync();

        var nota = Assert.Single(aprobadas);
        Assert.Equal(6m, nota!.Value);
    }

    [Fact]
    public async Task Se_puede_rendir_el_final_con_la_materia_y_la_comision_inactivas()
    {
        await using var db = _fixture.CreateContext();
        var sufijo = NuevoSufijo();

        var materia = new Materia
        {
            IdCarrera = _fixture.IdCarrera,
            Codigo = $"I{sufijo[..5]}",
            Nombre = "Materia desactivada",
            AnioEnCarrera = 3,
            RegimenCursada = RegimenCursada.Cuatrimestral,
            CargaHorariaTotal = 32,
            Activa = true,
        };
        db.Materias.Add(materia);
        await db.SaveChangesAsync();

        var comision = new Comision
        {
            IdMateria = materia.IdMateria,
            IdPeriodo = _fixture.IdPeriodo,
            Codigo = $"I{sufijo[..6]}",
            Turno = Turno.Noche,
            ModalidadDictado = ModalidadDictado.Presencial,
            Activo = true,
        };
        db.Comisiones.Add(comision);

        var inscripcionCarrera = await NuevaInscripcionCarreraAsync(db, sufijo);
        db.InscripcionesComision.Add(NuevaCursada(
            inscripcionCarrera.IdInscripcionCarrera,
            comision.IdComision,
            EstadoInscripcionComision.Inscripto,
            CondicionCursada.Regular));

        var examen = new Examen
        {
            IdMateria = materia.IdMateria,
            IdPeriodo = _fixture.IdPeriodo,
            Fecha = new DateTime(2030, 7, 1, 9, 0, 0, DateTimeKind.Unspecified),
            Aula = "A2",
        };
        db.Examenes.Add(examen);
        await db.SaveChangesAsync();

        materia.Activa = false;
        comision.Activo = false;
        await db.SaveChangesAsync();

        var handler = new CreateInscripcionExamenCommandHandler(db);
        var dto = await handler.Handle(
            new CreateInscripcionExamenCommand(
                new CrearInscripcionExamenRequest(
                    inscripcionCarrera.IdInscripcionCarrera, examen.IdExamen),
                new Solicitante(inscripcionCarrera.IdPersona, AppRoles.Alumno)),
            CancellationToken.None);

        Assert.Equal(EstadoInscripcionExamen.Inscripto, dto.Estado);
    }

    [Fact]
    public async Task Dar_de_baja_un_examen_con_inscriptos_conserva_el_historial()
    {
        await using var db = _fixture.CreateContext();
        var sufijo = NuevoSufijo();

        var inscripcionCarrera = await NuevaInscripcionCarreraAsync(db, sufijo);
        var examen = NuevoExamen();
        db.Examenes.Add(examen);
        await db.SaveChangesAsync();

        db.InscripcionesExamen.Add(
            NuevaInscripcionExamen(inscripcionCarrera.IdInscripcionCarrera, examen.IdExamen, null));
        await db.SaveChangesAsync();

        var handler = new DeleteExamenCommandHandler(db);
        await handler.Handle(new DeleteExamenCommand(examen.IdExamen), CancellationToken.None);

        // La mesa deja de listarse, pero la fila y las inscripciones se preservan.
        Assert.False(await db.Examenes.AsNoTracking().AnyAsync(e => e.IdExamen == examen.IdExamen));
        Assert.True(await db.Examenes.IgnoreQueryFilters().AsNoTracking()
            .AnyAsync(e => e.IdExamen == examen.IdExamen && !e.Activo));
        Assert.True(await db.InscripcionesExamen.AsNoTracking()
            .AnyAsync(i => i.IdExamen == examen.IdExamen));
    }

    [Fact]
    public async Task Dar_de_baja_un_examen_sin_inscriptos_lo_oculta_del_listado()
    {
        await using var db = _fixture.CreateContext();
        var examen = NuevoExamen();
        db.Examenes.Add(examen);
        await db.SaveChangesAsync();

        var handler = new DeleteExamenCommandHandler(db);
        await handler.Handle(new DeleteExamenCommand(examen.IdExamen), CancellationToken.None);

        Assert.False(await db.Examenes.AsNoTracking().AnyAsync(e => e.IdExamen == examen.IdExamen));
        Assert.True(await db.Examenes.IgnoreQueryFilters().AsNoTracking()
            .AnyAsync(e => e.IdExamen == examen.IdExamen && !e.Activo));
    }

    // ---------- Helpers ----------

    private static string NuevoSufijo() => Guid.NewGuid().ToString("N")[..8];

    private async Task<InscripcionCarrera> NuevaInscripcionCarreraAsync(
        GestionAcademicaDbContext db, string sufijo)
    {
        var persona = new Persona
        {
            Nombre = "Regla",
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
            AnioUltimaReinscripcion = 2030,
            Estado = EstadoInscripcionCarrera.Activa,
        };
        db.InscripcionesCarrera.Add(inscripcion);
        await db.SaveChangesAsync();

        return inscripcion;
    }

    private Comision NuevaComision(string codigo) => new()
    {
        IdMateria = _fixture.IdMateria,
        IdPeriodo = _fixture.IdPeriodo,
        Codigo = codigo,
        Turno = Turno.Noche,
        ModalidadDictado = ModalidadDictado.Presencial,
        Activo = true,
    };

    private static InscripcionComision NuevaCursada(
        int idInscripcionCarrera,
        int idComision,
        EstadoInscripcionComision estado,
        CondicionCursada? condicion) => new()
        {
            IdInscripcionCarrera = idInscripcionCarrera,
            IdComision = idComision,
            Estado = estado,
            Condicion = condicion,
            FechaInscripcion = DateTime.UtcNow,
        };

    private Examen NuevoExamen() => new()
    {
        IdMateria = _fixture.IdMateria,
        IdPeriodo = _fixture.IdPeriodo,
        Fecha = new DateTime(2030, 6, 1, 9, 0, 0, DateTimeKind.Unspecified),
        Aula = "A1",
    };

    private static InscripcionExamen NuevaInscripcionExamen(
        int idInscripcionCarrera, int idExamen, decimal? nota) => new()
        {
            IdInscripcionCarrera = idInscripcionCarrera,
            IdExamen = idExamen,
            Estado = nota is null ? EstadoInscripcionExamen.Inscripto : EstadoInscripcionExamen.Presente,
            Nota = nota,
            FechaInscripcion = DateTime.UtcNow,
        };
}
