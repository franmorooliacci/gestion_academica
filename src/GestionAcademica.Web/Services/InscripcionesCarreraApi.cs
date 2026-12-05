using System.Net.Http.Json;
using GestionAcademica.Shared.Contracts.DTOs;

namespace GestionAcademica.Web.Services;

public interface IInscripcionesCarreraApi
{
    Task<List<InscripcionCarreraDto>> GetAllAsync(
        int? idPersona, int? idCarrera, CancellationToken ct);
    Task<InscripcionCarreraDto> ReinscribirAsync(
        int idInscripcionCarrera, ReinscribirRequest request, CancellationToken ct);
}

public sealed class InscripcionesCarreraApi(HttpClient http) : IInscripcionesCarreraApi
{
    public async Task<List<InscripcionCarreraDto>> GetAllAsync(
        int? idPersona, int? idCarrera, CancellationToken ct)
    {
        using var response = await http.GetAsync(
            $"api/inscripciones-carrera{ApiHttp.Query(("idPersona", idPersona), ("idCarrera", idCarrera))}",
            ct);
        await ApiHttp.EnsureSuccessAsync(response, ct);
        return await ApiHttp.ReadAsync<List<InscripcionCarreraDto>>(response, ct);
    }

    public async Task<InscripcionCarreraDto> ReinscribirAsync(
        int idInscripcionCarrera, ReinscribirRequest request, CancellationToken ct)
    {
        using var response = await http.PostAsJsonAsync(
            $"api/inscripciones-carrera/{idInscripcionCarrera}/reinscribir",
            request,
            ApiJson.Options,
            ct);
        await ApiHttp.EnsureSuccessAsync(response, ct);
        return await ApiHttp.ReadAsync<InscripcionCarreraDto>(response, ct);
    }
}
