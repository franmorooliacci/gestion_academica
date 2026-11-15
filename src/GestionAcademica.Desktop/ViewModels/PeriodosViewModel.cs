using System.Collections.ObjectModel;
using System.Net.Http;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GestionAcademica.Desktop.Services;
using GestionAcademica.Desktop.ViewModels.Infrastructure;
using GestionAcademica.Shared.Contracts.DTOs;

namespace GestionAcademica.Desktop.ViewModels;

/// <summary>Operación de períodos: calendario y apertura de ventanas de inscripción.</summary>
public partial class PeriodosViewModel : PageViewModelBase
{
    private readonly IPeriodosApi _api;
    private readonly IConfirmationService _confirmation;
    private readonly List<PeriodoDto> _todas = [];

    public PeriodosViewModel(IPeriodosApi api, IConfirmationService confirmation)
    {
        _api = api;
        _confirmation = confirmation;
    }

    public ObservableCollection<PeriodoDto> Periodos { get; } = [];

    [ObservableProperty]
    private string _searchText = string.Empty;

    [ObservableProperty]
    private bool _soloActivos = true;

    [ObservableProperty]
    private PeriodoDto? _selectedPeriodo;

    [ObservableProperty]
    private PeriodoEditorViewModel? _editor;

    [ObservableProperty]
    private int _totalCount;

    [ObservableProperty]
    private int _visibleCount;

    [ObservableProperty]
    private bool _mostrarVacio;

    partial void OnSearchTextChanged(string value) => Rebuild();

    partial void OnSoloActivosChanged(bool value) => Rebuild();

    [RelayCommand]
    private Task RefrescarAsync() => LoadAsync(Token);

    [RelayCommand]
    private void Nueva()
    {
        Editor = new PeriodoEditorViewModel(null);
        IsEditorOpen = true;
        SetError(null);
    }

    [RelayCommand]
    private void Editar(PeriodoDto? periodo)
    {
        periodo ??= SelectedPeriodo;
        if (periodo is null)
            return;

        Editor = new PeriodoEditorViewModel(periodo);
        IsEditorOpen = true;
        SetError(null);
    }

    [RelayCommand]
    private void CancelarEdicion()
    {
        IsEditorOpen = false;
        Editor = null;
        SetError(null);
    }

    [RelayCommand]
    private async Task GuardarAsync()
    {
        var editor = Editor;
        if (editor is null)
            return;

        var validationError = editor.Validate();
        if (validationError is not null)
        {
            SetError(validationError);
            return;
        }

        await RunGuardedAsync(async token =>
        {
            var periodo = editor.EsAlta
                ? await _api.CreateAsync(editor.ToCreateRequest(), token)
                : await _api.UpdateAsync(editor.Id!.Value, editor.ToUpdateRequest(), token);

            // Las ventanas se guardan aparte: si fallan, el período ya quedó guardado.
            string? ventanasError = null;
            try
            {
                await _api.UpdateVentanasAsync(periodo.Id, editor.ToVentanasRequest(), token);
            }
            catch (ApiException ex)
            {
                ventanasError = ex.Message;
            }
            catch (HttpRequestException)
            {
                ventanasError = "El período se guardó, pero no se pudieron actualizar las ventanas.";
            }

            IsEditorOpen = false;
            Editor = null;
            await LoadAsync(token);

            if (ventanasError is not null)
                SetError(ventanasError);
        }, Token);
    }

    [RelayCommand]
    private async Task EliminarAsync()
    {
        var periodo = SelectedPeriodo;
        if (periodo is null)
            return;

        var confirmado = _confirmation.Confirm(
            "Eliminar período",
            $"¿Eliminar el período {EnumTextos.Periodo(periodo.Anio, periodo.Tipo)}?\n\nQuedará inactivo.");

        if (!confirmado)
            return;

        await RunGuardedAsync(async token =>
        {
            await _api.DeleteAsync(periodo.Id, token);
            await LoadAsync(token);
        }, Token);
    }

    protected override async Task LoadAsync(CancellationToken ct)
    {
        await RunGuardedAsync(async token =>
        {
            var periodos = await _api.GetAllAsync(token);

            _todas.Clear();
            _todas.AddRange(periodos);
        }, ct, "No se pudo conectar con la API. Verificá que esté corriendo.");

        Rebuild();
    }

    private void Rebuild()
    {
        var selectedId = SelectedPeriodo?.Id;
        var term = SearchText.Trim();

        var visibles = _todas.Where(periodo =>
            (!SoloActivos || periodo.Activo) &&
            (term.Length == 0 ||
             periodo.Anio.ToString().Contains(term, StringComparison.OrdinalIgnoreCase) ||
             EnumTextos.TipoPeriodo(periodo.Tipo).Contains(term, StringComparison.OrdinalIgnoreCase)));

        Periodos.Clear();
        foreach (var periodo in visibles)
            Periodos.Add(periodo);

        SelectedPeriodo = Periodos.FirstOrDefault(periodo => periodo.Id == selectedId);

        TotalCount = _todas.Count;
        VisibleCount = Periodos.Count;
        MostrarVacio = !IsBusy && Periodos.Count == 0;
    }
}
