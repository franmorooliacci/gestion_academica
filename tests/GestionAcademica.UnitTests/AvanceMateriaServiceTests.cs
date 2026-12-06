using GestionAcademica.Domain.Entities;
using GestionAcademica.Domain.Services;
using GestionAcademica.Shared.Contracts.Enums;
using Xunit;

namespace GestionAcademica.UnitTests;

public sealed class AvanceMateriaServiceTests
{
    private const int Materia = 10;
    private const int Requisito = 20;

    private static Correlatividad RequisitoDe(TipoRequisito tipo) => new()
    {
        IdMateria = Materia,
        IdMateriaRequisito = Requisito,
        TipoRequisito = tipo,
    };

    private static (EstadoMateria Estado, IReadOnlyList<Correlatividad> Pendientes) Clasificar(
        IReadOnlySet<int> aprobadas,
        IReadOnlySet<int> regularizadas,
        IReadOnlySet<int> enCurso,
        IReadOnlyCollection<Correlatividad> requisitos)
        => AvanceMateriaService.Clasificar(Materia, aprobadas, regularizadas, enCurso, requisitos);

    private static HashSet<int> Set(params int[] ids) => [.. ids];
    private static HashSet<int> Vacio() => [];

    [Fact]
    public void La_materia_aprobada_prevalece_sobre_regularizada_y_en_curso()
    {
        var (estado, pendientes) = Clasificar(
            Set(Materia), Set(Materia), Set(Materia), [RequisitoDe(TipoRequisito.Aprobada)]);

        Assert.Equal(EstadoMateria.Aprobada, estado);
        Assert.Empty(pendientes);
    }

    [Fact]
    public void La_materia_regularizada_se_marca_regularizada()
    {
        var (estado, pendientes) = Clasificar(
            Vacio(), Set(Materia), Vacio(), [RequisitoDe(TipoRequisito.Aprobada)]);

        Assert.Equal(EstadoMateria.Regular, estado);
        Assert.Empty(pendientes);
    }

    [Fact]
    public void La_materia_cursandose_sin_regularizar_se_marca_en_curso()
    {
        var (estado, pendientes) = Clasificar(
            Vacio(), Vacio(), Set(Materia), [RequisitoDe(TipoRequisito.Aprobada)]);

        Assert.Equal(EstadoMateria.Cursando, estado);
        Assert.Empty(pendientes);
    }

    [Fact]
    public void Sin_correlatividades_pendientes_la_materia_esta_disponible()
    {
        var (estado, pendientes) = Clasificar(Vacio(), Vacio(), Vacio(), []);

        Assert.Equal(EstadoMateria.Habilitada, estado);
        Assert.Empty(pendientes);
    }

    [Fact]
    public void Un_requisito_no_cumplido_bloquea_la_materia()
    {
        var (estado, pendientes) = Clasificar(
            Vacio(), Vacio(), Vacio(), [RequisitoDe(TipoRequisito.Aprobada)]);

        Assert.Equal(EstadoMateria.NoHabilitada, estado);
        var requisito = Assert.Single(pendientes);
        Assert.Equal(Requisito, requisito.IdMateriaRequisito);
    }

    [Fact]
    public void Un_requisito_regularizada_se_satisface_con_la_materia_aprobada()
    {
        var (estado, pendientes) = Clasificar(
            Set(Requisito), Vacio(), Vacio(), [RequisitoDe(TipoRequisito.Regularizada)]);

        Assert.Equal(EstadoMateria.Habilitada, estado);
        Assert.Empty(pendientes);
    }

    [Fact]
    public void Un_requisito_aprobada_no_se_satisface_con_la_materia_solo_regularizada()
    {
        var (estado, pendientes) = Clasificar(
            Vacio(), Set(Requisito), Vacio(), [RequisitoDe(TipoRequisito.Aprobada)]);

        Assert.Equal(EstadoMateria.NoHabilitada, estado);
        Assert.Single(pendientes);
    }
}
