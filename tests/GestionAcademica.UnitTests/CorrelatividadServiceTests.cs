using GestionAcademica.Domain.Entities;
using GestionAcademica.Domain.Services;
using Xunit;

namespace GestionAcademica.UnitTests;

public sealed class CorrelatividadServiceTests
{
    private static Correlatividad Requisito(int idMateria, int idRequisito)
        => new()
        {
            IdMateria = idMateria,
            IdMateriaRequisito = idRequisito,
        };

    [Fact]
    public void Requisito_aprobado_se_cumple()
    {
        var requisitos = new[] { Requisito(10, 1) };

        var incumplidas = CorrelatividadService.RequisitosIncumplidos(
            requisitos, new HashSet<int> { 1 });

        Assert.Empty(incumplidas);
    }

    [Fact]
    public void Requisito_no_aprobado_no_se_cumple()
    {
        var requisitos = new[] { Requisito(10, 1) };

        var incumplidas = CorrelatividadService.RequisitosIncumplidos(
            requisitos, new HashSet<int>());

        Assert.Single(incumplidas);
        Assert.Equal(1, incumplidas[0].IdMateriaRequisito);
    }

    [Fact]
    public void Devuelve_solo_los_requisitos_no_aprobados_en_orden()
    {
        var requisitos = new[]
        {
            Requisito(10, 1), // aprobada
            Requisito(10, 2), // aprobada
            Requisito(10, 3), // pendiente
            Requisito(10, 4), // pendiente
        };

        var incumplidas = CorrelatividadService.RequisitosIncumplidos(
            requisitos, new HashSet<int> { 1, 2 });

        Assert.Equal(new[] { 3, 4 }, incumplidas.Select(c => c.IdMateriaRequisito));
    }

    [Fact]
    public void Sin_requisitos_devuelve_lista_vacia()
    {
        var incumplidas = CorrelatividadService.RequisitosIncumplidos(
            Array.Empty<Correlatividad>(), new HashSet<int>());

        Assert.Empty(incumplidas);
    }
}
