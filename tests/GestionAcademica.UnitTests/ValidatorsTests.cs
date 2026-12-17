using GestionAcademica.Application.Common;
using GestionAcademica.Application.UseCases.Auth;
using GestionAcademica.Application.UseCases.GestionAcademica;
using GestionAcademica.Application.Validators;
using GestionAcademica.Shared.Contracts.Constants;
using GestionAcademica.Shared.Contracts.DTOs;
using GestionAcademica.Shared.Contracts.Enums;
using Xunit;

namespace GestionAcademica.UnitTests;

public sealed class ValidatorsTests
{
    private static ActualizarAsignacionDocenteRequest Asignacion(DateOnly desde, DateOnly? hasta)
        => new(1, 1, null, CargoDocente.ProfesorTitular, desde, hasta, Activo: true);

    [Fact]
    public void Asignacion_docente_valida_acepta_un_rango_de_fechas_correcto()
    {
        var comando = new UpdateAsignacionDocenteCommand(
            1, Asignacion(new DateOnly(2026, 1, 1), new DateOnly(2026, 6, 30)));

        Assert.True(new UpdateAsignacionDocenteCommandValidator().Validate(comando).IsValid);
    }

    [Fact]
    public void Asignacion_docente_con_fecha_hasta_anterior_a_desde_es_invalida()
    {
        var comando = new UpdateAsignacionDocenteCommand(
            1, Asignacion(new DateOnly(2026, 6, 30), new DateOnly(2026, 1, 1)));

        Assert.False(new UpdateAsignacionDocenteCommandValidator().Validate(comando).IsValid);
    }

    [Fact]
    public void Asignacion_docente_sin_fecha_hasta_es_valida()
    {
        var comando = new UpdateAsignacionDocenteCommand(
            1, Asignacion(new DateOnly(2026, 1, 1), null));

        Assert.True(new UpdateAsignacionDocenteCommandValidator().Validate(comando).IsValid);
    }

    [Fact]
    public void Asignacion_docente_exige_materia_y_persona()
    {
        var comando = new UpdateAsignacionDocenteCommand(
            1, new ActualizarAsignacionDocenteRequest(
                0, 0, null, CargoDocente.AyudanteSegunda, new DateOnly(2026, 1, 1), null, Activo: true));

        Assert.False(new UpdateAsignacionDocenteCommandValidator().Validate(comando).IsValid);
    }

    [Theory]
    [InlineData(1, 1, true)]
    [InlineData(0, 1, false)]
    [InlineData(1, 0, false)]
    public void Inscripcion_a_carrera_exige_persona_y_carrera(int idPersona, int idCarrera, bool valido)
    {
        var comando = new CreateInscripcionCarreraCommand(
            new CrearInscripcionCarreraRequest(idPersona, idCarrera));

        Assert.Equal(valido, new CreateInscripcionCarreraCommandValidator().Validate(comando).IsValid);
    }

    [Theory]
    [InlineData(1999, false)]
    [InlineData(2000, true)]
    [InlineData(2026, true)]
    [InlineData(2100, true)]
    [InlineData(2101, false)]
    public void Reinscripcion_acota_el_anio_al_rango_valido(short anio, bool valido)
    {
        var comando = new ReinscribirCommand(
            1, new ReinscribirRequest(anio), new Solicitante(1, AppRoles.Alumno));

        Assert.Equal(valido, new ReinscribirCommandValidator().Validate(comando).IsValid);
    }

    [Fact]
    public void Estado_de_inscripcion_fuera_del_enum_es_invalido()
    {
        var comando = new UpdateEstadoInscripcionCarreraCommand(
            1, new ActualizarEstadoInscripcionCarreraRequest((EstadoInscripcionCarrera)99));

        Assert.False(new UpdateEstadoInscripcionCarreraCommandValidator().Validate(comando).IsValid);
    }

    [Fact]
    public void Estado_de_inscripcion_valido_es_aceptado()
    {
        var comando = new UpdateEstadoInscripcionCarreraCommand(
            1, new ActualizarEstadoInscripcionCarreraRequest(EstadoInscripcionCarrera.Graduado));

        Assert.True(new UpdateEstadoInscripcionCarreraCommandValidator().Validate(comando).IsValid);
    }

    [Fact]
    public void Refresh_token_exige_identidad_y_cliente_valido()
    {
        var valido = new RefreshTokenCommand(1, AppRoles.Alumno, ClientApp.Web);
        var sinIdentidad = new RefreshTokenCommand(0, AppRoles.Alumno, ClientApp.Web);
        var clienteInvalido = new RefreshTokenCommand(1, AppRoles.Alumno, (ClientApp)99);

        var validator = new RefreshTokenCommandValidator();

        Assert.True(validator.Validate(valido).IsValid);
        Assert.False(validator.Validate(sinIdentidad).IsValid);
        Assert.False(validator.Validate(clienteInvalido).IsValid);
    }

    [Fact]
    public void Mi_perfil_valida_los_datos_personales_y_la_identidad()
    {
        var request = new ActualizarPerfilRequest(
            "Ana", "Pérez", "30111222", Sexo.Femenino,
            new DateOnly(1990, 5, 1), "1145678901", "Av. Siempre Viva 742",
            "ana@test.local");

        var validator = new UpdateMiPersonaCommandValidator();

        Assert.True(validator.Validate(
            new UpdateMiPersonaCommand(new Solicitante(1, AppRoles.Alumno), request)).IsValid);
        Assert.False(validator.Validate(
            new UpdateMiPersonaCommand(new Solicitante(0, AppRoles.Alumno), request)).IsValid);
        Assert.False(validator.Validate(
            new UpdateMiPersonaCommand(
                new Solicitante(1, AppRoles.Alumno),
                request with { Email = "no-es-un-email" })).IsValid);
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData("1145678901", null)]
    [InlineData(null, "Av. Siempre Viva 742")]
    public void Los_datos_personales_exigen_telefono_y_domicilio(string? telefono, string? domicilio)
    {
        var request = new ActualizarPerfilRequest(
            "Ana", "Pérez", "30111222", Sexo.Femenino,
            new DateOnly(1990, 5, 1), telefono, domicilio, "ana@test.local");

        var validator = new UpdateMiPersonaCommandValidator();

        Assert.False(validator.Validate(
            new UpdateMiPersonaCommand(new Solicitante(1, AppRoles.Alumno), request)).IsValid);
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData("1145678901", null)]
    [InlineData(null, "Av. Siempre Viva 742")]
    public void El_alta_administrativa_exige_telefono_y_domicilio(string? telefono, string? domicilio)
    {
        var request = new CrearPersonaRequest(
            "Ana", "Pérez", "30111222", Sexo.Femenino,
            new DateOnly(1990, 5, 1), telefono, domicilio,
            "ana@test.local", "aperez", "Clave1234", null);

        Assert.False(new CreatePersonaCommandValidator()
            .Validate(new CreatePersonaCommand(request)).IsValid);
    }

    [Fact]
    public void La_edicion_administrativa_valida_formato_de_dni_telefono_y_email()
    {
        var valido = new ActualizarPersonaRequest(
            "Ana", "Pérez", "30111222", Sexo.Femenino,
            new DateOnly(1990, 5, 1), "1145678901", "Av. Siempre Viva 742",
            "ana@test.local", "aperez", null);

        var validator = new UpdatePersonaCommandValidator();

        Assert.True(validator.Validate(new UpdatePersonaCommand(1, valido)).IsValid);
        Assert.True(validator.Validate(
            new UpdatePersonaCommand(1, valido with { Dni = "30.111.222" })).IsValid);
        Assert.True(validator.Validate(
            new UpdatePersonaCommand(1, valido with { Dni = " 30 111 222 " })).IsValid);
        Assert.False(validator.Validate(
            new UpdatePersonaCommand(1, valido with { Dni = "00000000" })).IsValid);
        Assert.False(validator.Validate(
            new UpdatePersonaCommand(1, valido with { Dni = "123456789" })).IsValid);
        Assert.False(validator.Validate(
            new UpdatePersonaCommand(1, valido with { Dni = "30-111-222" })).IsValid);
        Assert.False(validator.Validate(
            new UpdatePersonaCommand(1, valido with { Telefono = "11-ABC" })).IsValid);
        Assert.False(validator.Validate(
            new UpdatePersonaCommand(1, valido with { Email = "ana@sin-dominio" })).IsValid);
    }

    [Theory]
    [InlineData("123", "1145678901", "ana@test.local")]
    [InlineData("30111222", "telefono", "ana@test.local")]
    [InlineData("30111222", "114567890", "ana@test.local")]
    [InlineData("30111222", "0114567890", "ana@test.local")]
    [InlineData("30111222", "11 4567890", "ana@test.local")]
    [InlineData("30111222", "11456789012", "ana@test.local")]
    [InlineData("30111222", " 1145678901", "ana@test.local")]
    [InlineData("30111222", "+5411456789", "ana@test.local")]
    [InlineData("30111222", "1145678901", "ana-sin-arroba")]
    public void Los_datos_personales_validan_dni_telefono_y_email(
        string dni, string telefono, string email)
    {
        var request = new ActualizarPerfilRequest(
            "Ana", "Pérez", dni, Sexo.Femenino,
            new DateOnly(1990, 5, 1), telefono, "Av. Siempre Viva 742", email);

        var validator = new UpdateMiPersonaCommandValidator();

        Assert.False(validator.Validate(
            new UpdateMiPersonaCommand(new Solicitante(1, AppRoles.Alumno), request)).IsValid);
    }

    [Fact]
    public void Switch_role_exige_un_rol_no_vacio()
    {
        var validator = new SwitchRoleCommandValidator();

        Assert.True(validator.Validate(
            new SwitchRoleCommand(1, AppRoles.Profesor, ClientApp.Web)).IsValid);
        Assert.False(validator.Validate(
            new SwitchRoleCommand(1, " ", ClientApp.Web)).IsValid);
    }
}
