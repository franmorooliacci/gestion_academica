using System.Net.Http.Json;
using GestionAcademica.Shared.Contracts.DTOs;

namespace GestionAcademica.Web.Services;

public interface ICuentaApi
{
    Task<PersonaDto> GetPersonaAsync(CancellationToken ct);
    Task<PersonaDto> UpdatePersonaAsync(ActualizarPersonaRequest request, CancellationToken ct);
    Task<EstadoAcademicoDto> GetEstadoAcademicoAsync(CancellationToken ct);
    Task<IReadOnlyList<AvanceCarreraDto>> GetAvanceAsync(CancellationToken ct);
    Task CambiarContrasenaAsync(CambiarContrasenaRequest request, CancellationToken ct);
}

public sealed class CuentaApi(HttpClient http) : ICuentaApi
{
    public async Task<PersonaDto> GetPersonaAsync(CancellationToken ct)
    {
        using var response = await http.GetAsync("api/cuenta/persona", ct);
        await ApiHttp.EnsureSuccessAsync(response, ct);
        return await ApiHttp.ReadAsync<PersonaDto>(response, ct);
    }

    public async Task<PersonaDto> UpdatePersonaAsync(
        ActualizarPersonaRequest request, CancellationToken ct)
    {
        using var response = await http.PutAsJsonAsync(
            "api/cuenta/persona", request, ApiJson.Options, ct);
        await ApiHttp.EnsureSuccessAsync(response, ct);
        return await ApiHttp.ReadAsync<PersonaDto>(response, ct);
    }

    public async Task<EstadoAcademicoDto> GetEstadoAcademicoAsync(CancellationToken ct)
    {
        using var response = await http.GetAsync("api/cuenta/estado-academico", ct);
        await ApiHttp.EnsureSuccessAsync(response, ct);
        return await ApiHttp.ReadAsync<EstadoAcademicoDto>(response, ct);
    }

    public async Task<IReadOnlyList<AvanceCarreraDto>> GetAvanceAsync(CancellationToken ct)
    {
        using var response = await http.GetAsync("api/cuenta/avance", ct);
        await ApiHttp.EnsureSuccessAsync(response, ct);
        return await ApiHttp.ReadAsync<List<AvanceCarreraDto>>(response, ct);
    }

    public async Task CambiarContrasenaAsync(
        CambiarContrasenaRequest request, CancellationToken ct)
    {
        using var response = await http.PostAsJsonAsync(
            "api/auth/change-password", request, ApiJson.Options, ct);
        await ApiHttp.EnsureSuccessAsync(response, ct);
    }
}
