namespace GestionAcademica.Domain.Entities;

/// <summary>Mapea la tabla `correlatividades`.</summary>
public sealed class Correlatividad
{
    public int IdCorrelatividad { get; set; }
    public int IdMateria { get; set; }
    public int IdMateriaRequisito { get; set; }

    public Materia Materia { get; set; } = null!;
    public Materia MateriaRequisito { get; set; } = null!;
}
