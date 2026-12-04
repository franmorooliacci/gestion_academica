using GestionAcademica.Desktop.Views;

namespace GestionAcademica.Desktop.Services;

/// <summary>
/// Muestra el diálogo de confirmación con el mismo estilo visual del resto de la app
/// (tema claro/oscuro de WPF-UI), con la acción destructiva outlined y a la derecha.
/// </summary>
public sealed class ConfirmationService : IConfirmationService
{
    public Task<bool> ConfirmAsync(string title, string message, string confirmText = "Aceptar")
    {
        var dialog = new ConfirmationWindow(title, message, confirmText);
        return Task.FromResult(dialog.ShowDialog() == true);
    }
}
