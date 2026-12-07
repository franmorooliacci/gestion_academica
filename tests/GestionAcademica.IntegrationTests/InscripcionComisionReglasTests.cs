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
/// Verifica contra MySQL real las reglas de alta a comisiones: no se puede cursar una
/// materia ya aprobada ni anotarse en dos comisiones vigentes de la misma materia.
/// </summary>
[Collection(MySqlCollection.Name)]
public sealed class InscripcionComisionReglasTests
{
    private readonly MySqlDatabaseFixture _fixture;

    public InscripcionComisionReglasTests(MySqlDatabaseFixture fixture) => _fixture = fixture;

    [Fact]
    public async Task Rechaza_la_inscripcion_si_la_materia_ya_esta_aprobada()
    {
        await using var db = _fixture.CreateContext();
        var sufijo = Guid.NewGuid().ToString("N")[..8];

        var materia = NuevaMateria(sufijo);
        db.Materias.Add(materia);
        await db.SaveChangesAsync();

        var comision = NuevaComision(materia.IdMateria, $"C{sufijo[..6]}");
        db.Comisiones.Add(comision);
        await db.SaveChangesAsync();

        var (idPersona, idInscripcionCarrera) = await NuevaInscripcionAsync(db, sufijo);

        var examen = new Examen
        {
            IdMateria = materia.IdMateria,
            IdPeriodo = _fixture.IdPeriodo,
            Fecha = new DateTime(2030, 7, 1, 9, 0, 0, DateTimeKind.Unspecified),
        };
        db.Examenes.Add(examen);
        await db.SaveChangesAsync();

        db.InscripcionesExamen.Add(new InscripcionExamen
        {
            IdInscripcionCarrera = idInscripcionCarrera,
            IdExamen = examen.IdExamen,
            Estado = EstadoInscripcionExamen.Presente,
            Nota = 7m,
            FechaInscripcion = DateTime.UtcNow,
        });
        await db.SaveChangesAsync();

        var ex = await Assert.ThrowsAsync<ReglaDeNegocioException>(
            () => InscribirAsync(db, idInscripcionCarrera, comision.IdComision, idPersona));

        Assert.Contains("aprobada", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Rechaza_anotarse_en_otra_comision_de_la_misma_materia()
    {
        await using var db = _fixture.CreateContext();
        var sufijo = Guid.NewGuid().ToString("N")[..8];

        var materia = NuevaMateria(sufijo);
        db.Materias.Add(materia);
        await db.SaveChangesAsync();

        var comisionA = NuevaComision(materia.IdMateria, $"A{sufijo[..6]}");
        var comisionB = NuevaComision(materia.IdMateria, $"B{sufijo[..6]}");
        db.Comisiones.AddRange(comisionA, comisionB);
        await db.SaveChangesAsync();

        var (idPersona, idInscripcionCarrera) = await NuevaInscripcionAsync(db, sufijo);

        var primera = await InscribirAsync(db, idInscripcionCarrera, comisionA.IdComision, idPersona);
        Assert.Equal(EstadoInscripcionComision.Inscripto, primera.Estado);

        var ex = await Assert.ThrowsAsync<ReglaDeNegocioException>(
            () => InscribirAsync(db, idInscripcionCarrera, comisionB.IdComision, idPersona));

        Assert.Contains("otra comisión", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Rechaza_la_inscripcion_el_dia_de_inicio()
    {
        await using var db = _fixture.CreateContext();
        var sufijo = Guid.NewGuid().ToString("N")[..8];
        var anio = AnioUnico(sufijo);

        var periodo = NuevoPeriodo(anio, DateOnly.FromDateTime(DateTime.Today));
        db.Periodos.Add(periodo);
        await db.SaveChangesAsync();

        var materia = NuevaMateria(sufijo);
        db.Materias.Add(materia);
        await db.SaveChangesAsync();

        var comision = NuevaComision(materia.IdMateria, $"C{sufijo[..6]}", periodo.IdPeriodo);
        db.Comisiones.Add(comision);
        await db.SaveChangesAsync();

        var (idPersona, idInscripcionCarrera) = await NuevaInscripcionAsync(db, sufijo, anio);

        var ex = await Assert.ThrowsAsync<VentanaInscripcionCerradaException>(
            () => InscribirAsync(db, idInscripcionCarrera, comision.IdComision, idPersona));

        Assert.Contains("venció", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Rechaza_la_inscripcion_despues_del_inicio()
    {
        await using var db = _fixture.CreateContext();
        var sufijo = Guid.NewGuid().ToString("N")[..8];
        var anio = AnioUnico(sufijo);

        var periodo = NuevoPeriodo(anio, DateOnly.FromDateTime(DateTime.Today).AddDays(-1));
        db.Periodos.Add(periodo);
        await db.SaveChangesAsync();

        var materia = NuevaMateria(sufijo);
        db.Materias.Add(materia);
        await db.SaveChangesAsync();

        var comision = NuevaComision(materia.IdMateria, $"C{sufijo[..6]}", periodo.IdPeriodo);
        db.Comisiones.Add(comision);
        await db.SaveChangesAsync();

        var (idPersona, idInscripcionCarrera) = await NuevaInscripcionAsync(db, sufijo, anio);

        var ex = await Assert.ThrowsAsync<VentanaInscripcionCerradaException>(
            () => InscribirAsync(db, idInscripcionCarrera, comision.IdComision, idPersona));

        Assert.Contains("venció", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    // ---------- Helpers ----------

    private static short AnioUnico(string sufijo)
        => (short)(1000 + int.Parse(sufijo[..3], System.Globalization.NumberStyles.HexNumber));

    private static Periodo NuevoPeriodo(short anio, DateOnly fechaInicio) => new()
    {
        Anio = anio,
        Tipo = TipoPeriodo.Anual,
        FechaInicio = fechaInicio,
        FechaFin = fechaInicio.AddMonths(6),
        InscripcionComisionesAbierta = true,
        InscripcionFinalesAbierta = true,
        Activo = true,
    };

    private Materia NuevaMateria(string sufijo) => new()
    {
        IdCarrera = _fixture.IdCarrera,
        Codigo = $"M{sufijo[..6]}",
        Nombre = $"Materia reglas {sufijo[..4]}",
        AnioEnCarrera = 2,
        RegimenCursada = RegimenCursada.Cuatrimestral,
        CargaHorariaTotal = 32,
        Activa = true,
    };

    private Comision NuevaComision(int idMateria, string codigo, int? idPeriodo = null) => new()
    {
        IdMateria = idMateria,
        IdPeriodo = idPeriodo ?? _fixture.IdPeriodo,
        Codigo = codigo,
        Turno = Turno.Noche,
        ModalidadDictado = ModalidadDictado.Presencial,
        CupoMaximo = null,
        ListaEsperaMaxima = null,
        Activo = true,
    };

    private async Task<(int IdPersona, int IdInscripcionCarrera)> NuevaInscripcionAsync(
        GestionAcademicaDbContext db, string sufijo, short anioReinscripcion = 2030)
    {
        var persona = new Persona
        {
            Nombre = "Alumno",
            Apellido = "Reglas",
            Dni = $"L{sufijo}",
            Sexo = Sexo.PrefieroNoDecir,
            FechaNacimiento = new DateOnly(2000, 1, 1),
            Email = $"l{sufijo}@test.local",
            Username = $"l{sufijo}",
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
            AnioUltimaReinscripcion = anioReinscripcion,
            Estado = EstadoInscripcionCarrera.Activa,
        };
        db.InscripcionesCarrera.Add(inscripcion);
        await db.SaveChangesAsync();

        return (persona.IdPersona, inscripcion.IdInscripcionCarrera);
    }

    private static Task<InscripcionComisionDto> InscribirAsync(
        GestionAcademicaDbContext db, int idInscripcionCarrera, int idComision, int idPersona)
    {
        var handler = new CreateInscripcionComisionCommandHandler(
            db, new InscripcionComisionService(db));

        return handler.Handle(
            new CreateInscripcionComisionCommand(
                new CrearInscripcionComisionRequest(idInscripcionCarrera, idComision),
                new Solicitante(idPersona, AppRoles.Alumno)),
            CancellationToken.None);
    }
}
