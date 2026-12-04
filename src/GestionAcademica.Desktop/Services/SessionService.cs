using GestionAcademica.Shared.Contracts.DTOs;

namespace GestionAcademica.Desktop.Services;

/// <summary>
/// Sesión en memoria: el JWT nunca se persiste en disco y avisa cuando la sesión
/// debe volver al login (expiración, cierre de sesión).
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

    /// <summary>El token está por vencer (o no se conoce su vencimiento).</summary>
    public bool IsTokenExpiringSoon =>
        IsAuthenticated
        && (ExpiresAt is null || AsUtc(ExpiresAt.Value) - DateTime.UtcNow <= RefreshWindow);

    /// <summary>La sesión dejó de ser válida y el shell debe volver al login.</summary>
    public event EventHandler? SessionExpired;

    /// <summary>El usuario editó sus propios datos: el shell refresca el nombre mostrado.</summary>
    public event EventHandler? IdentidadCambiada;

    public void Set(LoginResponse response)
    {
        Token = response.Token;
        ExpiresAt = response.ExpiresAt;
        User = response.User;
    }

    /// <summary>Actualiza en memoria los datos de identidad editados desde "Mi perfil".</summary>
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

        IdentidadCambiada?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Invalida la sesión y notifica al shell para que vuelva al login.</summary>
    public void Expire()
    {
        var hadSession = IsAuthenticated || User is not null;

        Clear();

        if (hadSession)
            SessionExpired?.Invoke(this, EventArgs.Empty);
    }

    private void Clear()
    {
        Token = null;
        ExpiresAt = null;
        User = null;
    }

    private static DateTime AsUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc),
    };
}
