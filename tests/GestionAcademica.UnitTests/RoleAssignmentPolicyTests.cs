using GestionAcademica.Application.Common;
using GestionAcademica.Domain.Exceptions;
using Xunit;

namespace GestionAcademica.UnitTests;

public sealed class RoleAssignmentPolicyTests
{
    private const int RolAdministrativo = 1;
    private const int RolAlumno = 2;
    private const int RolProfesor = 3;

    [Fact]
    public void Permite_asignar_el_rol_administrativo()
    {
        // Quien no es administrativo puede recibir el rol (alta o promoción).
        RoleAssignmentPolicy.ValidarActualizacion(
            esAdministrativoActivo: false,
            idsRolesSolicitados: new[] { RolAlumno, RolAdministrativo },
            hayOtroAdministrativoActivo: false,
            idRolAdministrativo: RolAdministrativo);
    }

    [Fact]
    public void Permite_editar_perfil_sin_tocar_los_roles_de_un_administrativo()
    {
        RoleAssignmentPolicy.ValidarActualizacion(
            esAdministrativoActivo: true,
            idsRolesSolicitados: null,
            hayOtroAdministrativoActivo: false,
            idRolAdministrativo: RolAdministrativo);
    }

    [Fact]
    public void Permite_conservar_el_rol_administrativo()
    {
        RoleAssignmentPolicy.ValidarActualizacion(
            esAdministrativoActivo: true,
            idsRolesSolicitados: new[] { RolAdministrativo, RolProfesor },
            hayOtroAdministrativoActivo: false,
            idRolAdministrativo: RolAdministrativo);
    }

    [Fact]
    public void No_permite_quitar_el_rol_al_ultimo_administrativo_activo()
    {
        var ex = Assert.Throws<AccesoDenegadoException>(() =>
            RoleAssignmentPolicy.ValidarActualizacion(
                esAdministrativoActivo: true,
                idsRolesSolicitados: new[] { RolAlumno },
                hayOtroAdministrativoActivo: false,
                idRolAdministrativo: RolAdministrativo));

        Assert.Contains("último administrativo activo", ex.Message);
    }

    [Fact]
    public void Permite_quitar_el_rol_si_hay_otro_administrativo_activo()
    {
        RoleAssignmentPolicy.ValidarActualizacion(
            esAdministrativoActivo: true,
            idsRolesSolicitados: new[] { RolAlumno },
            hayOtroAdministrativoActivo: true,
            idRolAdministrativo: RolAdministrativo);
    }

    [Fact]
    public void No_permite_dar_de_baja_al_ultimo_administrativo_activo()
    {
        var ex = Assert.Throws<AccesoDenegadoException>(
            () => RoleAssignmentPolicy.ValidarBaja(
                esAdministrativoActivo: true,
                hayOtroAdministrativoActivo: false));

        Assert.Contains("último administrativo activo", ex.Message);
    }

    [Fact]
    public void Permite_dar_de_baja_si_hay_otro_administrativo_activo()
    {
        RoleAssignmentPolicy.ValidarBaja(
            esAdministrativoActivo: true,
            hayOtroAdministrativoActivo: true);
    }

    [Fact]
    public void Permite_dar_de_baja_a_quien_no_es_administrativo()
    {
        RoleAssignmentPolicy.ValidarBaja(
            esAdministrativoActivo: false,
            hayOtroAdministrativoActivo: false);
    }
}
