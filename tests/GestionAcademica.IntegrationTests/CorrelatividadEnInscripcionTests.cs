using GestionAcademica.Application.Common;
using GestionAcademica.Application.UseCases.GestionAcademica;
using GestionAcademica.Domain.Entities;
using GestionAcademica.Domain.Exceptions;
using GestionAcademica.Infrastructure.Persistence;
using GestionAcademica.Infrastructure.Services;
using GestionAcademica.Shared.Contracts.Constants;
using GestionAcademica.Shared.Contracts.DTOs;
using GestionAcademica.Shared.Contracts.Enums;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace GestionAcademica.IntegrationTests;

/// <summary>
/// Verifica contra MySQL real que la inscripción a una comisión exige tener aprobadas
/// (final con nota) las materias correlativas. La baja lógica de una materia requisito
/// no borra el final ya aprobado por el alumno.
/// </summary>
[Collection(MySqlCollection.Name)]
public sealed class CorrelatividadEnInscripcionTests
{
    private readonly MySqlDatabaseFixture _fixture;

    public CorrelatividadEnInscripcionTests(MySqlDatabaseFixture fixture) => _fixture = fixture;

    [Fact]
    public async Task Rechaza_la_inscripcion_si_no_cumple_la_correlatividad()
    {
        await using var db = _fixture.CreateContext();
        var escenario = await PrepararEscenarioAsync(db);

        await Assert.ThrowsAsync<CorrelativaIncumplidaException>(
            () => InscribirAsync(db, escenario));
    }

    [Fact]
    public async Task Acepta_la_inscripcion_con_la_materia_requisito_aprobada()
    {
        await using var db = _fixture.CreateContext();
        var escenario = await PrepararEscenarioAsync(db);

        await AprobarRequisitoAsync(db, escenario);

        var dto = await InscribirAsync(db, escenario);

        Assert.Equal(EstadoInscripcionComision.Inscripto, dto.Estado);
    }

    [Fact]
    public async Task Rechaza_la_inscripcion_con_la_materia_requisito_solo_regularizada()
    {
        await using var db = _fixture.CreateContext();
        var escenario = await PrepararEscenarioAsync(db);

        db.InscripcionesComision.Add(new InscripcionComision
        {
            IdInscripcionCarrera = escenario.IdInscripcionCarrera,
            IdComision = escenario.IdComisionRequisito,
            Estado = EstadoInscripcionComision.Inscripto,
            Condicion = CondicionCursada.Regular,
            FechaInscripcion = DateTime.UtcNow,
        });
        await db.SaveChangesAsync();

        await Assert.ThrowsAsync<CorrelativaIncumplidaException>(
            () => InscribirAsync(db, escenario));
    }

    [Fact]
    public async Task Una_cursada_dada_de_baja_no_cumple_la_correlatividad()
    {
        await using var db = _fixture.CreateContext();
        var escenario = await PrepararEscenarioAsync(db);

        db.InscripcionesComision.Add(new InscripcionComision
        {
            IdInscripcionCarrera = escenario.IdInscripcionCarrera,
            IdComision = escenario.IdComisionRequisito,
            Estado = EstadoInscripcionComision.Baja,
            Condicion = CondicionCursada.Regular,
            FechaInscripcion = DateTime.UtcNow,
        });
        await db.SaveChangesAsync();

        await Assert.ThrowsAsync<CorrelativaIncumplidaException>(
            () => InscribirAsync(db, escenario));
    }

    [Fact]
    public async Task Una_materia_requisito_inactiva_conserva_el_final_aprobado_del_alumno()
    {
        await using var db = _fixture.CreateContext();
        var escenario = await PrepararEscenarioAsync(db);

        await AprobarRequisitoAsync(db, escenario);
        await DesactivarMateriaAsync(db, escenario.IdMateriaRequisito);

        var dto = await InscribirAsync(db, escenario);

        Assert.Equal(EstadoInscripcionComision.Inscripto, dto.Estado);
    }

    [Fact]
    public async Task El_error_de_correlatividad_nombra_la_materia_aunque_este_inactiva()
    {
        await using var db = _fixture.CreateContext();
        var escenario = await PrepararEscenarioAsync(db);

        await DesactivarMateriaAsync(db, escenario.IdMateriaRequisito);

        var ex = await Assert.ThrowsAsync<CorrelativaIncumplidaException>(
            () => InscribirAsync(db, escenario));

        Assert.Contains(escenario.NombreMateriaRequisito, ex.Message, StringComparison.Ordinal);
    }

    // ---------- Helpers ----------

    private async Task AprobarRequisitoAsync(GestionAcademicaDbContext db, Escenario escenario)
    {
        var examen = new Examen
        {
            IdMateria = escenario.IdMateriaRequisito,
            IdPeriodo = _fixture.IdPeriodo,
            Fecha = DateTime.UtcNow,
            Aula = "A1",
        };
        db.Examenes.Add(examen);
        await db.SaveChangesAsync();

        db.InscripcionesExamen.Add(new InscripcionExamen
        {
            IdInscripcionCarrera = escenario.IdInscripcionCarrera,
            IdExamen = examen.IdExamen,
            Estado = EstadoInscripcionExamen.Presente,
            Nota = 8m,
            FechaInscripcion = DateTime.UtcNow,
        });
        await db.SaveChangesAsync();
    }

    private static async Task DesactivarMateriaAsync(GestionAcademicaDbContext db, int idMateria)
    {
        var materia = await db.Materias.FirstAsync(m => m.IdMateria == idMateria);
        materia.Activa = false;
        await db.SaveChangesAsync();
    }

    private sealed record Escenario(
        int IdPersona,
        int IdInscripcionCarrera,
        int IdComision,
        int IdComisionRequisito,
        int IdMateriaRequisito,
        string NombreMateriaRequisito);

    private static Task<InscripcionComisionDto> InscribirAsync(
        GestionAcademicaDbContext db, Escenario escenario)
    {
        var handler = new CreateInscripcionComisionCommandHandler(db, new InscripcionComisionService(db));

        return handler.Handle(
            new CreateInscripcionComisionCommand(
                new CrearInscripcionComisionRequest(escenario.IdInscripcionCarrera, escenario.IdComision),
                new Solicitante(escenario.IdPersona, AppRoles.Alumno)),
            CancellationToken.None);
    }

    private async Task<Escenario> PrepararEscenarioAsync(GestionAcademicaDbContext db)
    {
        var sufijo = Guid.NewGuid().ToString("N")[..8];

        // 'materia' exige tener 'requisito' regularizada.
        var requisito = NuevaMateria(_fixture.IdCarrera, $"R{sufijo[..5]}", "Materia requisito", anio: 1);
        var materia = NuevaMateria(_fixture.IdCarrera, $"M{sufijo[..5]}", "Materia con correlatividad", anio: 2);
        db.Materias.AddRange(requisito, materia);
        await db.SaveChangesAsync();

        db.Correlatividades.Add(new Correlatividad
        {
            IdMateria = materia.IdMateria,
            IdMateriaRequisito = requisito.IdMateria,
        });

        var comision = NuevaComision(materia.IdMateria, $"C{sufijo[..6]}");
        var comisionRequisito = NuevaComision(requisito.IdMateria, $"R{sufijo[..6]}");
        db.Comisiones.AddRange(comision, comisionRequisito);

        var persona = new Persona
        {
            Nombre = "Alumno",
            Apellido = "Correlatividad",
            Dni = $"K{sufijo}",
            Sexo = Sexo.PrefieroNoDecir,
            FechaNacimiento = new DateOnly(2000, 1, 1),
            Email = $"k{sufijo}@test.local",
            Username = $"k{sufijo}",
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

        return new Escenario(
            persona.IdPersona,
            inscripcion.IdInscripcionCarrera,
            comision.IdComision,
            comisionRequisito.IdComision,
            requisito.IdMateria,
            requisito.Nombre);
    }

    private static Materia NuevaMateria(int idCarrera, string codigo, string nombre, short anio) => new()
    {
        IdCarrera = idCarrera,
        Codigo = codigo,
        Nombre = nombre,
        AnioEnCarrera = anio,
        RegimenCursada = RegimenCursada.Cuatrimestral,
        CargaHorariaTotal = 32,
        Activa = true,
    };

    private Comision NuevaComision(int idMateria, string codigo) => new()
    {
        IdMateria = idMateria,
        IdPeriodo = _fixture.IdPeriodo,
        Codigo = codigo,
        Turno = Turno.Noche,
        ModalidadDictado = ModalidadDictado.Presencial,
        CupoMaximo = null,
        ListaEsperaMaxima = null,
        Activo = true,
    };
}
