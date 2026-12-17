using GestionAcademica.Application.UseCases.GestionAcademica;
using GestionAcademica.Domain.Entities;
using GestionAcademica.Domain.Exceptions;
using GestionAcademica.Infrastructure.Security;
using GestionAcademica.Shared.Contracts.DTOs;
using GestionAcademica.Shared.Contracts.Enums;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace GestionAcademica.IntegrationTests;

[Collection(MySqlCollection.Name)]
public sealed class DniReglasTests
{
    private readonly MySqlDatabaseFixture _fixture;

    public DniReglasTests(MySqlDatabaseFixture fixture) => _fixture = fixture;

    [Fact]
    public async Task Alta_normaliza_dni_y_rechaza_duplicado_con_otro_formato()
    {
        await using var db = _fixture.CreateContext();
        var sufijo = Guid.NewGuid().ToString("N")[..8];
        var numero = (BitConverter.ToUInt32(Guid.NewGuid().ToByteArray(), 0) % 90_000_000 + 10_000_000).ToString();
        var conPuntos = $"{numero[..2]}.{numero[2..5]}.{numero[5..]}";
        var conEspacios = $"{numero[..2]} {numero[2..5]} {numero[5..]}";
        var handler = new CreatePersonaCommandHandler(db, new PasswordHasher());

        var persona = await handler.Handle(
            new CreatePersonaCommand(new CrearPersonaRequest(
                "Ana",
                "Prueba",
                conPuntos,
                Sexo.Femenino,
                new DateOnly(1990, 5, 1),
                "1145678901",
                "Av. Siempre Viva 742",
                $"dni{sufijo}@test.local",
                $"dni{sufijo}",
                "Clave1234",
                null)),
            CancellationToken.None);

        Assert.Equal(numero, persona.Dni);
        var guardada = await db.Personas.AsNoTracking()
            .FirstAsync(p => p.IdPersona == persona.Id);
        Assert.Equal(numero, guardada.Dni);

        await Assert.ThrowsAsync<ReglaDeNegocioException>(() => handler.Handle(
            new CreatePersonaCommand(new CrearPersonaRequest(
                "Otra",
                "Persona",
                conEspacios,
                Sexo.Masculino,
                new DateOnly(1991, 6, 2),
                "1145678902",
                "Otra calle 123",
                $"otro{sufijo}@test.local",
                $"otro{sufijo}",
                "Clave1234",
                null)),
            CancellationToken.None));
    }

    [Fact]
    public async Task Alta_rechaza_un_dni_ya_registrado_historicamente_con_puntos()
    {
        await using var db = _fixture.CreateContext();
        var sufijo = Guid.NewGuid().ToString("N")[..8];
        var numero = (BitConverter.ToUInt32(Guid.NewGuid().ToByteArray(), 0) % 90_000_000 + 10_000_000).ToString();
        var conPuntos = $"{numero[..2]}.{numero[2..5]}.{numero[5..]}";

        db.Personas.Add(new Persona
        {
            Nombre = "Histórica",
            Apellido = "Prueba",
            Dni = conPuntos,
            Sexo = Sexo.PrefieroNoDecir,
            FechaNacimiento = new DateOnly(1980, 1, 1),
            Telefono = "1145678903",
            Domicilio = "Calle histórica 123",
            Email = $"historica{sufijo}@test.local",
            Username = $"historica{sufijo}",
            PasswordHash = "hash",
            Activo = true,
            FechaRegistro = DateTime.UtcNow,
        });
        await db.SaveChangesAsync();

        var handler = new CreatePersonaCommandHandler(db, new PasswordHasher());
        var conEspacios = $"{numero[..2]} {numero[2..5]} {numero[5..]}";

        await Assert.ThrowsAsync<ReglaDeNegocioException>(() => handler.Handle(
            new CreatePersonaCommand(new CrearPersonaRequest(
                "Nueva",
                "Persona",
                conEspacios,
                Sexo.Masculino,
                new DateOnly(1991, 6, 2),
                "1145678904",
                "Otra calle 456",
                $"nueva{sufijo}@test.local",
                $"nueva{sufijo}",
                "Clave1234",
                null)),
            CancellationToken.None));
    }
}
