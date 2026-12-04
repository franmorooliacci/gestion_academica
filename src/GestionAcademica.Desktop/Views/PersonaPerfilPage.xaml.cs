using System.Windows;
using System.Windows.Controls;
using GestionAcademica.Desktop.ViewModels;
using Wpf.Ui.Abstractions.Controls;

namespace GestionAcademica.Desktop.Views;

public partial class PersonaPerfilPage : Page, INavigableView<PersonaPerfilViewModel>
{
    private readonly PersonaPerfilViewModel _viewModel;

    public PersonaPerfilPage(PersonaPerfilViewModel viewModel)
    {
        _viewModel = viewModel;

        InitializeComponent();

        DataContext = viewModel;
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    public PersonaPerfilViewModel ViewModel => _viewModel;

    private async void OnLoaded(object sender, RoutedEventArgs e) => await _viewModel.InitializeAsync();

    private void OnUnloaded(object sender, RoutedEventArgs e) => _viewModel.CancelPendingWork();
}
