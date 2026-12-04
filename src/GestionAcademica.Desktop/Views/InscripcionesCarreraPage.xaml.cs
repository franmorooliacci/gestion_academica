using System.Windows;
using System.Windows.Controls;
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

    private void OnUnloaded(object sender, RoutedEventArgs e) => _viewModel.CancelPendingWork();
}
