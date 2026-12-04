using System.Windows;
using Wpf.Ui.Controls;

namespace GestionAcademica.Desktop.Views;

/// <summary>
/// Diálogo modal de confirmación: Cancelar a la izquierda y la acción destructiva
/// outlined a la derecha. Cerrar con la X o con Esc equivale a cancelar.
/// </summary>
public partial class ConfirmationWindow : FluentWindow
{
    public ConfirmationWindow(string title, string message, string confirmText)
    {
        InitializeComponent();

        Title = title;
        Barra.Title = title;
        MensajeText.Text = message;
        ConfirmarButton.Content = confirmText;
    }

    private void Confirmar_Click(object sender, RoutedEventArgs e) => DialogResult = true;

    private void Cancelar_Click(object sender, RoutedEventArgs e) => DialogResult = false;
}
