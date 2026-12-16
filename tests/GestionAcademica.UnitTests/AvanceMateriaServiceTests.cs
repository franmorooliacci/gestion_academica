using GestionAcademica.Domain.Entities;
using GestionAcademica.Domain.Services;
using GestionAcademica.Shared.Contracts.Enums;
using Xunit;

namespace GestionAcademica.UnitTests;

public sealed class AvanceMateriaServiceTests
{
    private const int Materia = 10;
    private const int Requisito = 20;

    private static Correlatividad RequisitoDe() => new()
    {
        IdMateria = Materia,
        IdMateriaRequisito = Requisito,
    };

    private static (EstadoMateria Estado, IReadOnlyList<Correlatividad> Pendientes) Clasificar(
        IReadOnlySet<int> aprobadas,
        IReadOnlySet<int> regularizadas,
        IReadOnlySet<int> enCurso,
        IReadOnlyCollection<Correlatividad> requisitos,
        IReadOnlySet<int>? libres = null)
        => AvanceMateriaService.Clasificar(
            Materia, aprobadas, regularizadas, enCurso, libres ?? Vacio(), requisitos);

    private static HashSet<int> Set(params int[] ids) => [.. ids];
    private static HashSet<int> Vacio() => [];

    [Fact]
    public void La_materia_aprobada_prevalece_sobre_regularizada_y_en_curso()
    {
        var (estado, pendientes) = Clasificar(
            Set(Materia), Set(Materia), Set(Materia), [RequisitoDe()]);

        Assert.Equal(EstadoMateria.Aprobada, estado);
        Assert.Empty(pendientes);
    }

    [Fact]
    public void La_materia_regularizada_se_marca_regular()
    {
        var (estado, pendientes) = Clasificar(
            Vacio(), Set(Materia), Vacio(), [RequisitoDe()]);

        Assert.Equal(EstadoMateria.Regular, estado);
        Assert.Empty(pendientes);
    }

    [Fact]
    public void La_materia_cursandose_sin_regularizar_se_marca_en_curso()
    {
        var (estado, pendientes) = Clasificar(
            Vacio(), Vacio(), Set(Materia), [RequisitoDe()]);

        Assert.Equal(EstadoMateria.Cursando, estado);
        Assert.Empty(pendientes);
    }

    [Fact]
    public void La_materia_cursada_como_libre_se_marca_libre()
    {
        var (estado, pendientes) = Clasificar(
            Vacio(), Vacio(), Vacio(), [RequisitoDe()], Set(Materia));

        Assert.Equal(EstadoMateria.Libre, estado);
        Assert.Empty(pendientes);
    }

    [Fact]
    public void La_cursada_en_curso_prevalece_sobre_una_libre_anterior()
    {
        var (estado, pendientes) = Clasificar(
            Vacio(), Vacio(), Set(Materia), [RequisitoDe()], Set(Materia));

        Assert.Equal(EstadoMateria.Cursando, estado);
        Assert.Empty(pendientes);
    }

    [Fact]
    public void La_materia_regular_prevalece_sobre_una_libre()
    {
        var (estado, pendientes) = Clasificar(
            Vacio(), Set(Materia), Vacio(), [RequisitoDe()], Set(Materia));

        Assert.Equal(EstadoMateria.Regular, estado);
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
    public void Un_requisito_no_aprobado_bloquea_la_materia()
    {
        var (estado, pendientes) = Clasificar(
            Vacio(), Vacio(), Vacio(), [RequisitoDe()]);

        Assert.Equal(EstadoMateria.NoHabilitada, estado);
        var requisito = Assert.Single(pendientes);
        Assert.Equal(Requisito, requisito.IdMateriaRequisito);
    }

    [Fact]
    public void Un_requisito_aprobado_habilita_la_materia()
    {
        var (estado, pendientes) = Clasificar(
            Set(Requisito), Vacio(), Vacio(), [RequisitoDe()]);

        Assert.Equal(EstadoMateria.Habilitada, estado);
        Assert.Empty(pendientes);
    }

    [Fact]
    public void Un_requisito_solo_regularizado_no_habilita_la_materia()
    {
        var (estado, pendientes) = Clasificar(
            Vacio(), Set(Requisito), Vacio(), [RequisitoDe()]);

        Assert.Equal(EstadoMateria.NoHabilitada, estado);
        Assert.Single(pendientes);
    }
}
