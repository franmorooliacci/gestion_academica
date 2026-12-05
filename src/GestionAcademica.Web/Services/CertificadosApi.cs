using System.Net.Http.Json;
using GestionAcademica.Shared.Contracts.DTOs;

namespace GestionAcademica.Web.Services;

public sealed record CertificadoArchivoDescarga(
    byte[] Contenido,
    string NombreArchivo,
    string ContentType);

public interface ICertificadosApi
{
    Task<List<CertificadoDto>> GetAllAsync(int? idInscripcionCarrera, CancellationToken ct);
    Task<CertificadoDto> GenerarAsync(GenerarCertificadoRequest request, CancellationToken ct);
    Task<CertificadoArchivoDescarga> DescargarAsync(int id, CancellationToken ct);
}

public sealed class CertificadosApi(HttpClient http) : ICertificadosApi
{
    public async Task<List<CertificadoDto>> GetAllAsync(
        int? idInscripcionCarrera, CancellationToken ct)
    {
        using var response = await http.GetAsync(
            $"api/certificados{ApiHttp.Query(("idInscripcionCarrera", idInscripcionCarrera))}", ct);
        await ApiHttp.EnsureSuccessAsync(response, ct);
        return await ApiHttp.ReadAsync<List<CertificadoDto>>(response, ct);
    }

    public async Task<CertificadoDto> GenerarAsync(
        GenerarCertificadoRequest request, CancellationToken ct)
    {
        using var response = await http.PostAsJsonAsync(
            "api/certificados", request, ApiJson.Options, ct);
        await ApiHttp.EnsureSuccessAsync(response, ct);
        return await ApiHttp.ReadAsync<CertificadoDto>(response, ct);
    }

    public async Task<CertificadoArchivoDescarga> DescargarAsync(int id, CancellationToken ct)
    {
        using var response = await http.GetAsync($"api/certificados/{id}/archivo", ct);
        await ApiHttp.EnsureSuccessAsync(response, ct);

        var contenido = await response.Content.ReadAsByteArrayAsync(ct);
        var nombre = response.Content.Headers.ContentDisposition?.FileNameStar
                     ?? response.Content.Headers.ContentDisposition?.FileName?.Trim('"')
                     ?? $"certificado-{id}.pdf";
        var tipo = response.Content.Headers.ContentType?.MediaType ?? "application/pdf";

        return new CertificadoArchivoDescarga(contenido, nombre, tipo);
    }
}
