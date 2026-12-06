using GestionAcademica.Shared.Contracts.Constants;
using GestionAcademica.Shared.Contracts.Enums;

namespace GestionAcademica.Web.Services;

/// <summary>Etiquetas en español para los enums del contrato, sin duplicar reglas de negocio.</summary>
public static class EnumTextos
{
    public static string De(object? valor) => valor switch
    {
        null => "—",

        Sexo.Femenino => "Femenino",
        Sexo.Masculino => "Masculino",
        Sexo.NoBinario => "No binario",
        Sexo.Otro => "Otro",
        Sexo.PrefieroNoDecir => "Prefiero no decir",

        TipoCarrera.Curso => "Curso",
        TipoCarrera.Pregrado => "Pregrado",
        TipoCarrera.Grado => "Grado",
        TipoCarrera.Postgrado => "Posgrado",

        EstadoInscripcionCarrera.Activa => "Activa",
        EstadoInscripcionCarrera.Inactiva => "Inactiva",
        EstadoInscripcionCarrera.Graduado => "Graduado",

        RegimenCursada.Cuatrimestral => "Cuatrimestral",
        RegimenCursada.Anual => "Anual",

        CargoDocente.ProfesorTitular => "Profesor titular",
        CargoDocente.ProfesorAsociado => "Profesor asociado",
        CargoDocente.ProfesorAdjunto => "Profesor adjunto",
        CargoDocente.JefeTrabajosPracticos => "Jefe de trabajos prácticos",
        CargoDocente.AyudantePrimera => "Ayudante de primera",
        CargoDocente.AyudanteSegunda => "Ayudante de segunda",

        TipoPeriodo.PrimerCuatrimestre => "Primer cuatrimestre",
        TipoPeriodo.SegundoCuatrimestre => "Segundo cuatrimestre",
        TipoPeriodo.Anual => "Anual",

        Turno.Maniana => "Mañana",
        Turno.Tarde => "Tarde",
        Turno.Noche => "Noche",

        ModalidadDictado.Presencial => "Presencial",
        ModalidadDictado.Virtual => "Virtual",
        ModalidadDictado.Hibrida => "Híbrida",

        EstadoInscripcionComision.EnEspera => "En espera",
        EstadoInscripcionComision.Inscripto => "Inscripto",
        EstadoInscripcionComision.Baja => "Baja",

        CondicionCursada.Regular => "Regular",
        CondicionCursada.Libre => "Libre",

        EstadoInscripcionExamen.Inscripto => "Inscripto",
        EstadoInscripcionExamen.Presente => "Presente",
        EstadoInscripcionExamen.Ausente => "Ausente",

        TipoCertificado.Analitico => "Analítico",
        TipoCertificado.ConstanciaInscripcion => "Constancia de inscripción",
        TipoCertificado.AlumnoRegular => "Alumno regular",

        TipoRequisito.Regularizada => "Regularizada",
        TipoRequisito.Aprobada => "Aprobada",

        EstadoMateria.Aprobada => "Aprobada",
        EstadoMateria.Regular => "Regular",
        EstadoMateria.Cursando => "Cursando",
        EstadoMateria.Habilitada => "Habilitada",
        EstadoMateria.NoHabilitada => "No habilitada",

        ClientApp.Desktop => "Escritorio",
        ClientApp.Web => "Web",

        _ => valor.ToString() ?? "—",
    };

    public static string Rol(string? rol) => rol switch
    {
        AppRoles.Alumno => "Alumno",
        AppRoles.Profesor => "Profesor",
        AppRoles.Administrativo => "Administrativo",
        _ => "Sin rol",
    };
}
