using GestionAcademica.Application.Common;
using GestionAcademica.Application.UseCases.GestionAcademica;
using GestionAcademica.Domain.Entities;
using GestionAcademica.Domain.Exceptions;
using GestionAcademica.Infrastructure.Persistence;
using GestionAcademica.Shared.Contracts.Constants;
using GestionAcademica.Shared.Contracts.DTOs;
using GestionAcademica.Shared.Contracts.Enums;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace GestionAcademica.IntegrationTests;

/// <summary>
/// Plazos de edición docente, guardado atómico de condiciones de cursada y
/// estadísticas académicas separadas por carrera.
/// </summary>
[Collection(MySqlCollection.Name)]
public sealed class PlazosYEstadisticasTests
{
    private readonly MySqlDatabaseFixture _fixture;

    public PlazosYEstadisticasTests(MySqlDatabaseFixture fixture) => _fixture = fixture;

    [Fact]
    public async Task No_se_puede_cargar_condicion_con_periodo_vencido()
    {
        await using var db = _fixture.CreateContext();
        var (_, alumno, inscripcion) = await PrepararComisionAsync(db, estado: EstadoInscripcionComision.Inscripto);
        var docente = await NuevaPersonaAsync(db);
        await AgregarAsignacionDocenteAsync(db, docente.IdPersona);

        var handler = new UpdateCondicionInscripcionComisionCommandHandler(
            db, new RelojFijo(new DateOnly(2031, 1, 1)));

        await Assert.ThrowsAsync<ReglaDeNegocioException>(() => handler.Handle(
            new UpdateCondicionInscripcionComisionCommand(
                inscripcion.IdInscripcionComision,
                new ActualizarCondicionRequest(CondicionCursada.Regular),
                new Solicitante(docente.IdPersona, AppRoles.Profesor)),
            CancellationToken.None));

        var actual = await db.InscripcionesComision.AsNoTracking()
            .FirstAsync(i => i.IdInscripcionComision == inscripcion.IdInscripcionComision);
        Assert.Null(actual.Condicion);
    }

    [Fact]
    public async Task El_guardado_por_lote_de_condiciones_es_atomico()
    {
        await using var db = _fixture.CreateContext();
        var (comision, _, primera) = await PrepararComisionAsync(db, estado: EstadoInscripcionComision.Inscripto);
        var segunda = await AgregarInscripcionAComisionAsync(db, comision.IdComision, EstadoInscripcionComision.EnEspera);
        var docente = await NuevaPersonaAsync(db);
        await AgregarAsignacionDocenteAsync(db, docente.IdPersona);

        var handler = new ActualizarCondicionesInscripcionComisionCommandHandler(
            db, new RelojFijo(new DateOnly(2030, 12, 31)));

        await Assert.ThrowsAsync<ReglaDeNegocioException>(() => handler.Handle(
            new ActualizarCondicionesInscripcionComisionCommand(
                new ActualizarCondicionesRequest(
                [
                    new ActualizarCondicionItem(primera.IdInscripcionComision, CondicionCursada.Regular),
                    new ActualizarCondicionItem(segunda.IdInscripcionComision, CondicionCursada.Libre),
                ]),
                new Solicitante(docente.IdPersona, AppRoles.Profesor)),
            CancellationToken.None));

        var primeraActual = await db.InscripcionesComision.AsNoTracking()
            .FirstAsync(i => i.IdInscripcionComision == primera.IdInscripcionComision);
        var segundaActual = await db.InscripcionesComision.AsNoTracking()
            .FirstAsync(i => i.IdInscripcionComision == segunda.IdInscripcionComision);
        Assert.Null(primeraActual.Condicion);
        Assert.Null(segundaActual.Condicion);
    }

    [Fact]
    public async Task El_guardado_por_lote_confirma_las_condiciones_el_ultimo_dia()
    {
        await using var db = _fixture.CreateContext();
        var (comision, _, primera) = await PrepararComisionAsync(db, estado: EstadoInscripcionComision.Inscripto);
        var segunda = await AgregarInscripcionAComisionAsync(db, comision.IdComision, EstadoInscripcionComision.Inscripto);
        var docente = await NuevaPersonaAsync(db);
        await AgregarAsignacionDocenteAsync(db, docente.IdPersona);

        var handler = new ActualizarCondicionesInscripcionComisionCommandHandler(
            db, new RelojFijo(new DateOnly(2030, 12, 31)));
        var resultado = await handler.Handle(
            new ActualizarCondicionesInscripcionComisionCommand(
                new ActualizarCondicionesRequest(
                [
                    new ActualizarCondicionItem(primera.IdInscripcionComision, CondicionCursada.Regular),
                    new ActualizarCondicionItem(segunda.IdInscripcionComision, CondicionCursada.Libre),
                ]),
                new Solicitante(docente.IdPersona, AppRoles.Profesor)),
            CancellationToken.None);

        Assert.Equal(2, resultado.Count);
        Assert.Equal(CondicionCursada.Regular, resultado[0].Condicion);
        Assert.Equal(CondicionCursada.Libre, resultado[1].Condicion);
    }

    [Fact]
    public async Task El_acta_no_se_modifica_pasada_la_fecha_del_examen()
    {
        await using var db = _fixture.CreateContext();
        var alumno = await NuevaPersonaAsync(db);
        var inscripcionCarrera = await AgregarInscripcionCarreraAsync(db, alumno.IdPersona, _fixture.IdCarrera);
        var examen = new Examen
        {
            IdMateria = _fixture.IdMateria,
            IdPeriodo = _fixture.IdPeriodo,
            Fecha = new DateTime(2020, 6, 1, 9, 0, 0),
            Aula = "A1",
        };
        db.Examenes.Add(examen);
        await db.SaveChangesAsync();

        var inscripcionExamen = new InscripcionExamen
        {
            IdInscripcionCarrera = inscripcionCarrera.IdInscripcionCarrera,
            IdExamen = examen.IdExamen,
            Estado = EstadoInscripcionExamen.Inscripto,
            FechaInscripcion = DateTime.UtcNow,
        };
        db.InscripcionesExamen.Add(inscripcionExamen);
        var docente = await NuevaPersonaAsync(db);
        await AgregarAsignacionDocenteAsync(db, docente.IdPersona);
        await db.SaveChangesAsync();

        var solicitud = new CerrarActaExamenCommand(
            examen.IdExamen,
            new CerrarActaExamenRequest(
            [
                new ActaInscripcionItem(
                    inscripcionExamen.IdInscripcionExamen,
                    EstadoInscripcionExamen.Presente,
                    8m),
            ]),
            new Solicitante(docente.IdPersona, AppRoles.Profesor));

        var enFecha = new CerrarActaExamenCommandHandler(
            db, new RelojFijo(new DateOnly(2020, 6, 1)));
        await enFecha.Handle(solicitud, CancellationToken.None);

        var vencido = new CerrarActaExamenCommandHandler(
            db, new RelojFijo(new DateOnly(2020, 6, 2)));
        var solicitudModificada = solicitud with
        {
            Request = new CerrarActaExamenRequest(
            [
                new ActaInscripcionItem(
                    inscripcionExamen.IdInscripcionExamen,
                    EstadoInscripcionExamen.Presente,
                    6m),
            ]),
        };
        await Assert.ThrowsAsync<ReglaDeNegocioException>(
            () => vencido.Handle(solicitudModificada, CancellationToken.None));

        var actual = await db.InscripcionesExamen.AsNoTracking()
            .FirstAsync(i => i.IdInscripcionExamen == inscripcionExamen.IdInscripcionExamen);
        Assert.Equal(8m, actual.Nota);
    }

    [Fact]
    public async Task Las_estadisticas_se_calculan_por_carrera_y_promedian_aprobadas_y_desaprobadas()
    {
        await using var db = _fixture.CreateContext();
        var sufijo = Guid.NewGuid().ToString("N")[..6];
        var carreraA = await NuevaCarreraAsync(db, $"Carrera A {sufijo}");
        var carreraB = await NuevaCarreraAsync(db, $"Carrera B {sufijo}");
        var materiaA1 = await NuevaMateriaAsync(db, carreraA.IdCarrera, $"A1{sufijo}", "Materia A1");
        var materiaA2 = await NuevaMateriaAsync(db, carreraA.IdCarrera, $"A2{sufijo}", "Materia A2");
        var materiaB1 = await NuevaMateriaAsync(db, carreraB.IdCarrera, $"B1{sufijo}", "Materia B1");

        var alumno = await NuevaPersonaAsync(db);
        var inscripcionA = await AgregarInscripcionCarreraAsync(db, alumno.IdPersona, carreraA.IdCarrera);
        var inscripcionB = await AgregarInscripcionCarreraAsync(db, alumno.IdPersona, carreraB.IdCarrera);

        var comisionA2 = await NuevaComisionAsync(db, materiaA2.IdMateria, $"CA{sufijo}");
        db.InscripcionesComision.Add(new InscripcionComision
        {
            IdInscripcionCarrera = inscripcionA.IdInscripcionCarrera,
            IdComision = comisionA2.IdComision,
            Estado = EstadoInscripcionComision.Inscripto,
            Condicion = CondicionCursada.Regular,
            FechaInscripcion = DateTime.UtcNow,
        });

        await AgregarExamenRendidoAsync(db, inscripcionA, materiaA1.IdMateria, 2m);
        await AgregarExamenRendidoAsync(db, inscripcionA, materiaA1.IdMateria, 8m);
        await AgregarExamenRendidoAsync(db, inscripcionB, materiaB1.IdMateria, 9m);

        var handler = new GetMiEstadoAcademicoQueryHandler(db);
        var estado = await handler.Handle(
            new GetMiEstadoAcademicoQuery(new Solicitante(alumno.IdPersona, AppRoles.Alumno)),
            CancellationToken.None);

        var estadisticaA = Assert.Single(estado.EstadisticasCarrera,
            e => e.IdCarrera == carreraA.IdCarrera);
        var estadisticaB = Assert.Single(estado.EstadisticasCarrera,
            e => e.IdCarrera == carreraB.IdCarrera);

        Assert.Equal(1, estadisticaA.MateriasAprobadas);
        Assert.Equal(1, estadisticaA.MateriasRegularizadas);
        Assert.Equal(5m, estadisticaA.PromedioGeneral);
        Assert.Equal(1, estadisticaB.MateriasAprobadas);
        Assert.Equal(0, estadisticaB.MateriasRegularizadas);
        Assert.Equal(9m, estadisticaB.PromedioGeneral);
    }

    private async Task<(Comision Comision, Persona Alumno, InscripcionComision Inscripcion)> PrepararComisionAsync(
        GestionAcademicaDbContext db, EstadoInscripcionComision estado)
    {
        var sufijo = Guid.NewGuid().ToString("N")[..6];
        var comision = await NuevaComisionAsync(db, _fixture.IdMateria, $"C{sufijo}");
        var alumno = await NuevaPersonaAsync(db);
        var inscripcionCarrera = await AgregarInscripcionCarreraAsync(db, alumno.IdPersona, _fixture.IdCarrera);
        var inscripcion = new InscripcionComision
        {
            IdInscripcionCarrera = inscripcionCarrera.IdInscripcionCarrera,
            IdComision = comision.IdComision,
            Estado = estado,
            FechaInscripcion = DateTime.UtcNow,
        };
        db.InscripcionesComision.Add(inscripcion);
        await db.SaveChangesAsync();
        return (comision, alumno, inscripcion);
    }

    private async Task<InscripcionComision> AgregarInscripcionAComisionAsync(
        GestionAcademicaDbContext db, int idComision, EstadoInscripcionComision estado)
    {
        var alumno = await NuevaPersonaAsync(db);
        var inscripcionCarrera = await AgregarInscripcionCarreraAsync(db, alumno.IdPersona, _fixture.IdCarrera);
        var inscripcion = new InscripcionComision
        {
            IdInscripcionCarrera = inscripcionCarrera.IdInscripcionCarrera,
            IdComision = idComision,
            Estado = estado,
            FechaInscripcion = DateTime.UtcNow,
        };
        db.InscripcionesComision.Add(inscripcion);
        await db.SaveChangesAsync();
        return inscripcion;
    }

    private async Task<Comision> NuevaComisionAsync(
        GestionAcademicaDbContext db, int idMateria, string codigo)
    {
        var comision = new Comision
        {
            IdMateria = idMateria,
            IdPeriodo = _fixture.IdPeriodo,
            Codigo = codigo,
            Turno = Turno.Maniana,
            ModalidadDictado = ModalidadDictado.Presencial,
            Activo = true,
        };
        db.Comisiones.Add(comision);
        await db.SaveChangesAsync();
        return comision;
    }

    private async Task<Persona> NuevaPersonaAsync(GestionAcademicaDbContext db)
    {
        var sufijo = Guid.NewGuid().ToString("N")[..8];
        var bytes = Guid.NewGuid().ToByteArray();
        var dni = (BitConverter.ToUInt32(bytes, 0) % 90_000_000 + 10_000_000).ToString();
        var persona = new Persona
        {
            Nombre = "Persona",
            Apellido = "Prueba",
            Dni = dni,
            Sexo = Sexo.PrefieroNoDecir,
            FechaNacimiento = new DateOnly(2000, 1, 1),
            Telefono = "1145678901",
            Domicilio = "Av. Siempre Viva 742",
            Email = $"p{sufijo}@test.local",
            Username = $"p{sufijo}",
            PasswordHash = "hash",
            Activo = true,
            FechaRegistro = DateTime.UtcNow,
        };
        db.Personas.Add(persona);
        await db.SaveChangesAsync();
        return persona;
    }

    private async Task AgregarAsignacionDocenteAsync(
        GestionAcademicaDbContext db, int idPersona)
    {
        db.AsignacionesDocentes.Add(new AsignacionDocente
        {
            IdMateria = _fixture.IdMateria,
            IdPersona = idPersona,
            Cargo = CargoDocente.ProfesorAdjunto,
            FechaDesde = DateOnly.FromDateTime(DateTime.Today).AddDays(-30),
            Activo = true,
        });
        await db.SaveChangesAsync();
    }

    private static async Task<InscripcionCarrera> AgregarInscripcionCarreraAsync(
        GestionAcademicaDbContext db, int idPersona, int idCarrera)
    {
        var inscripcion = new InscripcionCarrera
        {
            IdPersona = idPersona,
            IdCarrera = idCarrera,
            FechaInscripcion = DateTime.UtcNow,
            Estado = EstadoInscripcionCarrera.Activa,
        };
        db.InscripcionesCarrera.Add(inscripcion);
        await db.SaveChangesAsync();
        return inscripcion;
    }

    private static async Task<Carrera> NuevaCarreraAsync(
        GestionAcademicaDbContext db, string nombre)
    {
        var carrera = new Carrera
        {
            Nombre = nombre,
            Tipo = TipoCarrera.Grado,
            TituloOtorgado = "Título de prueba",
            DuracionAnios = 3,
            Activa = true,
        };
        db.Carreras.Add(carrera);
        await db.SaveChangesAsync();
        return carrera;
    }

    private static async Task<Materia> NuevaMateriaAsync(
        GestionAcademicaDbContext db, int idCarrera, string codigo, string nombre)
    {
        var materia = new Materia
        {
            IdCarrera = idCarrera,
            Codigo = codigo,
            Nombre = nombre,
            AnioEnCarrera = 1,
            RegimenCursada = RegimenCursada.Cuatrimestral,
            CargaHorariaTotal = 64,
            Activa = true,
        };
        db.Materias.Add(materia);
        await db.SaveChangesAsync();
        return materia;
    }

    private async Task AgregarExamenRendidoAsync(
        GestionAcademicaDbContext db,
        InscripcionCarrera inscripcion,
        int idMateria,
        decimal nota)
    {
        var examen = new Examen
        {
            IdMateria = idMateria,
            IdPeriodo = _fixture.IdPeriodo,
            Fecha = DateTime.UtcNow.AddDays(-10),
            Aula = "A1",
        };
        db.Examenes.Add(examen);
        await db.SaveChangesAsync();

        db.InscripcionesExamen.Add(new InscripcionExamen
        {
            IdInscripcionCarrera = inscripcion.IdInscripcionCarrera,
            IdExamen = examen.IdExamen,
            Estado = EstadoInscripcionExamen.Presente,
            Nota = nota,
            FechaInscripcion = DateTime.UtcNow,
        });
        await db.SaveChangesAsync();
    }

    private sealed class RelojFijo(DateOnly fecha) : TimeProvider
    {
        private readonly DateTimeOffset _ahora =
            new(fecha.Year, fecha.Month, fecha.Day, 12, 0, 0, TimeSpan.Zero);

        public override DateTimeOffset GetUtcNow() => _ahora;

        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
    }
}
