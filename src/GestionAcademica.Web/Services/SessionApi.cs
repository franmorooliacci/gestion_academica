using System.Net.Http.Json;
using GestionAcademica.Shared.Contracts.DTOs;

namespace GestionAcademica.Web.Services;

/// <summary>
/// Operaciones autenticadas sobre la sesión actual (cambio de rol activo).
/// Va con los handlers de autenticación, a diferencia de <see cref="IAuthApi"/>,
/// que solo hace login/refresh anónimos.
/// </summary>
public interface ISessionApi
{
    Task<LoginResponse> SwitchRoleAsync(SwitchRoleRequest request, CancellationToken ct);
}

public sealed class SessionApi(HttpClient http) : ISessionApi
{
    public async Task<LoginResponse> SwitchRoleAsync(
        SwitchRoleRequest request, CancellationToken ct)
    {
        using var response = await http.PostAsJsonAsync(
            "api/auth/switch-role", request, ApiJson.Options, ct);
        await ApiHttp.EnsureSuccessAsync(response, ct);
        return await ApiHttp.ReadAsync<LoginResponse>(response, ct);
    }
}
