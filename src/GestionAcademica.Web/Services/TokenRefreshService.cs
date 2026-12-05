using System.Net;
using GestionAcademica.Shared.Contracts.DTOs;

namespace GestionAcademica.Web.Services;

public interface ITokenRefreshService
{
    Task<bool> TryRefreshAsync(string staleToken, CancellationToken ct);
}

/// <summary>Renueva el JWT; los intentos concurrentes se serializan.</summary>
public sealed class TokenRefreshService(SessionService session, IAuthApi auth) : ITokenRefreshService
{
    public async Task<bool> TryRefreshAsync(string staleToken, CancellationToken ct)
    {
        if (session.Token != staleToken)
            return session.IsAuthenticated;

        await session.RefreshGate.WaitAsync(ct);

        try
        {
            if (session.Token != staleToken)
                return session.IsAuthenticated;

            if (string.IsNullOrWhiteSpace(session.Token))
            {
                session.Expire();
                return false;
            }

            try
            {
                var response = await auth.RefreshAsync(
                    new RefreshTokenRequest(session.Token), ct);
                session.Set(response);
                return true;
            }
            catch (ApiException ex) when (ex.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
            {
                session.Expire();
                return false;
            }
            catch (ApiException)
            {
                // Error transitorio: no se cierra la sesión.
                return false;
            }
        }
        finally
        {
            session.RefreshGate.Release();
        }
    }
}
