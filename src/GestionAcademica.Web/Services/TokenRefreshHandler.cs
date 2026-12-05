using System.Net;
using System.Net.Http.Headers;

namespace GestionAcademica.Web.Services;

/// <summary>
/// Renueva el token antes de que venza y reintenta una vez ante un 401. Si el refresh
/// falla, la sesión se invalida y el shell vuelve al login.
/// </summary>
public sealed class TokenRefreshHandler(
    SessionService session,
    ITokenRefreshService refreshService) : DelegatingHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request, CancellationToken ct)
    {
        if (session.IsTokenExpiringSoon && !string.IsNullOrWhiteSpace(session.Token))
            await refreshService.TryRefreshAsync(session.Token, ct);

        var body = request.Content is null
            ? null
            : await request.Content.ReadAsByteArrayAsync(ct);

        var tokenUsed = session.Token;
        var response = await base.SendAsync(request, ct);

        if (response.StatusCode != HttpStatusCode.Unauthorized
            || string.IsNullOrWhiteSpace(tokenUsed))
        {
            return response;
        }

        if (!await refreshService.TryRefreshAsync(tokenUsed, ct))
            return response;

        response.Dispose();
        return await base.SendAsync(CloneRequest(request, body), ct);
    }

    private HttpRequestMessage CloneRequest(HttpRequestMessage request, byte[]? body)
    {
        var clone = new HttpRequestMessage(request.Method, request.RequestUri)
        {
            Version = request.Version,
            VersionPolicy = request.VersionPolicy,
        };

        if (body is not null && request.Content is not null)
        {
            var content = new ByteArrayContent(body);
            foreach (var header in request.Content.Headers)
            {
                if (!header.Key.Equals("Content-Length", StringComparison.OrdinalIgnoreCase))
                    content.Headers.TryAddWithoutValidation(header.Key, header.Value);
            }

            clone.Content = content;
        }

        foreach (var header in request.Headers)
            clone.Headers.TryAddWithoutValidation(header.Key, header.Value);

        foreach (var option in request.Options)
            clone.Options.Set(new HttpRequestOptionsKey<object?>(option.Key), option.Value);

        clone.Headers.Authorization = string.IsNullOrWhiteSpace(session.Token)
            ? null
            : new AuthenticationHeaderValue("Bearer", session.Token);

        return clone;
    }
}
