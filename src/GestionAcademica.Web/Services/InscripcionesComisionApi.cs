using System.Net.Http.Json;
using GestionAcademica.Shared.Contracts.DTOs;

namespace GestionAcademica.Web.Services;

public interface IInscripcionesComisionApi
{
    Task<List<InscripcionComisionDto>> GetAllAsync(
        int? idComision, int? idInscripcionCarrera, CancellationToken ct);
    Task<InscripcionComisionDto> CreateAsync(
        CrearInscripcionComisionRequest request, CancellationToken ct);
    Task<InscripcionComisionDto> DarDeBajaAsync(int id, CancellationToken ct);
    Task<InscripcionComisionDto> UpdateCondicionAsync(
        int id, ActualizarCondicionRequest request, CancellationToken ct);
    Task<IReadOnlyList<InscripcionComisionDto>> UpdateCondicionesAsync(
        ActualizarCondicionesRequest request, CancellationToken ct);
}

public sealed class InscripcionesComisionApi(HttpClient http) : IInscripcionesComisionApi
{
    public async Task<List<InscripcionComisionDto>> GetAllAsync(
        int? idComision, int? idInscripcionCarrera, CancellationToken ct)
    {
        using var response = await http.GetAsync(
            $"api/inscripciones-comision{ApiHttp.Query(("idComision", idComision), ("idInscripcionCarrera", idInscripcionCarrera))}",
            ct);
        await ApiHttp.EnsureSuccessAsync(response, ct);
        return await ApiHttp.ReadAsync<List<InscripcionComisionDto>>(response, ct);
    }

    public async Task<InscripcionComisionDto> CreateAsync(
        CrearInscripcionComisionRequest request, CancellationToken ct)
    {
        using var response = await http.PostAsJsonAsync(
            "api/inscripciones-comision", request, ApiJson.Options, ct);
        await ApiHttp.EnsureSuccessAsync(response, ct);
        return await ApiHttp.ReadAsync<InscripcionComisionDto>(response, ct);
    }

    public async Task<InscripcionComisionDto> DarDeBajaAsync(int id, CancellationToken ct)
    {
        using var response = await http.PostAsync($"api/inscripciones-comision/{id}/baja", null, ct);
        await ApiHttp.EnsureSuccessAsync(response, ct);
        return await ApiHttp.ReadAsync<InscripcionComisionDto>(response, ct);
    }

    public async Task<InscripcionComisionDto> UpdateCondicionAsync(
        int id, ActualizarCondicionRequest request, CancellationToken ct)
    {
        using var response = await http.PatchAsJsonAsync(
            $"api/inscripciones-comision/{id}/condicion", request, ApiJson.Options, ct);
        await ApiHttp.EnsureSuccessAsync(response, ct);
        return await ApiHttp.ReadAsync<InscripcionComisionDto>(response, ct);
    }

    public async Task<IReadOnlyList<InscripcionComisionDto>> UpdateCondicionesAsync(
        ActualizarCondicionesRequest request, CancellationToken ct)
    {
        using var response = await http.PatchAsJsonAsync(
            "api/inscripciones-comision/condiciones", request, ApiJson.Options, ct);
        await ApiHttp.EnsureSuccessAsync(response, ct);
        return await ApiHttp.ReadAsync<List<InscripcionComisionDto>>(response, ct);
    }
}
