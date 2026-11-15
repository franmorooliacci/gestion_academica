using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GestionAcademica.Desktop.Services;
using GestionAcademica.Desktop.ViewModels.Infrastructure;
using GestionAcademica.Shared.Contracts.DTOs;
using GestionAcademica.Shared.Contracts.Enums;

namespace GestionAcademica.Desktop.ViewModels;

public partial class LoginViewModel(IAuthApi auth, SessionService session) : ObservableViewModelBase
{
    public event EventHandler? LoginSucceeded;

    [ObservableProperty]
    private string _username = string.Empty;

    [ObservableProperty]
    private string _password = string.Empty;

    [RelayCommand]
    private async Task LoginAsync()
    {
        if (string.IsNullOrWhiteSpace(Username) || string.IsNullOrWhiteSpace(Password))
        {
            SetError("Ingresá usuario y contraseña.");
            return;
        }

        await RunGuardedAsync(async _ =>
        {
            var response = await auth.LoginAsync(
                new LoginRequest(Username.Trim(), Password, ClientApp.Desktop),
                CancellationToken.None);

            session.Set(response);
            LoginSucceeded?.Invoke(this, EventArgs.Empty);
        }, connectionMessage: "No se pudo conectar con la API. Verificá que esté corriendo.");
    }
}
