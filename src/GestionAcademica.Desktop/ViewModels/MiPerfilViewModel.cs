using System.ComponentModel.DataAnnotations;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GestionAcademica.Desktop.Services;
using GestionAcademica.Desktop.ViewModels.Infrastructure;
using GestionAcademica.Shared.Contracts.DTOs;
using GestionAcademica.Shared.Contracts.Enums;
using GestionAcademica.Shared.Contracts.Validation;

namespace GestionAcademica.Desktop.ViewModels;

/// <summary>
/// Perfil del usuario autenticado: edición de sus datos personales (sin tocar roles)
/// y cambio de contraseña.
/// </summary>
public partial class MiPerfilViewModel : PageViewModelBase
{
    private readonly IPersonasApi _personasApi;
    private readonly ICuentaApi _cuentaApi;
    private readonly SessionService _session;

    public MiPerfilViewModel(
        IPersonasApi personasApi,
        ICuentaApi cuentaApi,
        SessionService session)
    {
        _personasApi = personasApi;
        _cuentaApi = cuentaApi;
        _session = session;
    }

    [ObservableProperty]
    private MiPerfilDatosEditorViewModel? _datos;

    [ObservableProperty]
    private CambioContrasenaEditorViewModel? _contrasena;

    [ObservableProperty]
    private bool _hasExito;

    [ObservableProperty]
    private string _mensajeExito = string.Empty;

    protected override async Task InitializeCoreAsync(CancellationToken ct) => await LoadAsync(ct);

    protected override async Task LoadAsync(CancellationToken ct)
    {
        if (_session.User is null)
        {
            SetError("No hay una sesión activa.");
            return;
        }

        await RunGuardedAsync(async token =>
        {
            var persona = await _personasApi.GetByIdAsync(_session.User.Id, token);

            Datos = new MiPerfilDatosEditorViewModel(persona);
            Contrasena = new CambioContrasenaEditorViewModel();
        }, ct, "No se pudo cargar tu perfil. Revisá la conexión con la API.");
    }

    private void MostrarExito(string mensaje)
    {
        MensajeExito = mensaje;
        HasExito = true;
    }

    [RelayCommand]
    private async Task GuardarDatosAsync()
    {
        if (Datos is null || _session.User is null)
            return;

        HasExito = false;

        var validationError = Datos.Validate();
        if (validationError is not null)
        {
            SetError(validationError);
            return;
        }

        await RunGuardedAsync(async token =>
        {
            await _personasApi.UpdateAsync(_session.User.Id, Datos.ToUpdateRequest(), token);

            _session.ActualizarIdentidad(
                Datos.Nombre.Trim(),
                Datos.Apellido.Trim(),
                Datos.Email.Trim(),
                Datos.Username.Trim());

            MostrarExito("Tus datos se guardaron correctamente.");
        }, Token);
    }

    [RelayCommand]
    private async Task CambiarContrasenaAsync()
    {
        if (Contrasena is null)
            return;

        HasExito = false;

        var validationError = Contrasena.Validate();
        if (validationError is not null)
        {
            SetError(validationError);
            return;
        }

        await RunGuardedAsync(async token =>
        {
            await _cuentaApi.CambiarContrasenaAsync(Contrasena.ToRequest(), token);
            Contrasena.Limpiar();

            MostrarExito("Tu contraseña se actualizó correctamente.");
        }, Token);
    }
}

/// <summary>Formulario de datos personales del propio usuario (sin roles ni baja).</summary>
public partial class MiPerfilDatosEditorViewModel : EditorViewModelBase
{
    public MiPerfilDatosEditorViewModel(PersonaDto persona)
    {
        EsAlta = false;
        Id = persona.Id;
        Titulo = "Mis datos";

        Nombre = persona.Nombre;
        Apellido = persona.Apellido;
        Dni = persona.Dni;
        Sexo = persona.Sexo;
        FechaNacimiento = persona.FechaNacimiento.ToDateTime(TimeOnly.MinValue);
        Telefono = persona.Telefono;
        Domicilio = persona.Domicilio;
        Email = persona.Email;
        Username = persona.Username;
    }

    public int Id { get; }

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

        return null;
    }

    /// <summary>No envía roles (null) ni estado (null): solo edita los datos personales.</summary>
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
        IdsRoles: null,
        Activo: null);

    private static string? NullIfEmpty(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}

/// <summary>Formulario de cambio de contraseña con confirmación.</summary>
public partial class CambioContrasenaEditorViewModel : EditorViewModelBase
{
    public CambioContrasenaEditorViewModel()
    {
        EsAlta = false;
        Titulo = "Cambiar contraseña";
    }

    [ObservableProperty]
    [Required(ErrorMessage = "Ingresá tu contraseña actual.")]
    private string _actual = string.Empty;

    [ObservableProperty]
    [Required(ErrorMessage = "Ingresá la nueva contraseña.")]
    [MinLength(8, ErrorMessage = "La contraseña nueva debe tener al menos 8 caracteres.")]
    private string _nueva = string.Empty;

    [ObservableProperty]
    [Required(ErrorMessage = "Confirmá la nueva contraseña.")]
    private string _confirmar = string.Empty;

    protected override string? ValidateAdicional()
    {
        if (!string.IsNullOrEmpty(Nueva)
            && !string.IsNullOrEmpty(Confirmar)
            && !string.Equals(Nueva, Confirmar, StringComparison.Ordinal))
        {
            return "La confirmación no coincide con la contraseña nueva.";
        }

        return null;
    }

    public CambiarContrasenaRequest ToRequest() => new(Actual, Nueva);

    public void Limpiar()
    {
        Actual = string.Empty;
        Nueva = string.Empty;
        Confirmar = string.Empty;
    }
}
