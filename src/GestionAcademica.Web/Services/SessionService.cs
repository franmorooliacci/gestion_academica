using GestionAcademica.Shared.Contracts.DTOs;

namespace GestionAcademica.Web.Services;

/// <summary>
/// Sesión en memoria: el JWT nunca se persiste. Avisa cuando la sesión cambia o
/// cuando dejó de ser válida para que el shell vuelva al login.
/// </summary>
public sealed class SessionService
{
    private static readonly TimeSpan RefreshWindow = TimeSpan.FromMinutes(2);

    /// <summary>Serializa los intentos de refresh concurrentes de la sesión.</summary>
    internal SemaphoreSlim RefreshGate { get; } = new(1, 1);

    public string? Token { get; private set; }
    public DateTime? ExpiresAt { get; private set; }
    public UserDto? User { get; private set; }

    public bool IsAuthenticated => !string.IsNullOrWhiteSpace(Token);

    public bool IsTokenExpiringSoon =>
        IsAuthenticated
        && (ExpiresAt is null || AsUtc(ExpiresAt.Value) - DateTime.UtcNow <= RefreshWindow);

    public event EventHandler? Changed;
    public event EventHandler? SessionExpired;

    public void Set(LoginResponse response)
    {
        Token = response.Token;
        ExpiresAt = response.ExpiresAt;
        User = response.User;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    public void ActualizarIdentidad(string nombre, string apellido, string email, string username)
    {
        if (User is null)
            return;

        User = User with
        {
            Nombre = nombre,
            Apellido = apellido,
            Email = email,
            Username = username,
        };

        Changed?.Invoke(this, EventArgs.Empty);
    }

    public void Expire()
    {
        var hadSession = IsAuthenticated || User is not null;

        Token = null;
        ExpiresAt = null;
        User = null;

        Changed?.Invoke(this, EventArgs.Empty);

        if (hadSession)
            SessionExpired?.Invoke(this, EventArgs.Empty);
    }

    public void Logout() => Expire();

    private static DateTime AsUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc),
    };
}
