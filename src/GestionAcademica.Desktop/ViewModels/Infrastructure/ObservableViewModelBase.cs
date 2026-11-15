using System.Net.Http;
using CommunityToolkit.Mvvm.ComponentModel;
using GestionAcademica.Desktop.Services;

namespace GestionAcademica.Desktop.ViewModels.Infrastructure;

/// <summary>
/// Base común de todos los ViewModels: estado de carga, error de pantalla y ejecución
/// uniforme de operaciones contra la API. Es el único punto donde se traducen los
/// errores de <see cref="ApiException"/> y de conexión a un mensaje para el usuario.
/// </summary>
public abstract partial class ObservableViewModelBase : ObservableObject
{
    private const string MensajeConexion = "No se pudo conectar con la API.";

    [ObservableProperty]
    private bool _isBusy;

    [ObservableProperty]
    private string? _errorMessage;

    [ObservableProperty]
    private bool _hasError;

    protected void SetError(string? message)
    {
        ErrorMessage = message;
        HasError = !string.IsNullOrWhiteSpace(message);
    }

    /// <summary>
    /// Ejecuta una operación con el estado de carga activo y traduce los errores de API
    /// al mensaje de pantalla. La cancelación se ignora: la pantalla se está cerrando
    /// o la operación quedó obsoleta.
    /// </summary>
    protected async Task RunGuardedAsync(
        Func<CancellationToken, Task> operation,
        CancellationToken ct = default,
        string connectionMessage = MensajeConexion)
    {
        IsBusy = true;
        SetError(null);

        try
        {
            await operation(ct);
        }
        catch (OperationCanceledException)
        {
            // Sin mensaje: la pantalla se cerró o la operación quedó obsoleta.
        }
        catch (ApiException ex)
        {
            SetError(ex.Message);
        }
        catch (HttpRequestException)
        {
            SetError(connectionMessage);
        }
        finally
        {
            IsBusy = false;
        }
    }
}
