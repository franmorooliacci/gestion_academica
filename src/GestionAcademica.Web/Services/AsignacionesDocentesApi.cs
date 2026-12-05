using GestionAcademica.Shared.Contracts.DTOs;

namespace GestionAcademica.Web.Services;

public interface IAsignacionesDocentesApi
{
    Task<List<AsignacionDocenteDto>> GetAllAsync(
        int? idMateria, int? idPersona, CancellationToken ct);
}

public sealed class AsignacionesDocentesApi(HttpClient http) : IAsignacionesDocentesApi
{
    public async Task<List<AsignacionDocenteDto>> GetAllAsync(
        int? idMateria, int? idPersona, CancellationToken ct)
    {
        using var response = await http.GetAsync(
            $"api/asignaciones-docentes{ApiHttp.Query(("idMateria", idMateria), ("idPersona", idPersona))}",
            ct);
        await ApiHttp.EnsureSuccessAsync(response, ct);
        return await ApiHttp.ReadAsync<List<AsignacionDocenteDto>>(response, ct);
    }
}
