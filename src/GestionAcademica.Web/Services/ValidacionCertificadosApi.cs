using GestionAcademica.Shared.Contracts.DTOs;

namespace GestionAcademica.Web.Services;

/// <summary>
/// Cliente anónimo para la validación pública de certificados (destino del QR).
/// No lleva los handlers de autenticación: el endpoint es público por diseño.
/// </summary>
public interface IValidacionCertificadosApi
{
    Task<ValidacionCertificadoDto> ValidarAsync(string codigo, CancellationToken ct);
}

public sealed class ValidacionCertificadosApi(HttpClient http) : IValidacionCertificadosApi
{
    public async Task<ValidacionCertificadoDto> ValidarAsync(string codigo, CancellationToken ct)
    {
        using var response = await http.GetAsync(
            $"api/certificados/validar/{Uri.EscapeDataString(codigo)}", ct);
        await ApiHttp.EnsureSuccessAsync(response, ct);
        return await ApiHttp.ReadAsync<ValidacionCertificadoDto>(response, ct);
    }
}
