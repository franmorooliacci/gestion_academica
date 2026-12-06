using GestionAcademica.Domain.Entities;
using GestionAcademica.Domain.Services;
using GestionAcademica.Shared.Contracts.Enums;
using Xunit;

namespace GestionAcademica.UnitTests;

public sealed class EstadoAcademicoServiceTests
{
    private static bool Aprobada(decimal? nota) => EstadoAcademicoService.FinalAprobado.Compile()(
        new InscripcionExamen { Nota = nota });

    private static InscripcionComision Cursada(
        EstadoInscripcionComision estado, CondicionCursada? condicion)
        => new() { Estado = estado, Condicion = condicion };

    [Fact]
    public void La_nota_minima_aprobatoria_es_6()
    {
        Assert.Equal(6m, EstadoAcademicoService.NotaAprobatoria);
    }

    [Fact]
    public void Final_con_la_nota_minima_esta_aprobado()
    {
        Assert.True(Aprobada(EstadoAcademicoService.NotaAprobatoria));
    }

    [Fact]
    public void Final_con_nota_mayor_a_la_minima_esta_aprobado()
    {
        Assert.True(Aprobada(10m));
    }

    [Fact]
    public void Final_con_nota_insuficiente_no_esta_aprobado()
    {
        Assert.False(Aprobada(EstadoAcademicoService.NotaAprobatoria - 0.01m));
    }

    [Fact]
    public void Final_sin_nota_no_esta_aprobado()
    {
        Assert.False(Aprobada(null));
    }

    [Theory]
    [InlineData(EstadoInscripcionComision.Inscripto, CondicionCursada.Regular, true)]
    [InlineData(EstadoInscripcionComision.Inscripto, CondicionCursada.Libre, false)]
    [InlineData(EstadoInscripcionComision.Inscripto, null, false)]
    [InlineData(EstadoInscripcionComision.EnEspera, CondicionCursada.Regular, false)]
    [InlineData(EstadoInscripcionComision.Baja, CondicionCursada.Regular, false)]
    public void Solo_inscripto_y_regular_cuenta_como_regularizada(
        EstadoInscripcionComision estado, CondicionCursada? condicion, bool esperado)
    {
        var cursada = Cursada(estado, condicion);

        Assert.Equal(esperado, EstadoAcademicoService.EstaRegularizada(cursada));
    }

    [Fact]
    public void La_expresion_de_regularizada_coincide_con_el_metodo_en_memoria()
    {
        var predicado = EstadoAcademicoService.Regularizada.Compile();
        var casos = new[]
        {
            Cursada(EstadoInscripcionComision.Inscripto, CondicionCursada.Regular),
            Cursada(EstadoInscripcionComision.Inscripto, CondicionCursada.Libre),
            Cursada(EstadoInscripcionComision.EnEspera, null),
            Cursada(EstadoInscripcionComision.Baja, CondicionCursada.Regular),
        };

        Assert.All(casos, c =>
            Assert.Equal(predicado(c), EstadoAcademicoService.EstaRegularizada(c)));
    }
}
