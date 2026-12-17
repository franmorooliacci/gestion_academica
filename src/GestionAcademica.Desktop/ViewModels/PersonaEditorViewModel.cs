using System.Collections.ObjectModel;
using System.ComponentModel.DataAnnotations;
using CommunityToolkit.Mvvm.ComponentModel;
using GestionAcademica.Desktop.ViewModels.Infrastructure;
using GestionAcademica.Shared.Contracts.DTOs;
using GestionAcademica.Shared.Contracts.Enums;
using GestionAcademica.Shared.Contracts.Validation;

namespace GestionAcademica.Desktop.ViewModels;

/// <summary>Opción de rol del formulario de persona.</summary>
public partial class RolOpcion(RolDto rol, bool seleccionado) : ObservableObject
{
    public RolDto Rol { get; } = rol;

    public string Nombre => Rol.Nombre;

    [ObservableProperty]
    private bool _seleccionado = seleccionado;
}

/// <summary>
/// Estado y validación del formulario de alta/edición. No conoce la API ni la vista:
/// solo produce los requests del contrato.
/// </summary>
public partial class PersonaEditorViewModel : EditorViewModelBase
{
    public PersonaEditorViewModel(PersonaDto? persona, IReadOnlyList<RolDto> roles)
    {
        EsAlta = persona is null;
        Id = persona?.Id;
        Titulo = EsAlta ? "Nueva persona" : "Editar persona";

        var opciones = roles
            .Select(rol => new RolOpcion(rol, persona?.Roles.Any(actual => actual.Id == rol.Id) ?? false))
            .ToList();

        // Al editar, preservar los roles existentes que no estén entre los disponibles
        // (por ejemplo, un rol inactivo que la API no devuelve) para no perderlos al guardar.
        if (persona is not null)
        {
            foreach (var rol in persona.Roles.Where(actual => roles.All(disponible => disponible.Id != actual.Id)))
                opciones.Add(new RolOpcion(rol, true));
        }

        Roles = new ObservableCollection<RolOpcion>(opciones);

        if (persona is not null)
        {
            Nombre = persona.Nombre;
            Apellido = persona.Apellido;
            Dni = persona.Dni;
            Sexo = persona.Sexo;
            FechaNacimiento = persona.FechaNacimiento.ToDateTime(TimeOnly.MinValue);
            Telefono = persona.Telefono;
            Domicilio = persona.Domicilio;
            Email = persona.Email;
            Username = persona.Username;
            Activo = persona.Activo;
        }
        else
        {
            FechaNacimiento = DateTime.Today.AddYears(-18);
        }
    }

    public int? Id { get; }

    public ObservableCollection<RolOpcion> Roles { get; }

    public IReadOnlyList<Sexo> Sexos { get; } = Enum.GetValues<Sexo>();

    [ObservableProperty]
    [Required(ErrorMessage = PersonaValidation.NombreRequerido)]
    [MaxLength(PersonaValidation.NombreMaxLength, ErrorMessage = "El nombre no puede superar los 80 caracteres.")]
    private string _nombre = string.Empty;

    [ObservableProperty]
    [Required(ErrorMessage = PersonaValidation.ApellidoRequerido)]
    [MaxLength(PersonaValidation.ApellidoMaxLength, ErrorMessage = "El apellido no puede superar los 80 caracteres.")]
    private string _apellido = string.Empty;

    [ObservableProperty]
    [Required(ErrorMessage = PersonaValidation.DniRequerido)]
    [RegularExpression(PersonaValidation.DniEntradaPattern, ErrorMessage = PersonaValidation.DniFormato)]
    private string _dni = string.Empty;

    [ObservableProperty]
    private Sexo _sexo = Sexo.PrefieroNoDecir;

    [ObservableProperty]
    [Required(ErrorMessage = "La fecha de nacimiento es obligatoria.")]
    private DateTime? _fechaNacimiento;

    [ObservableProperty]
    [Required(ErrorMessage = PersonaValidation.TelefonoRequerido)]
    [RegularExpression(PersonaValidation.TelefonoPattern, ErrorMessage = PersonaValidation.TelefonoFormato)]
    private string? _telefono;

    [ObservableProperty]
    [Required(ErrorMessage = PersonaValidation.DomicilioRequerido)]
    [MaxLength(PersonaValidation.DomicilioMaxLength, ErrorMessage = "El domicilio no puede superar los 200 caracteres.")]
    private string? _domicilio;

    [ObservableProperty]
    [Required(ErrorMessage = PersonaValidation.EmailRequerido)]
    [RegularExpression(PersonaValidation.EmailPattern, ErrorMessage = PersonaValidation.EmailFormato)]
    private string _email = string.Empty;

    [ObservableProperty]
    [Required(ErrorMessage = "El usuario es obligatorio.")]
    [MaxLength(PersonaValidation.UsernameMaxLength, ErrorMessage = "El usuario no puede superar los 60 caracteres.")]
    private string _username = string.Empty;

    [ObservableProperty]
    private string _password = string.Empty;

    /// <summary>Permite reactivar una persona dada de baja desde el editor.</summary>
    [ObservableProperty]
    private bool _activo = true;

    partial void OnNombreChanged(string value) => Revalidate(value, nameof(Nombre));

    partial void OnApellidoChanged(string value) => Revalidate(value, nameof(Apellido));

    partial void OnDniChanged(string value) => Revalidate(value, nameof(Dni));

    partial void OnFechaNacimientoChanged(DateTime? value) => Revalidate(value, nameof(FechaNacimiento));

    partial void OnTelefonoChanged(string? value) => Revalidate(value, nameof(Telefono));

    partial void OnDomicilioChanged(string? value) => Revalidate(value, nameof(Domicilio));

    partial void OnEmailChanged(string value) => Revalidate(value, nameof(Email));

    partial void OnUsernameChanged(string value) => Revalidate(value, nameof(Username));

    protected override string? ValidateAdicional()
    {
        if (!PersonaValidation.EsDniValido(Dni))
            return PersonaValidation.DniFormato;
        if (!PersonaValidation.EsTelefonoValido(Telefono))
            return PersonaValidation.TelefonoFormato;
        if (!PersonaValidation.EsDomicilioValido(Domicilio))
            return PersonaValidation.DomicilioRequerido;
        if (FechaNacimiento is { } fecha && fecha.Date >= DateTime.Today)
            return "La fecha de nacimiento debe ser anterior a hoy.";

        if (!EsAlta)
            return null;

        if (string.IsNullOrWhiteSpace(Password))
            return "La contraseña es obligatoria en un alta.";

        return Password.Length < 8 ? "La contraseña debe tener al menos 8 caracteres." : null;
    }

    public CrearPersonaRequest ToCreateRequest() => new(
        Nombre.Trim(),
        Apellido.Trim(),
        PersonaValidation.NormalizarDni(Dni),
        Sexo,
        DateOnly.FromDateTime(FechaNacimiento!.Value),
        NullIfEmpty(Telefono),
        NullIfEmpty(Domicilio),
        Email.Trim(),
        Username.Trim(),
        Password,
        SelectedRoleIds());

    public ActualizarPersonaRequest ToUpdateRequest() => new(
        Nombre.Trim(),
        Apellido.Trim(),
        PersonaValidation.NormalizarDni(Dni),
        Sexo,
        DateOnly.FromDateTime(FechaNacimiento!.Value),
        NullIfEmpty(Telefono),
        NullIfEmpty(Domicilio),
        Email.Trim(),
        Username.Trim(),
        SelectedRoleIds(),
        Activo);

    private IReadOnlyList<int> SelectedRoleIds()
        => Roles.Where(rol => rol.Seleccionado).Select(rol => rol.Rol.Id).ToArray();

    private static string? NullIfEmpty(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
