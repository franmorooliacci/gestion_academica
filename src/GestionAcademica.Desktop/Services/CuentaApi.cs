using System.Net.Http;
using System.Net.Http.Json;
using GestionAcademica.Shared.Contracts.DTOs;

namespace GestionAcademica.Desktop.Services;

/// <summary>Operaciones de la propia cuenta del usuario autenticado.</summary>
public interface ICuentaApi
{
    Task CambiarContrasenaAsync(CambiarContrasenaRequest request, CancellationToken ct);
}

public sealed class CuentaApi(HttpClient http) : ICuentaApi
{
    public async Task CambiarContrasenaAsync(CambiarContrasenaRequest request, CancellationToken ct)
    {
        using var response = await http.PostAsJsonAsync(
            "api/auth/change-password", request, ApiJson.Options, ct);
        await ApiHttp.EnsureSuccessAsync(response, ct);
    }
}
