using GestionAcademica.Shared.Contracts.DTOs;

namespace GestionAcademica.Web.Services;

public interface IMateriasApi
{
    Task<List<MateriaDto>> GetAllAsync(int? idCarrera, CancellationToken ct);
}

public sealed class MateriasApi(HttpClient http) : IMateriasApi
{
    public async Task<List<MateriaDto>> GetAllAsync(int? idCarrera, CancellationToken ct)
    {
        using var response = await http.GetAsync(
            $"api/materias{ApiHttp.Query(("idCarrera", idCarrera))}", ct);
        await ApiHttp.EnsureSuccessAsync(response, ct);
        return await ApiHttp.ReadAsync<List<MateriaDto>>(response, ct);
    }
}
