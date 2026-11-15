using System.ComponentModel.DataAnnotations;
using CommunityToolkit.Mvvm.ComponentModel;
using GestionAcademica.Desktop.ViewModels.Infrastructure;
using GestionAcademica.Shared.Contracts.DTOs;
using GestionAcademica.Shared.Contracts.Enums;

namespace GestionAcademica.Desktop.ViewModels;

/// <summary>
/// Alta de una inscripción a carrera y cambio de estado de una existente.
/// Solo arma los requests del contrato; las validaciones de negocio viven en la API.
/// </summary>
public partial class InscripcionCarreraEditorViewModel : EditorViewModelBase
{
    public InscripcionCarreraEditorViewModel(
        InscripcionCarreraDto? inscripcion,
        IReadOnlyList<PersonaDto> personas,
        IReadOnlyList<CarreraDto> carreras,
        int? carreraActivaId)
    {
        EsAlta = inscripcion is null;
        Id = inscripcion?.Id;
        Titulo = EsAlta ? "Nueva inscripción a carrera" : "Cambiar estado de inscripción";

        Personas = personas
            .Where(persona => persona.Activo)
            .OrderBy(persona => persona.Apellido)
            .ThenBy(persona => persona.Nombre)
            .Select(persona => new OpcionSeleccion<PersonaDto>(
                persona,
                $"{persona.Apellido}, {persona.Nombre} · DNI {persona.Dni}"))
            .ToArray();

        Carreras = carreras
            .Where(carrera => carrera.Activa)
            .OrderBy(carrera => carrera.Nombre)
            .Select(carrera => new OpcionSeleccion<CarreraDto>(carrera, carrera.Nombre))
            .ToArray();

        if (inscripcion is not null)
        {
            PersonaTexto = inscripcion.PersonaNombre;
            CarreraTexto = inscripcion.CarreraNombre;
            Estado = inscripcion.Estado;
        }
        else
        {
            Carrera = Carreras.FirstOrDefault(carrera => carrera.Valor.Id == carreraActivaId);
        }
    }

    public int? Id { get; }

    public IReadOnlyList<OpcionSeleccion<PersonaDto>> Personas { get; }

    public IReadOnlyList<OpcionSeleccion<CarreraDto>> Carreras { get; }

    public IReadOnlyList<EstadoInscripcionCarrera> Estados { get; } =
        Enum.GetValues<EstadoInscripcionCarrera>();

    /// <summary>Persona de la inscripción existente (solo lectura en edición).</summary>
    public string PersonaTexto { get; } = string.Empty;

    /// <summary>Carrera de la inscripción existente (solo lectura en edición).</summary>
    public string CarreraTexto { get; } = string.Empty;

    [ObservableProperty]
    [Required(ErrorMessage = "Seleccioná una persona.")]
    private OpcionSeleccion<PersonaDto>? _persona;

    [ObservableProperty]
    [Required(ErrorMessage = "Seleccioná una carrera.")]
    private OpcionSeleccion<CarreraDto>? _carrera;

    [ObservableProperty]
    private EstadoInscripcionCarrera _estado = EstadoInscripcionCarrera.Activa;

    partial void OnPersonaChanged(OpcionSeleccion<PersonaDto>? value)
        => Revalidate(value, nameof(Persona));

    partial void OnCarreraChanged(OpcionSeleccion<CarreraDto>? value)
        => Revalidate(value, nameof(Carrera));

    public CrearInscripcionCarreraRequest ToCreateRequest()
        => new(Persona!.Valor.Id, Carrera!.Valor.Id);

    public ActualizarEstadoInscripcionCarreraRequest ToEstadoRequest() => new(Estado);
}
