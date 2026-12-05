using System.Net.Http.Headers;

namespace GestionAcademica.Web.Services;

/// <summary>Agrega el JWT en memoria a cada request autenticada.</summary>
public sealed class AuthHeaderHandler(SessionService session) : DelegatingHandler
{
    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request, CancellationToken ct)
    {
        if (!string.IsNullOrWhiteSpace(session.Token) && request.Headers.Authorization is null)
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", session.Token);

        return base.SendAsync(request, ct);
    }
}
