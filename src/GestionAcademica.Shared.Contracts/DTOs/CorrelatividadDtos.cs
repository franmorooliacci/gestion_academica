namespace GestionAcademica.Shared.Contracts.DTOs;

public sealed record CorrelatividadDto(
    int Id,
    int IdMateria,
    int IdMateriaRequisito,
    string MateriaRequisitoNombre);

public sealed record CrearCorrelatividadRequest(int IdMateriaRequisito);
