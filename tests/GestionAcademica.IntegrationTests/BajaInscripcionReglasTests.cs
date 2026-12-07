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
/// Verifica contra MySQL real que la baja de una cursada y de una mesa de examen solo
/// está permitida mientras la ventana de inscripción del período está abierta.
/// </summary>
[Collection(MySqlCollection.Name)]
public sealed class BajaInscripcionReglasTests
{
    private readonly MySqlDatabaseFixture _fixture;

    public BajaInscripcionReglasTests(MySqlDatabaseFixture fixture) => _fixture = fixture;

    // ---------- Cursadas ----------

    [Fact]
    public async Task Baja_de_cursada_se_rechaza_cuando_el_periodo_cerro()
    {
        await using var db = _fixture.CreateContext();
        var sufijo = Guid.NewGuid().ToString("N")[..8];

        var periodo = NuevaPeriodo(sufijo, comisiones: false, finales: true);
        db.Periodos.Add(periodo);
        await db.SaveChangesAsync();

        var comision = await NuevaComisionAsync(db, sufijo, periodo.IdPeriodo);
        var (idPersona, idInscripcionCarrera) = await NuevaInscripcionAsync(db, sufijo);

        var inscripcion = await NuevaCursadaAsync(db, idInscripcionCarrera, comision.IdComision);

        var ex = await Assert.ThrowsAsync<VentanaInscripcionCerradaException>(
            () => DarDeBajaCursadaAsync(db, inscripcion.IdInscripcionComision, idPersona));

        Assert.Contains("comisiones", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Baja_de_cursada_exitosa_cuando_el_periodo_esta_abierto()
    {
        await using var db = _fixture.CreateContext();
        var sufijo = Guid.NewGuid().ToString("N")[..8];

        var periodo = NuevaPeriodo(sufijo, comisiones: true, finales: true);
        db.Periodos.Add(periodo);
        await db.SaveChangesAsync();

        var comision = await NuevaComisionAsync(db, sufijo, periodo.IdPeriodo);
        var (idPersona, idInscripcionCarrera) = await NuevaInscripcionAsync(db, sufijo);

        var inscripcion = await NuevaCursadaAsync(db, idInscripcionCarrera, comision.IdComision);

        await DarDeBajaCursadaAsync(db, inscripcion.IdInscripcionComision, idPersona);

        var estado = await db.InscripcionesComision
            .Where(i => i.IdInscripcionComision == inscripcion.IdInscripcionComision)
            .Select(i => i.Estado)
            .FirstAsync();

        Assert.Equal(EstadoInscripcionComision.Baja, estado);
    }

    [Fact]
    public async Task Baja_de_cursada_se_rechaza_el_dia_de_inicio()
    {
        await using var db = _fixture.CreateContext();
        var sufijo = Guid.NewGuid().ToString("N")[..8];

        var periodo = NuevaPeriodo(
            sufijo,
            comisiones: true,
            finales: true,
            fechaInicio: DateOnly.FromDateTime(DateTime.Today));
        db.Periodos.Add(periodo);
        await db.SaveChangesAsync();

        var comision = await NuevaComisionAsync(db, sufijo, periodo.IdPeriodo);
        var (idPersona, idInscripcionCarrera) = await NuevaInscripcionAsync(db, sufijo);
        var inscripcion = await NuevaCursadaAsync(db, idInscripcionCarrera, comision.IdComision);

        var ex = await Assert.ThrowsAsync<VentanaInscripcionCerradaException>(
            () => DarDeBajaCursadaAsync(db, inscripcion.IdInscripcionComision, idPersona));

        Assert.Contains("venció", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Baja_de_cursada_se_rechaza_despues_del_inicio()
    {
        await using var db = _fixture.CreateContext();
        var sufijo = Guid.NewGuid().ToString("N")[..8];

        var periodo = NuevaPeriodo(
            sufijo,
            comisiones: true,
            finales: true,
            fechaInicio: DateOnly.FromDateTime(DateTime.Today).AddDays(-1));
        db.Periodos.Add(periodo);
        await db.SaveChangesAsync();

        var comision = await NuevaComisionAsync(db, sufijo, periodo.IdPeriodo);
        var (idPersona, idInscripcionCarrera) = await NuevaInscripcionAsync(db, sufijo);
        var inscripcion = await NuevaCursadaAsync(db, idInscripcionCarrera, comision.IdComision);

        var ex = await Assert.ThrowsAsync<VentanaInscripcionCerradaException>(
            () => DarDeBajaCursadaAsync(db, inscripcion.IdInscripcionComision, idPersona));

        Assert.Contains("venció", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    // ---------- Mesas de examen ----------

    [Fact]
    public async Task Baja_de_mesa_se_rechaza_cuando_la_ventana_de_finales_cerro()
    {
        await using var db = _fixture.CreateContext();
        var sufijo = Guid.NewGuid().ToString("N")[..8];

        var periodo = NuevaPeriodo(sufijo, comisiones: true, finales: false);
        db.Periodos.Add(periodo);
        await db.SaveChangesAsync();

        var materia = await NuevaMateriaAsync(db, sufijo);
        var (idPersona, idInscripcionCarrera) = await NuevaInscripcionAsync(db, sufijo);

        var inscripcion = await NuevaInscripcionExamenAsync(db, idInscripcionCarrera, materia.IdMateria, periodo.IdPeriodo);

        var ex = await Assert.ThrowsAsync<VentanaInscripcionCerradaException>(
            () => DarDeBajaExamenAsync(db, inscripcion.IdInscripcionExamen, idPersona));

        Assert.Contains("finales", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Baja_de_mesa_elimina_la_inscripcion_cuando_la_ventana_esta_abierta()
    {
        await using var db = _fixture.CreateContext();
        var sufijo = Guid.NewGuid().ToString("N")[..8];

        var periodo = NuevaPeriodo(sufijo, comisiones: true, finales: true);
        db.Periodos.Add(periodo);
        await db.SaveChangesAsync();

        var materia = await NuevaMateriaAsync(db, sufijo);
        var (idPersona, idInscripcionCarrera) = await NuevaInscripcionAsync(db, sufijo);

        var inscripcion = await NuevaInscripcionExamenAsync(db, idInscripcionCarrera, materia.IdMateria, periodo.IdPeriodo);

        await DarDeBajaExamenAsync(db, inscripcion.IdInscripcionExamen, idPersona);

        var existe = await db.InscripcionesExamen
            .AnyAsync(i => i.IdInscripcionExamen == inscripcion.IdInscripcionExamen);

        Assert.False(existe);
    }

    [Fact]
    public async Task Baja_de_mesa_se_rechaza_el_dia_del_examen()
    {
        await using var db = _fixture.CreateContext();
        var sufijo = Guid.NewGuid().ToString("N")[..8];

        var periodo = NuevaPeriodo(sufijo, comisiones: true, finales: true);
        db.Periodos.Add(periodo);
        await db.SaveChangesAsync();

        var materia = await NuevaMateriaAsync(db, sufijo);
        var (idPersona, idInscripcionCarrera) = await NuevaInscripcionAsync(db, sufijo);

        var inscripcion = await NuevaInscripcionExamenAsync(
            db,
            idInscripcionCarrera,
            materia.IdMateria,
            periodo.IdPeriodo,
            fechaExamen: DateTime.Today.AddHours(9));

        var ex = await Assert.ThrowsAsync<VentanaInscripcionCerradaException>(
            () => DarDeBajaExamenAsync(db, inscripcion.IdInscripcionExamen, idPersona));

        Assert.Contains("venció", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Baja_de_mesa_se_rechaza_despues_del_examen()
    {
        await using var db = _fixture.CreateContext();
        var sufijo = Guid.NewGuid().ToString("N")[..8];

        var periodo = NuevaPeriodo(sufijo, comisiones: true, finales: true);
        db.Periodos.Add(periodo);
        await db.SaveChangesAsync();

        var materia = await NuevaMateriaAsync(db, sufijo);
        var (idPersona, idInscripcionCarrera) = await NuevaInscripcionAsync(db, sufijo);

        var inscripcion = await NuevaInscripcionExamenAsync(
            db,
            idInscripcionCarrera,
            materia.IdMateria,
            periodo.IdPeriodo,
            fechaExamen: DateTime.Today.AddDays(-1).AddHours(9));

        var ex = await Assert.ThrowsAsync<VentanaInscripcionCerradaException>(
            () => DarDeBajaExamenAsync(db, inscripcion.IdInscripcionExamen, idPersona));

        Assert.Contains("venció", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Baja_de_mesa_se_rechaza_si_ya_fue_rendida()
    {
        await using var db = _fixture.CreateContext();
        var sufijo = Guid.NewGuid().ToString("N")[..8];

        var periodo = NuevaPeriodo(sufijo, comisiones: true, finales: true);
        db.Periodos.Add(periodo);
        await db.SaveChangesAsync();

        var materia = await NuevaMateriaAsync(db, sufijo);
        var (idPersona, idInscripcionCarrera) = await NuevaInscripcionAsync(db, sufijo);

        var inscripcion = await NuevaInscripcionExamenAsync(db, idInscripcionCarrera, materia.IdMateria, periodo.IdPeriodo);

        inscripcion.Estado = EstadoInscripcionExamen.Presente;
        inscripcion.Nota = 7m;
        await db.SaveChangesAsync();

        var ex = await Assert.ThrowsAsync<ReglaDeNegocioException>(
            () => DarDeBajaExamenAsync(db, inscripcion.IdInscripcionExamen, idPersona));

        Assert.Contains("rendida", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    // ---------- Helpers ----------

    private static short AnioUnico(string sufijo)
        => (short)(1000 + int.Parse(sufijo[..3], System.Globalization.NumberStyles.HexNumber));

    private Periodo NuevaPeriodo(
        string sufijo, bool comisiones, bool finales, DateOnly? fechaInicio = null)
    {
        var anio = AnioUnico(sufijo);
        var inicio = fechaInicio ?? DateOnly.FromDateTime(DateTime.Today).AddDays(10);
        return new Periodo
        {
            Anio = anio,
            Tipo = TipoPeriodo.Anual,
            FechaInicio = inicio,
            FechaFin = inicio.AddMonths(6),
            InscripcionComisionesAbierta = comisiones,
            InscripcionFinalesAbierta = finales,
            Activo = true,
        };
    }

    private async Task<Materia> NuevaMateriaAsync(GestionAcademicaDbContext db, string sufijo)
    {
        var materia = new Materia
        {
            IdCarrera = _fixture.IdCarrera,
            Codigo = $"B{sufijo[..6]}",
            Nombre = $"Materia baja {sufijo[..4]}",
            AnioEnCarrera = 1,
            RegimenCursada = RegimenCursada.Cuatrimestral,
            CargaHorariaTotal = 32,
            Activa = true,
        };
        db.Materias.Add(materia);
        await db.SaveChangesAsync();
        return materia;
    }

    private async Task<Comision> NuevaComisionAsync(
        GestionAcademicaDbContext db, string sufijo, int idPeriodo)
    {
        var materia = await NuevaMateriaAsync(db, sufijo);
        var comision = new Comision
        {
            IdMateria = materia.IdMateria,
            IdPeriodo = idPeriodo,
            Codigo = $"B{sufijo[..6]}",
            Turno = Turno.Noche,
            ModalidadDictado = ModalidadDictado.Presencial,
            CupoMaximo = null,
            ListaEsperaMaxima = null,
            Activo = true,
        };
        db.Comisiones.Add(comision);
        await db.SaveChangesAsync();
        return comision;
    }

    private async Task<(int IdPersona, int IdInscripcionCarrera)> NuevaInscripcionAsync(
        GestionAcademicaDbContext db, string sufijo)
    {
        var persona = new Persona
        {
            Nombre = "Alumno",
            Apellido = "Baja",
            Dni = $"B{sufijo}",
            Sexo = Sexo.PrefieroNoDecir,
            FechaNacimiento = new DateOnly(2000, 1, 1),
            Email = $"b{sufijo}@test.local",
            Username = $"b{sufijo}",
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

        return (persona.IdPersona, inscripcion.IdInscripcionCarrera);
    }

    private static async Task<InscripcionComision> NuevaCursadaAsync(
        GestionAcademicaDbContext db, int idInscripcionCarrera, int idComision)
    {
        var inscripcion = new InscripcionComision
        {
            IdInscripcionCarrera = idInscripcionCarrera,
            IdComision = idComision,
            Estado = EstadoInscripcionComision.Inscripto,
            Condicion = null,
            FechaInscripcion = DateTime.UtcNow,
        };
        db.InscripcionesComision.Add(inscripcion);
        await db.SaveChangesAsync();
        return inscripcion;
    }

    private static async Task<InscripcionExamen> NuevaInscripcionExamenAsync(
        GestionAcademicaDbContext db,
        int idInscripcionCarrera,
        int idMateria,
        int idPeriodo,
        DateTime? fechaExamen = null)
    {
        var examen = new Examen
        {
            IdMateria = idMateria,
            IdPeriodo = idPeriodo,
            Fecha = fechaExamen ?? DateTime.Today.AddDays(10).AddHours(9),
            Activo = true,
        };
        db.Examenes.Add(examen);
        await db.SaveChangesAsync();

        var inscripcion = new InscripcionExamen
        {
            IdInscripcionCarrera = idInscripcionCarrera,
            IdExamen = examen.IdExamen,
            Estado = EstadoInscripcionExamen.Inscripto,
            Nota = null,
            FechaInscripcion = DateTime.UtcNow,
        };
        db.InscripcionesExamen.Add(inscripcion);
        await db.SaveChangesAsync();
        return inscripcion;
    }

    private static Task<InscripcionComisionDto> DarDeBajaCursadaAsync(
        GestionAcademicaDbContext db, int idInscripcionComision, int idPersona)
    {
        var handler = new BajaInscripcionComisionCommandHandler(
            db, new InscripcionComisionService(db));

        return handler.Handle(
            new BajaInscripcionComisionCommand(
                idInscripcionComision,
                new Solicitante(idPersona, AppRoles.Alumno)),
            CancellationToken.None);
    }

    private static Task DarDeBajaExamenAsync(
        GestionAcademicaDbContext db, int idInscripcionExamen, int idPersona)
    {
        var handler = new BajaInscripcionExamenCommandHandler(db);

        return handler.Handle(
            new BajaInscripcionExamenCommand(
                idInscripcionExamen,
                new Solicitante(idPersona, AppRoles.Alumno)),
            CancellationToken.None);
    }
}
