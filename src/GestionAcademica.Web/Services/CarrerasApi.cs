using GestionAcademica.Shared.Contracts.DTOs;

namespace GestionAcademica.Web.Services;

public interface ICarrerasApi
{
    Task<List<CarreraDto>> GetAllAsync(CancellationToken ct);
}

public sealed class CarrerasApi(HttpClient http) : ICarrerasApi
{
    public async Task<List<CarreraDto>> GetAllAsync(CancellationToken ct)
    {
        using var response = await http.GetAsync("api/carreras", ct);
        await ApiHttp.EnsureSuccessAsync(response, ct);
        return await ApiHttp.ReadAsync<List<CarreraDto>>(response, ct);
    }
}
