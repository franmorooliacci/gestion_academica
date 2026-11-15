using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using GestionAcademica.Desktop.ViewModels;
using Wpf.Ui.Abstractions.Controls;

namespace GestionAcademica.Desktop.Views;

public partial class InscripcionesCarreraPage : Page, INavigableView<InscripcionesCarreraViewModel>
{
    private readonly InscripcionesCarreraViewModel _viewModel;

    public InscripcionesCarreraPage(InscripcionesCarreraViewModel viewModel)
    {
        _viewModel = viewModel;

        InitializeComponent();

        DataContext = viewModel;
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    /// <summary>Expone el ViewModel para que WPF-UI dispare <c>INavigationAware</c>.</summary>
    public InscripcionesCarreraViewModel ViewModel => _viewModel;

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        await _viewModel.InitializeAsync();
        SearchBox.Focus();
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
        => _viewModel.CancelPendingWork();

    /// <summary>
    /// Mapeo de atajos a comandos del ViewModel. No hay lógica de negocio acá.
    /// </summary>
    private void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        var enGrilla = DataGridInscripcionesCarrera.IsKeyboardFocusWithin;

        switch (e.Key)
        {
            case Key.N when Keyboard.Modifiers == ModifierKeys.Control:
                _viewModel.NuevaCommand.Execute(null);
                e.Handled = true;
                break;

            case Key.S when Keyboard.Modifiers == ModifierKeys.Control:
                _viewModel.GuardarCommand.Execute(null);
                e.Handled = true;
                break;

            case Key.F5:
                _viewModel.RefrescarCommand.Execute(null);
                e.Handled = true;
                break;

            case Key.Escape:
                _viewModel.CancelarEdicionCommand.Execute(null);
                e.Handled = true;
                break;

            case Key.Enter when enGrilla:
                _viewModel.EditarCommand.Execute(_viewModel.SelectedInscripcion);
                e.Handled = true;
                break;
        }
    }
}
