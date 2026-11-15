using System.Net.Http;
using System.Net.Http.Json;
using GestionAcademica.Shared.Contracts.DTOs;

namespace GestionAcademica.Desktop.Services;

public interface IInscripcionesCarreraApi
{
    Task<IReadOnlyList<InscripcionCarreraDto>> GetAllAsync(
        int? idPersona,
        int? idCarrera,
        CancellationToken ct);

    Task<InscripcionCarreraDto> CreateAsync(
        CrearInscripcionCarreraRequest request,
        CancellationToken ct);

    Task<InscripcionCarreraDto> UpdateEstadoAsync(
        int id,
        ActualizarEstadoInscripcionCarreraRequest request,
        CancellationToken ct);
}

public sealed class InscripcionesCarreraApi(HttpClient http) : IInscripcionesCarreraApi
{
    public async Task<IReadOnlyList<InscripcionCarreraDto>> GetAllAsync(
        int? idPersona,
        int? idCarrera,
        CancellationToken ct)
    {
        var query = ApiHttp.Query(
            ("idPersona", idPersona),
            ("idCarrera", idCarrera));

        using var response = await http.GetAsync($"api/inscripciones-carrera{query}", ct);
        await ApiHttp.EnsureSuccessAsync(response, ct);

        return await ApiHttp.ReadAsync<List<InscripcionCarreraDto>>(response, ct);
    }

    public async Task<InscripcionCarreraDto> CreateAsync(
        CrearInscripcionCarreraRequest request,
        CancellationToken ct)
    {
        using var response = await http.PostAsJsonAsync(
            "api/inscripciones-carrera", request, ApiJson.Options, ct);
        await ApiHttp.EnsureSuccessAsync(response, ct);

        return await ApiHttp.ReadAsync<InscripcionCarreraDto>(response, ct);
    }

    public async Task<InscripcionCarreraDto> UpdateEstadoAsync(
        int id,
        ActualizarEstadoInscripcionCarreraRequest request,
        CancellationToken ct)
    {
        using var response = await http.PatchAsJsonAsync(
            $"api/inscripciones-carrera/{id}/estado", request, ApiJson.Options, ct);
        await ApiHttp.EnsureSuccessAsync(response, ct);

        return await ApiHttp.ReadAsync<InscripcionCarreraDto>(response, ct);
    }
}
