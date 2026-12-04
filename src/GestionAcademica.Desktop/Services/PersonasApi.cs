using System.Net.Http;
using System.Net.Http.Json;
using GestionAcademica.Shared.Contracts.DTOs;

namespace GestionAcademica.Desktop.Services;

public interface IPersonasApi
{
    Task<IReadOnlyList<PersonaDto>> GetAllAsync(string? search, CancellationToken ct);

    Task<PersonaDto> GetByIdAsync(int id, CancellationToken ct);

    Task<PersonaPerfilDto> GetPerfilAsync(int id, CancellationToken ct);

    Task<PersonaDto> CreateAsync(CrearPersonaRequest request, CancellationToken ct);

    Task<PersonaDto> UpdateAsync(int id, ActualizarPersonaRequest request, CancellationToken ct);

    Task DeleteAsync(int id, CancellationToken ct);
}

public sealed class PersonasApi(HttpClient http) : IPersonasApi
{
    public async Task<IReadOnlyList<PersonaDto>> GetAllAsync(string? search, CancellationToken ct)
    {
        var url = string.IsNullOrWhiteSpace(search)
            ? "api/personas"
            : $"api/personas?search={Uri.EscapeDataString(search)}";

        using var response = await http.GetAsync(url, ct);
        await ApiHttp.EnsureSuccessAsync(response, ct);

        return await ApiHttp.ReadAsync<List<PersonaDto>>(response, ct);
    }

    public async Task<PersonaDto> GetByIdAsync(int id, CancellationToken ct)
    {
        using var response = await http.GetAsync($"api/personas/{id}", ct);
        await ApiHttp.EnsureSuccessAsync(response, ct);

        return await ApiHttp.ReadAsync<PersonaDto>(response, ct);
    }

    public async Task<PersonaPerfilDto> GetPerfilAsync(int id, CancellationToken ct)
    {
        using var response = await http.GetAsync($"api/personas/{id}/perfil", ct);
        await ApiHttp.EnsureSuccessAsync(response, ct);

        return await ApiHttp.ReadAsync<PersonaPerfilDto>(response, ct);
    }

    public async Task<PersonaDto> CreateAsync(CrearPersonaRequest request, CancellationToken ct)
    {
        using var response = await http.PostAsJsonAsync("api/personas", request, ApiJson.Options, ct);
        await ApiHttp.EnsureSuccessAsync(response, ct);

        return await ApiHttp.ReadAsync<PersonaDto>(response, ct);
    }

    public async Task<PersonaDto> UpdateAsync(int id, ActualizarPersonaRequest request, CancellationToken ct)
    {
        using var response = await http.PutAsJsonAsync($"api/personas/{id}", request, ApiJson.Options, ct);
        await ApiHttp.EnsureSuccessAsync(response, ct);

        return await ApiHttp.ReadAsync<PersonaDto>(response, ct);
    }

    public async Task DeleteAsync(int id, CancellationToken ct)
    {
        using var response = await http.DeleteAsync($"api/personas/{id}", ct);
        await ApiHttp.EnsureSuccessAsync(response, ct);
    }
}
