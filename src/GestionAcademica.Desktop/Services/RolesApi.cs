using System.Net.Http;
using GestionAcademica.Shared.Contracts.DTOs;

namespace GestionAcademica.Desktop.Services;

public interface IRolesApi
{
    Task<IReadOnlyList<RolDto>> GetAllAsync(CancellationToken ct);
}

public sealed class RolesApi(HttpClient http) : IRolesApi
{
    public async Task<IReadOnlyList<RolDto>> GetAllAsync(CancellationToken ct)
    {
        using var response = await http.GetAsync("api/roles", ct);
        await ApiHttp.EnsureSuccessAsync(response, ct);

        return await ApiHttp.ReadAsync<List<RolDto>>(response, ct);
    }
}
