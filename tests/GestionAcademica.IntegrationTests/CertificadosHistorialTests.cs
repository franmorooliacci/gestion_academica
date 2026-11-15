using GestionAcademica.Application.Common;
using GestionAcademica.Application.Interfaces;
using GestionAcademica.Application.Models;
using GestionAcademica.Application.UseCases.Certificados;
using GestionAcademica.Domain.Entities;
using GestionAcademica.Infrastructure.Persistence;
using GestionAcademica.Shared.Contracts.Constants;
using GestionAcademica.Shared.Contracts.DTOs;
using GestionAcademica.Shared.Contracts.Enums;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace GestionAcademica.IntegrationTests;

/// <summary>
/// Verifica que el historial de certificados no dependa del borrado lógico: una materia
/// (y su comisión) desactivadas siguen mostrando la regularización ya obtenida por el alumno.
/// </summary>
[Collection(MySqlCollection.Name)]
public sealed class CertificadosHistorialTests
{
    private readonly MySqlDatabaseFixture _fixture;

    public CertificadosHistorialTests(MySqlDatabaseFixture fixture) => _fixture = fixture;

    [Fact]
    public async Task El_analitico_muestra_regular_una_materia_inactiva_ya_regularizada()
    {
        await using var db = _fixture.CreateContext();
        var sufijo = Guid.NewGuid().ToString("N")[..8];

        var persona = new Persona
        {
            Nombre = "Historial",
            Apellido = "Certificados",
            Dni = $"H{sufijo}",
            Sexo = Sexo.PrefieroNoDecir,
            FechaNacimiento = new DateOnly(2000, 1, 1),
            Email = $"h{sufijo}@test.local",
            Username = $"h{sufijo}",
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
            Estado = EstadoInscripcionCarrera.Activa,
        };
        db.InscripcionesCarrera.Add(inscripcion);

        var materia = new Materia
        {
            IdCarrera = _fixture.IdCarrera,
            Codigo = $"H{sufijo[..5]}",
            Nombre = "Materia regularizada y luego inactiva",
            AnioEnCarrera = 2,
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
            Codigo = $"H{sufijo[..6]}",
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
            Condicion = CondicionCursada.Regular,
            FechaInscripcion = DateTime.UtcNow,
        });
        await db.SaveChangesAsync();

        materia.Activa = false;
        comision.Activo = false;
        await db.SaveChangesAsync();

        var pdf = new CapturingPdfGenerator();
        var handler = new GenerarCertificadoCommandHandler(
            db, pdf, new NullFileStorage(), new TestCertificadoSettings());

        await handler.Handle(
            new GenerarCertificadoCommand(
                new GenerarCertificadoRequest(
                    inscripcion.IdInscripcionCarrera, TipoCertificado.Analitico),
                new Solicitante(persona.IdPersona, AppRoles.Alumno)),
            CancellationToken.None);

        Assert.NotNull(pdf.Modelo);
        var fila = Assert.Single(pdf.Modelo!.Materias, m => m.Codigo == materia.Codigo);
        Assert.Equal(EstadoMateriaCertificado.Regular, fila.Estado);
    }

    // ---------- Stubs ----------

    private sealed class CapturingPdfGenerator : ICertificadoPdfGenerator
    {
        public CertificadoPdfModel? Modelo { get; private set; }

        public byte[] Generar(CertificadoPdfModel model)
        {
            Modelo = model;
            return [1, 2, 3];
        }
    }

    private sealed class NullFileStorage : ICertificadoFileStorage
    {
        public Task<string> GuardarAsync(string nombreArchivo, byte[] contenido, CancellationToken ct = default)
            => Task.FromResult(nombreArchivo);

        public Task<byte[]?> LeerAsync(string rutaRelativa, CancellationToken ct = default)
            => Task.FromResult<byte[]?>(null);

        public Task EliminarAsync(string rutaRelativa, CancellationToken ct = default)
            => Task.CompletedTask;
    }

    private sealed class TestCertificadoSettings : ICertificadoSettings
    {
        public string UrlPublicaBase => "http://localhost:5125";
    }
}
