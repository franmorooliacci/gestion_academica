using System.Net.Http.Json;
using GestionAcademica.Shared.Contracts.DTOs;

namespace GestionAcademica.Web.Services;

public interface IExamenesApi
{
    Task<List<ExamenDto>> GetAllAsync(int? idMateria, int? idPeriodo, CancellationToken ct);
    Task<List<InscripcionExamenDto>> GetMisInscripcionesAsync(CancellationToken ct);
    Task<List<InscripcionExamenDto>> GetInscripcionesAsync(int idExamen, CancellationToken ct);
    Task<InscripcionExamenDto> InscribirAsync(
        int idExamen, CrearInscripcionExamenRequest request, CancellationToken ct);
    Task DarDeBajaAsync(int idExamen, int idInscripcion, CancellationToken ct);
    Task<List<InscripcionExamenDto>> CerrarActaAsync(
        int idExamen, CerrarActaExamenRequest request, CancellationToken ct);
    Task<ArchivoDescarga> DescargarActaPdfAsync(int idExamen, CancellationToken ct);
}

public sealed class ExamenesApi(HttpClient http) : IExamenesApi
{
    public async Task<List<ExamenDto>> GetAllAsync(
        int? idMateria, int? idPeriodo, CancellationToken ct)
    {
        using var response = await http.GetAsync(
            $"api/examenes{ApiHttp.Query(("idMateria", idMateria), ("idPeriodo", idPeriodo))}", ct);
        await ApiHttp.EnsureSuccessAsync(response, ct);
        return await ApiHttp.ReadAsync<List<ExamenDto>>(response, ct);
    }

    public async Task<List<InscripcionExamenDto>> GetMisInscripcionesAsync(CancellationToken ct)
    {
        using var response = await http.GetAsync("api/examenes/mis-inscripciones", ct);
        await ApiHttp.EnsureSuccessAsync(response, ct);
        return await ApiHttp.ReadAsync<List<InscripcionExamenDto>>(response, ct);
    }

    public async Task<List<InscripcionExamenDto>> GetInscripcionesAsync(
        int idExamen, CancellationToken ct)
    {
        using var response = await http.GetAsync($"api/examenes/{idExamen}/inscripciones", ct);
        await ApiHttp.EnsureSuccessAsync(response, ct);
        return await ApiHttp.ReadAsync<List<InscripcionExamenDto>>(response, ct);
    }

    public async Task<InscripcionExamenDto> InscribirAsync(
        int idExamen, CrearInscripcionExamenRequest request, CancellationToken ct)
    {
        using var response = await http.PostAsJsonAsync(
            $"api/examenes/{idExamen}/inscripciones", request, ApiJson.Options, ct);
        await ApiHttp.EnsureSuccessAsync(response, ct);
        return await ApiHttp.ReadAsync<InscripcionExamenDto>(response, ct);
    }

    public async Task DarDeBajaAsync(int idExamen, int idInscripcion, CancellationToken ct)
    {
        using var response = await http.DeleteAsync(
            $"api/examenes/{idExamen}/inscripciones/{idInscripcion}", ct);
        await ApiHttp.EnsureSuccessAsync(response, ct);
    }

    public async Task<List<InscripcionExamenDto>> CerrarActaAsync(
        int idExamen, CerrarActaExamenRequest request, CancellationToken ct)
    {
        using var response = await http.PatchAsJsonAsync(
            $"api/examenes/{idExamen}/acta", request, ApiJson.Options, ct);
        await ApiHttp.EnsureSuccessAsync(response, ct);
        return await ApiHttp.ReadAsync<List<InscripcionExamenDto>>(response, ct);
    }

    public async Task<ArchivoDescarga> DescargarActaPdfAsync(int idExamen, CancellationToken ct)
    {
        using var response = await http.GetAsync($"api/examenes/{idExamen}/acta/pdf", ct);
        await ApiHttp.EnsureSuccessAsync(response, ct);

        var contenido = await response.Content.ReadAsByteArrayAsync(ct);
        var nombre = response.Content.Headers.ContentDisposition?.FileNameStar
                     ?? response.Content.Headers.ContentDisposition?.FileName?.Trim('"')
                     ?? $"acta-{idExamen}.pdf";
        var tipo = response.Content.Headers.ContentType?.MediaType ?? "application/pdf";

        return new ArchivoDescarga(contenido, nombre, tipo);
    }
}
