using GestionAcademica.Shared.Contracts.DTOs;

namespace GestionAcademica.Web.Services;

public interface IPeriodosApi
{
    Task<List<PeriodoDto>> GetAllAsync(CancellationToken ct);
}

public sealed class PeriodosApi(HttpClient http) : IPeriodosApi
{
    public async Task<List<PeriodoDto>> GetAllAsync(CancellationToken ct)
    {
        using var response = await http.GetAsync("api/periodos", ct);
        await ApiHttp.EnsureSuccessAsync(response, ct);
        return await ApiHttp.ReadAsync<List<PeriodoDto>>(response, ct);
    }
}
