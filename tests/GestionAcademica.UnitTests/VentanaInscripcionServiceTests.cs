using GestionAcademica.Domain.Services;
using Xunit;

namespace GestionAcademica.UnitTests;

/// <summary>
/// Verifica la regla temporal: solo se puede operar antes del inicio de la cursada
/// o del día del examen; el mismo día ya queda fuera del plazo.
/// </summary>
public sealed class VentanaInscripcionServiceTests
{
    private static readonly DateOnly Hoy = new(2026, 3, 10);

    [Theory]
    [InlineData(1, true)]
    [InlineData(0, false)]
    [InlineData(-1, false)]
    public void Cursada_permite_solo_antes_del_inicio(int dias, bool esperado)
    {
        var inicio = Hoy.AddDays(dias);

        Assert.Equal(esperado, VentanaInscripcionService.EstaAntesDelInicio(inicio, Hoy));
    }

    [Theory]
    [InlineData(1, true)]
    [InlineData(0, false)]
    [InlineData(-1, false)]
    public void Examen_permite_solo_antes_del_dia(int dias, bool esperado)
    {
        var fecha = Hoy.AddDays(dias).ToDateTime(new TimeOnly(21, 0));

        Assert.Equal(esperado, VentanaInscripcionService.EstaAntesDelInicio(fecha, Hoy));
    }

    [Fact]
    public void Examen_del_mismo_dia_a_ultima_hora_sigue_bloqueado()
    {
        var fecha = Hoy.ToDateTime(new TimeOnly(23, 59));

        Assert.False(VentanaInscripcionService.EstaAntesDelInicio(fecha, Hoy));
    }
}
