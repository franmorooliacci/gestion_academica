using GestionAcademica.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace GestionAcademica.UnitTests;

/// <summary>
/// Contrato del modelo de EF contra <c>database/schema.sql</c>. No abre conexión: solo construye
/// el modelo con un servidor ficticio.
/// </summary>
/// <remarks>
/// La convención de EF no reconoce las FK con prefijo <c>Id&lt;Entidad&gt;</c> de este schema
/// (crearía propiedades shadow y duplicaría columnas) y la BD aplica <c>RESTRICT</c> en todas
/// las relaciones porque el schema no declara <c>ON DELETE</c>. Estas pruebas fijan ambos
/// invariantes para que un cambio de mapeo no los rompa en silencio.
/// </remarks>
public sealed class EfModelTests
{
    private static GestionAcademicaDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<GestionAcademicaDbContext>()
            .UseMySql(
                "Server=localhost;Database=gestion_academica_test;Uid=root;Pwd=1234",
                new MySqlServerVersion(new Version(8, 0, 0)))
            .Options;

        return new GestionAcademicaDbContext(options);
    }

    [Fact]
    public void Todas_las_relaciones_usan_Restrict_como_la_base_de_datos()
    {
        using var db = CreateContext();

        var conBorradoAutomatico = db.Model.GetEntityTypes()
            .SelectMany(entityType => entityType.GetForeignKeys())
            .Where(fk => fk.DeleteBehavior != DeleteBehavior.Restrict)
            .Select(fk =>
                $"{fk.DeclaringEntityType.ClrType.Name} -> {fk.PrincipalEntityType.ClrType.Name} ({fk.DeleteBehavior})")
            .ToList();

        Assert.True(
            conBorradoAutomatico.Count == 0,
            "El schema aplica RESTRICT en todas las FK; estas relaciones no lo reflejan: "
            + string.Join(", ", conBorradoAutomatico));
    }

    [Fact]
    public void Las_fks_se_mapean_a_propiedades_reales_y_no_a_shadow_properties()
    {
        using var db = CreateContext();

        var conShadow = db.Model.GetEntityTypes()
            .SelectMany(entityType => entityType.GetForeignKeys())
            .SelectMany(fk => fk.Properties)
            .Where(property => property.IsShadowProperty())
            .Select(property => $"{property.DeclaringType.ClrType.Name}.{property.Name}")
            .ToList();

        Assert.True(
            conShadow.Count == 0,
            "Cada relación debe declarar HasForeignKey explícito (la convención no reconoce Id<Entidad>); "
            + "propiedades shadow detectadas: " + string.Join(", ", conShadow));
    }
}
