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
        var request = new ActualizarPersonaRequest(
            "Ana", "Pérez", "30111222", Sexo.Femenino,
            new DateOnly(1990, 5, 1), null, null,
            "ana@test.local", "aperez", IdsRoles: null, Activo: null);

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
