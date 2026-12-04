namespace GestionAcademica.Desktop.Services;

/// <summary>
/// Confirmación de acciones destructivas con el diálogo temático de WPF-UI.
/// Es el único punto del escritorio donde se le pide confirmación al usuario.
/// </summary>
public interface IConfirmationService
{
    /// <summary>
    /// Muestra un diálogo modal con el estilo de la app y devuelve <c>true</c> solo si
    /// el usuario confirma con la acción destructiva.
    /// </summary>
    Task<bool> ConfirmAsync(string title, string message, string confirmText = "Aceptar");
}
