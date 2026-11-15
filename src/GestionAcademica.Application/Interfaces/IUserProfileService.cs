using GestionAcademica.Shared.Contracts.DTOs;
using GestionAcademica.Shared.Contracts.Enums;

namespace GestionAcademica.Application.Interfaces;

/// <summary>
/// Construye el perfil completo del usuario (rol activo, roles y carreras) usado por
/// login, /me y switch-role.
/// </summary>
public interface IUserProfileService
{
    Task<UserDto> BuildAsync(
        int personaId,
        string? activeRole,
        ClientApp? client = null,
        CancellationToken ct = default);
}
