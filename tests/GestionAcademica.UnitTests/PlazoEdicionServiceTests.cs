using GestionAcademica.Domain.Services;
using Xunit;

namespace GestionAcademica.UnitTests;

public sealed class PlazoEdicionServiceTests
{
    [Fact]
    public void El_plazo_de_cursada_incluye_el_dia_de_cierre()
    {
        var cierre = new DateOnly(2026, 6, 30);

        Assert.True(PlazoEdicionService.PlazoVigente(new DateOnly(2026, 6, 30), cierre));
        Assert.False(PlazoEdicionService.PlazoVigente(new DateOnly(2026, 7, 1), cierre));
    }

    [Fact]
    public void El_acta_de_examen_se_puede_editar_hasta_el_dia_del_examen()
    {
        var examen = new DateTime(2026, 6, 30, 18, 30, 0);

        Assert.True(PlazoEdicionService.ActaEditable(new DateOnly(2026, 6, 30), examen));
        Assert.False(PlazoEdicionService.ActaEditable(new DateOnly(2026, 7, 1), examen));
    }
}
