using GestionAcademica.Shared.Contracts.Validation;
using Xunit;

namespace GestionAcademica.UnitTests;

public sealed class PersonaValidationTests
{
    [Theory]
    [InlineData("1234567")]
    [InlineData("12345678")]
    [InlineData("01234567")]
    [InlineData("0000001")]
    [InlineData("12.345.678")]
    [InlineData(" 12 345 678 ")]
    [InlineData("1.234.567")]
    public void Dni_valido_acepta_siete_u_ocho_numeros_y_normaliza_separadores(string valor)
    {
        Assert.True(PersonaValidation.EsDniValido(valor));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   . . ")]
    [InlineData("0000000")]
    [InlineData("00000000")]
    [InlineData("00.000.000")]
    [InlineData("000.000.000")]
    [InlineData("123456")]
    [InlineData("123456789")]
    [InlineData("12-345678")]
    [InlineData("12a45678")]
    public void Dni_invalido_rechaza_vacio_longitud_ceros_y_caracteres_no_permitidos(string? valor)
    {
        Assert.False(PersonaValidation.EsDniValido(valor));
    }

    [Theory]
    [InlineData(" 12.345.678 ", "12345678")]
    [InlineData("12 345 678", "12345678")]
    [InlineData("1.234.567", "1234567")]
    [InlineData("12-345.678", "12-345678")]
    public void Normalizar_dni_quita_espacios_y_puntos(string entrada, string esperado)
    {
        Assert.Equal(esperado, PersonaValidation.NormalizarDni(entrada));
    }
}
