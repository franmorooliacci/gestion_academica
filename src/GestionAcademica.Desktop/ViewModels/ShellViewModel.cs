using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GestionAcademica.Desktop.Services;
using GestionAcademica.Desktop.ViewModels.Infrastructure;

namespace GestionAcademica.Desktop.ViewModels;

/// <summary>
/// Contexto de sesión del shell: usuario autenticado, cierre de sesión y acceso a
/// "Mi perfil". El escritorio siempre opera con el rol administrativo.
/// </summary>
public partial class ShellViewModel : ObservableViewModelBase
{
    private readonly SessionService _session;
    private readonly IConfirmationService _confirmation;
    private readonly INavigationService _navigation;

    public ShellViewModel(
        SessionService session,
        IConfirmationService confirmation,
        INavigationService navigation)
    {
        _session = session;
        _confirmation = confirmation;
        _navigation = navigation;

        _session.IdentidadCambiada += (_, _) => RefreshSessionText();
        RefreshSessionText();
    }

    [ObservableProperty]
    private string _sessionText = string.Empty;

    /// <summary>Refleja el tema aplicado para alternar el ícono del botón.</summary>
    [ObservableProperty]
    private bool _isDarkTheme = ThemeService.IsDark;

    private void RefreshSessionText()
        => SessionText = _session.User is null
            ? "Sesión no iniciada"
            : $"{_session.User.Apellido}, {_session.User.Nombre} · {_session.User.Username}";

    [RelayCommand]
    private void ToggleTheme()
    {
        ThemeService.Apply(!ThemeService.IsDark);
        IsDarkTheme = ThemeService.IsDark;
    }

    [RelayCommand]
    private void AbrirMiPerfil() => _navigation.AbrirMiPerfil();

    [RelayCommand]
    private async Task CerrarSesionAsync()
    {
        if (!await _confirmation.ConfirmAsync(
                "Cerrar sesión",
                "¿Querés cerrar la sesión actual?",
                "Cerrar sesión"))
        {
            return;
        }

        _session.Expire();
    }
}
