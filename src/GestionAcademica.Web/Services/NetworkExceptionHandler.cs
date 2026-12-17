using System.Net;

namespace GestionAcademica.Web.Services;

/// <summary>
/// Convierte fallas de conexión o timeouts del HttpClient en el mismo error de API
/// que atienden las páginas, para que no terminen en el boundary global del portal.
/// </summary>
public sealed class NetworkExceptionHandler : DelegatingHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request, CancellationToken cancellationToken)
    {
        try
        {
            return await base.SendAsync(request, cancellationToken);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new ApiException(
                "La API tardó demasiado en responder. Intentá nuevamente.",
                HttpStatusCode.RequestTimeout);
        }
        catch (HttpRequestException)
        {
            throw new ApiException(
                "No se pudo conectar con la API. Verificá que esté corriendo e intentá nuevamente.",
                HttpStatusCode.ServiceUnavailable);
        }
    }
}
