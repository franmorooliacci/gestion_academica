using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;

namespace GestionAcademica.Web.Services;

/// <summary>
/// Puente entre la sesión en memoria y el router de Blazor. Los roles del token se
/// exponen como claims para que <see cref="AuthorizeRouteView"/> pueda filtrar páginas.
/// </summary>
public sealed class AuthStateProvider : AuthenticationStateProvider, IDisposable
{
    private readonly SessionService _session;

    public AuthStateProvider(SessionService session)
    {
        _session = session;
        _session.Changed += OnSessionChanged;
    }

    public override Task<AuthenticationState> GetAuthenticationStateAsync()
    {
        var user = _session.User;

        if (!_session.IsAuthenticated || user is null)
            return Task.FromResult(Anonymous());

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, $"{user.Nombre} {user.Apellido}".Trim()),
            new("active_role", user.ActiveRole ?? string.Empty),
        };

        claims.AddRange(user.Roles
            .Select(role => role.Nombre)
            .Where(role => !string.IsNullOrWhiteSpace(role))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Select(role => new Claim(ClaimTypes.Role, role)));

        return Task.FromResult(new AuthenticationState(
            new ClaimsPrincipal(new ClaimsIdentity(claims, "jwt"))));
    }

    public void NotifyChanged()
        => NotifyAuthenticationStateChanged(GetAuthenticationStateAsync());

    private void OnSessionChanged(object? sender, EventArgs e) => NotifyChanged();

    public void Dispose() => _session.Changed -= OnSessionChanged;

    private static AuthenticationState Anonymous()
        => new(new ClaimsPrincipal(new ClaimsIdentity()));
}
