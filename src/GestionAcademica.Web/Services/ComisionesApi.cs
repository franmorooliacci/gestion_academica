using GestionAcademica.Shared.Contracts.DTOs;

namespace GestionAcademica.Web.Services;

public interface IComisionesApi
{
    Task<List<ComisionDto>> GetAllAsync(int? idMateria, int? idPeriodo, CancellationToken ct);
}

public sealed class ComisionesApi(HttpClient http) : IComisionesApi
{
    public async Task<List<ComisionDto>> GetAllAsync(
        int? idMateria, int? idPeriodo, CancellationToken ct)
    {
        using var response = await http.GetAsync(
            $"api/comisiones{ApiHttp.Query(("idMateria", idMateria), ("idPeriodo", idPeriodo))}", ct);
        await ApiHttp.EnsureSuccessAsync(response, ct);
        return await ApiHttp.ReadAsync<List<ComisionDto>>(response, ct);
    }
}
