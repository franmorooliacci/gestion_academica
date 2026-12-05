using GestionAcademica.Domain.Exceptions;

namespace GestionAcademica.Application.Common;

/// <summary>
/// El rol administrativo se gestiona desde el escritorio (alta, promoción y baja),
/// con una única protección: no se puede quitar el rol ni dar de baja al último
/// administrativo activo, para no dejar el sistema sin acceso de gestión.
/// </summary>
public static class RoleAssignmentPolicy
{
    public static void ValidarActualizacion(
        bool esAdministrativoActivo,
        IReadOnlyCollection<int>? idsRolesSolicitados,
        bool hayOtroAdministrativoActivo,
        int idRolAdministrativo)
    {
        if (!esAdministrativoActivo || idsRolesSolicitados is null)
            return;

        // Quitar el rol de gestión solo se permite si queda otro administrativo activo.
        if (!idsRolesSolicitados.Contains(idRolAdministrativo) && !hayOtroAdministrativoActivo)
            throw new AccesoDenegadoException("No se puede quitar el rol de gestión al último administrativo activo.");
    }

    public static void ValidarBaja(bool esAdministrativoActivo, bool hayOtroAdministrativoActivo)
    {
        if (esAdministrativoActivo && !hayOtroAdministrativoActivo)
            throw new AccesoDenegadoException("No se puede dar de baja al último administrativo activo.");
    }
}
