using System.Net.Http.Json;
using GestionAcademica.Shared.Contracts.DTOs;

namespace GestionAcademica.Web.Services;

public interface IAuthApi
{
    Task<LoginResponse> LoginAsync(LoginRequest request, CancellationToken ct);
    Task<LoginResponse> RefreshAsync(RefreshTokenRequest request, CancellationToken ct);
}

public sealed class AuthApi(HttpClient http) : IAuthApi
{
    public async Task<LoginResponse> LoginAsync(LoginRequest request, CancellationToken ct)
    {
        using var response = await http.PostAsJsonAsync("api/auth/login", request, ApiJson.Options, ct);
        if (!response.IsSuccessStatusCode)
            throw await ApiException.FromResponseAsync(response, ct);

        return await ApiHttp.ReadAsync<LoginResponse>(response, ct);
    }

    public async Task<LoginResponse> RefreshAsync(RefreshTokenRequest request, CancellationToken ct)
    {
        using var response = await http.PostAsJsonAsync("api/auth/refresh", request, ApiJson.Options, ct);
        if (!response.IsSuccessStatusCode)
            throw await ApiException.FromResponseAsync(response, ct);

        return await ApiHttp.ReadAsync<LoginResponse>(response, ct);
    }
}
