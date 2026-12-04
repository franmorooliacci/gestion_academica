using System.Windows;
using System.Windows.Controls;
using GestionAcademica.Desktop.ViewModels;
using Wpf.Ui.Abstractions.Controls;

namespace GestionAcademica.Desktop.Views;

public partial class MiPerfilPage : Page, INavigableView<MiPerfilViewModel>
{
    private readonly MiPerfilViewModel _viewModel;

    public MiPerfilPage(MiPerfilViewModel viewModel)
    {
        _viewModel = viewModel;

        InitializeComponent();

        DataContext = viewModel;
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    public MiPerfilViewModel ViewModel => _viewModel;

    private async void OnLoaded(object sender, RoutedEventArgs e) => await _viewModel.InitializeAsync();

    private void OnUnloaded(object sender, RoutedEventArgs e) => _viewModel.CancelPendingWork();
}
