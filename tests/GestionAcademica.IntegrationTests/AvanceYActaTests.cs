using GestionAcademica.Application.Common;
using GestionAcademica.Application.Interfaces;
using GestionAcademica.Application.Models;
using GestionAcademica.Application.UseCases.GestionAcademica;
using GestionAcademica.Domain.Entities;
using GestionAcademica.Domain.Exceptions;
using GestionAcademica.Infrastructure.Persistence;
using GestionAcademica.Shared.Contracts.Constants;
using GestionAcademica.Shared.Contracts.Enums;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace GestionAcademica.IntegrationTests;

/// <summary>
/// Avance de la carrera (estado + correlatividades, incluidas materias inactivas con historial)
/// y generación del acta de examen en PDF con control de titularidad del docente.
/// </summary>
[Collection(MySqlCollection.Name)]
public sealed class AvanceYActaTests
{
    private readonly MySqlDatabaseFixture _fixture;

    public AvanceYActaTests(MySqlDatabaseFixture fixture) => _fixture = fixture;

    [Fact]
    public async Task El_avance_clasifica_correlatividades_por_alumno()
    {
        await using var db = _fixture.CreateContext();
        var sufijo = NuevoSufijo();

        var materiaA = await NuevaMateriaAsync(db, $"A{sufijo[..5]}", "Materia A");
        var materiaB = await NuevaMateriaAsync(db, $"B{sufijo[..5]}", "Materia B");

        db.Correlatividades.Add(new Correlatividad
        {
            IdMateria = materiaB.IdMateria,
            IdMateriaRequisito = materiaA.IdMateria,
        });

        var comisionA = new Comision
        {
            IdMateria = materiaA.IdMateria,
            IdPeriodo = _fixture.IdPeriodo,
            Codigo = $"C{sufijo[..5]}",
            Turno = Turno.Maniana,
            ModalidadDictado = ModalidadDictado.Presencial,
            Activo = true,
        };
        db.Comisiones.Add(comisionA);
        await db.SaveChangesAsync();

        var conCursada = await NuevaInscripcionConPersonaAsync(db, $"{sufijo}1");
        var conFinal = await NuevaInscripcionConPersonaAsync(db, $"{sufijo}2");
        var sinCursada = await NuevaInscripcionConPersonaAsync(db, $"{sufijo}3");

        db.InscripcionesComision.Add(new InscripcionComision
        {
            IdInscripcionCarrera = conCursada.IdInscripcionCarrera,
            IdComision = comisionA.IdComision,
            Estado = EstadoInscripcionComision.Inscripto,
            Condicion = CondicionCursada.Regular,
            FechaInscripcion = DateTime.UtcNow,
        });
        await db.SaveChangesAsync();

        // La correlatividad solo se cumple con final aprobado.
        var examenA = new Examen
        {
            IdMateria = materiaA.IdMateria,
            IdPeriodo = _fixture.IdPeriodo,
            Fecha = DateTime.UtcNow,
            Aula = "A1",
        };
        db.Examenes.Add(examenA);
        await db.SaveChangesAsync();

        db.InscripcionesExamen.Add(new InscripcionExamen
        {
            IdInscripcionCarrera = conFinal.IdInscripcionCarrera,
            IdExamen = examenA.IdExamen,
            Estado = EstadoInscripcionExamen.Presente,
            Nota = 8m,
            FechaInscripcion = DateTime.UtcNow,
        });
        await db.SaveChangesAsync();

        var handler = new GetMiAvanceQueryHandler(db);

        var avanceCon = await handler.Handle(
            new GetMiAvanceQuery(new Solicitante(conCursada.IdPersona, AppRoles.Alumno)),
            CancellationToken.None);
        var avanceFinal = await handler.Handle(
            new GetMiAvanceQuery(new Solicitante(conFinal.IdPersona, AppRoles.Alumno)),
            CancellationToken.None);
        var avanceSin = await handler.Handle(
            new GetMiAvanceQuery(new Solicitante(sinCursada.IdPersona, AppRoles.Alumno)),
            CancellationToken.None);

        var materiaACon = avanceCon.SelectMany(a => a.Materias).Single(m => m.IdMateria == materiaA.IdMateria);
        var materiaBCon = avanceCon.SelectMany(a => a.Materias).Single(m => m.IdMateria == materiaB.IdMateria);
        var materiaBFinal = avanceFinal.SelectMany(a => a.Materias).Single(m => m.IdMateria == materiaB.IdMateria);
        var materiaBSin = avanceSin.SelectMany(a => a.Materias).Single(m => m.IdMateria == materiaB.IdMateria);

        // Regular sin final: no alcanza para habilitar la correlativa.
        Assert.Equal(EstadoMateria.Regular, materiaACon.Estado);
        Assert.Equal(EstadoMateria.NoHabilitada, materiaBCon.Estado);

        // Final aprobado: habilita la correlativa.
        Assert.Equal(EstadoMateria.Habilitada, materiaBFinal.Estado);

        // Sin historial: bloqueada.
        Assert.Equal(EstadoMateria.NoHabilitada, materiaBSin.Estado);

        Assert.Contains(materiaBSin.Correlatividades,
            r => r.IdMateriaRequisito == materiaA.IdMateria && !r.Cumple);
        Assert.Contains(materiaBFinal.Correlatividades,
            r => r.IdMateriaRequisito == materiaA.IdMateria && r.Cumple);
    }

    [Fact]
    public async Task El_avance_distingue_cursando_libre_y_en_espera()
    {
        await using var db = _fixture.CreateContext();
        var sufijo = NuevoSufijo();

        var materia = await NuevaMateriaAsync(db, $"L{sufijo[..5]}", "Materia estado cursada");

        var comision = new Comision
        {
            IdMateria = materia.IdMateria,
            IdPeriodo = _fixture.IdPeriodo,
            Codigo = $"L{sufijo[..5]}",
            Turno = Turno.Maniana,
            ModalidadDictado = ModalidadDictado.Presencial,
            Activo = true,
        };
        db.Comisiones.Add(comision);
        await db.SaveChangesAsync();

        var cursando = await NuevaInscripcionConPersonaAsync(db, $"{sufijo}1");
        var libre = await NuevaInscripcionConPersonaAsync(db, $"{sufijo}2");
        var enEspera = await NuevaInscripcionConPersonaAsync(db, $"{sufijo}3");

        db.InscripcionesComision.AddRange(
            new InscripcionComision
            {
                IdInscripcionCarrera = cursando.IdInscripcionCarrera,
                IdComision = comision.IdComision,
                Estado = EstadoInscripcionComision.Inscripto,
                Condicion = null,
                FechaInscripcion = DateTime.UtcNow,
            },
            new InscripcionComision
            {
                IdInscripcionCarrera = libre.IdInscripcionCarrera,
                IdComision = comision.IdComision,
                Estado = EstadoInscripcionComision.Inscripto,
                Condicion = CondicionCursada.Libre,
                FechaInscripcion = DateTime.UtcNow,
            },
            new InscripcionComision
            {
                IdInscripcionCarrera = enEspera.IdInscripcionCarrera,
                IdComision = comision.IdComision,
                Estado = EstadoInscripcionComision.EnEspera,
                Condicion = null,
                FechaInscripcion = DateTime.UtcNow,
            });
        await db.SaveChangesAsync();

        var handler = new GetMiAvanceQueryHandler(db);

        async Task<EstadoMateria> EstadoMateriaDeAsync(InscripcionCarrera ic)
        {
            var avance = await handler.Handle(
                new GetMiAvanceQuery(new Solicitante(ic.IdPersona, AppRoles.Alumno)),
                CancellationToken.None);
            return avance.SelectMany(a => a.Materias)
                .Single(m => m.IdMateria == materia.IdMateria)
                .Estado;
        }

        // Inscripto sin condición: cursando.
        Assert.Equal(EstadoMateria.Cursando, await EstadoMateriaDeAsync(cursando));
        // Inscripto con condición libre: libre.
        Assert.Equal(EstadoMateria.Libre, await EstadoMateriaDeAsync(libre));
        // En lista de espera todavía no cursa: queda habilitada según correlativas.
        Assert.Equal(EstadoMateria.Habilitada, await EstadoMateriaDeAsync(enEspera));
    }

    [Fact]
    public async Task El_avance_incluye_materias_inactivas_con_historial()
    {
        await using var db = _fixture.CreateContext();
        var sufijo = NuevoSufijo();

        var materia = await NuevaMateriaAsync(db, $"D{sufijo[..5]}", "Materia desactivada");

        var comision = new Comision
        {
            IdMateria = materia.IdMateria,
            IdPeriodo = _fixture.IdPeriodo,
            Codigo = $"D{sufijo[..5]}",
            Turno = Turno.Noche,
            ModalidadDictado = ModalidadDictado.Presencial,
            Activo = true,
        };
        db.Comisiones.Add(comision);
        await db.SaveChangesAsync();

        var conHistorial = await NuevaInscripcionConPersonaAsync(db, $"{sufijo}1");
        var sinHistorial = await NuevaInscripcionConPersonaAsync(db, $"{sufijo}2");

        db.InscripcionesComision.Add(new InscripcionComision
        {
            IdInscripcionCarrera = conHistorial.IdInscripcionCarrera,
            IdComision = comision.IdComision,
            Estado = EstadoInscripcionComision.Inscripto,
            Condicion = CondicionCursada.Regular,
            FechaInscripcion = DateTime.UtcNow,
        });
        await db.SaveChangesAsync();

        materia.Activa = false;
        await db.SaveChangesAsync();

        var handler = new GetMiAvanceQueryHandler(db);

        var avanceCon = await handler.Handle(
            new GetMiAvanceQuery(new Solicitante(conHistorial.IdPersona, AppRoles.Alumno)),
            CancellationToken.None);
        var avanceSin = await handler.Handle(
            new GetMiAvanceQuery(new Solicitante(sinHistorial.IdPersona, AppRoles.Alumno)),
            CancellationToken.None);

        var filaCon = avanceCon.SelectMany(a => a.Materias).Single(m => m.IdMateria == materia.IdMateria);
        Assert.False(filaCon.Activa);
        Assert.Equal(EstadoMateria.Regular, filaCon.Estado);

        Assert.DoesNotContain(
            avanceSin.SelectMany(a => a.Materias),
            m => m.IdMateria == materia.IdMateria);
    }

    [Fact]
    public void El_generador_de_acta_produce_un_pdf_valido()
    {
        QuestPDF.Settings.License = QuestPDF.Infrastructure.LicenseType.Community;
        var generador = new GestionAcademica.Infrastructure.FileStorage.ActaExamenPdfGenerator();
        var modelo = new ActaExamenPdfModel(
            "TST101", "Materia de prueba", "Carrera de prueba",
            new DateTime(2030, 6, 1, 9, 0, 0, DateTimeKind.Unspecified),
            "A1", 2030, TipoPeriodo.Anual,
            new[] { "Pérez, Juan" }, DateTime.UtcNow,
            new[]
            {
                new ActaExamenAlumnoPdf(
                    "Alumno, Uno", "12345678", EstadoInscripcionExamen.Presente, 8m),
            });

        var bytes = generador.Generar(modelo);

        Assert.NotEmpty(bytes);
        Assert.Equal("%PDF", System.Text.Encoding.ASCII.GetString(bytes, 0, 4));
    }

    [Fact]
    public async Task El_acta_pdf_solo_se_genera_para_el_profesor_asignado()
    {
        await using var db = _fixture.CreateContext();
        var sufijo = NuevoSufijo();

        var docente = await NuevaPersonaAsync(db, $"{sufijo}d");
        var otroDocente = await NuevaPersonaAsync(db, $"{sufijo}x");
        var inscripcion = await NuevaInscripcionConPersonaAsync(db, $"{sufijo}a");
        var alumno = await db.Personas.AsNoTracking()
            .FirstAsync(p => p.IdPersona == inscripcion.IdPersona);

        db.AsignacionesDocentes.Add(new AsignacionDocente
        {
            IdMateria = _fixture.IdMateria,
            IdPersona = docente.IdPersona,
            Cargo = CargoDocente.ProfesorTitular,
            FechaDesde = DateOnly.FromDateTime(DateTime.Today.AddDays(-1)),
            Activo = true,
        });

        var examen = new Examen
        {
            IdMateria = _fixture.IdMateria,
            IdPeriodo = _fixture.IdPeriodo,
            Fecha = new DateTime(2030, 6, 1, 9, 0, 0, DateTimeKind.Unspecified),
            Aula = "A1",
        };
        db.Examenes.Add(examen);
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

        var pdf = new FakeActaPdf();
        var handler = new DescargarActaExamenPdfQueryHandler(db, pdf);

        var archivo = await handler.Handle(
            new DescargarActaExamenPdfQuery(
                examen.IdExamen, new Solicitante(docente.IdPersona, AppRoles.Profesor)),
            CancellationToken.None);

        Assert.Equal("application/pdf", archivo.ContentType);
        Assert.NotEmpty(archivo.Contenido);
        Assert.NotNull(pdf.Ultimo);
        var fila = Assert.Single(pdf.Ultimo!.Alumnos);
        Assert.Equal(alumno.Dni, fila.Dni);
        Assert.Equal(8m, fila.Nota);

        await Assert.ThrowsAsync<AccesoDenegadoException>(() => handler.Handle(
            new DescargarActaExamenPdfQuery(
                examen.IdExamen, new Solicitante(otroDocente.IdPersona, AppRoles.Profesor)),
            CancellationToken.None));
    }

    // ---------- Helpers ----------

    private static string NuevoSufijo() => Guid.NewGuid().ToString("N")[..8];

    private async Task<Materia> NuevaMateriaAsync(
        GestionAcademicaDbContext db, string codigo, string nombre)
    {
        var materia = new Materia
        {
            IdCarrera = _fixture.IdCarrera,
            Codigo = codigo,
            Nombre = nombre,
            AnioEnCarrera = 2,
            Cuatrimestre = Cuatrimestre.PrimerCuatrimestre,
            RegimenCursada = RegimenCursada.Cuatrimestral,
            CargaHorariaTotal = 64,
            Activa = true,
        };
        db.Materias.Add(materia);
        await db.SaveChangesAsync();
        return materia;
    }

    private async Task<InscripcionCarrera> NuevaInscripcionConPersonaAsync(
        GestionAcademicaDbContext db, string sufijo)
    {
        var persona = await NuevaPersonaAsync(db, sufijo);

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

    private static async Task<Persona> NuevaPersonaAsync(
        GestionAcademicaDbContext db, string sufijo)
    {
        var persona = new Persona
        {
            Nombre = "Avance",
            Apellido = "Integración",
            Dni = $"V{sufijo}",
            Sexo = Sexo.PrefieroNoDecir,
            FechaNacimiento = new DateOnly(2000, 1, 1),
            Email = $"v{sufijo}@test.local",
            Username = $"v{sufijo}",
            PasswordHash = "not-used",
            Activo = true,
            FechaRegistro = DateTime.UtcNow,
        };
        db.Personas.Add(persona);
        await db.SaveChangesAsync();
        return persona;
    }

    private sealed class FakeActaPdf : IActaExamenPdfGenerator
    {
        public ActaExamenPdfModel? Ultimo { get; private set; }

        public byte[] Generar(ActaExamenPdfModel model)
        {
            Ultimo = model;
            return [1, 2, 3, 4];
        }
    }
}
