using GestionAcademica.Desktop.Views;
using Wpf.Ui.Controls;

namespace GestionAcademica.Desktop.Services;

/// <summary>
/// Contexto efímero que acompaña una navegación programática (p. ej. el id de la
/// persona cuyo perfil se quiere abrir). El ViewModel destino lo lee al inicializarse.
/// </summary>
public sealed class NavigationContext
{
    public int? PersonaId { get; set; }

    /// <summary>Comisión cuyos inscriptos se quieren consultar.</summary>
    public int? IdComision { get; set; }

    /// <summary>Mesa de examen cuyo acta se quiere consultar.</summary>
    public int? IdExamen { get; set; }
}

/// <summary>
/// Navegación programática dentro del shell. El <c>NavigationView</c> de WPF-UI solo
/// navega por tipo desde el menú, así que esta abstracción permite llevar además un
/// parámetro (el expediente de una persona) a la página destino.
/// </summary>
public interface INavigationService
{
    void Attach(INavigationView navigationView);

    bool NavigateTo(Type pageType, Action<NavigationContext>? configure = null);

    /// <summary>Abre el perfil del usuario autenticado.</summary>
    bool AbrirMiPerfil();

    /// <summary>Abre el expediente de una persona.</summary>
    bool AbrirPersona(int idPersona);

    /// <summary>Vuelve al listado de personas.</summary>
    bool AbrirPersonas();

    /// <summary>Vuelve al listado de comisiones.</summary>
    bool AbrirComisiones();

    /// <summary>Abre la consulta de inscriptos de una comisión.</summary>
    bool AbrirComisionInscriptos(int idComision);

    /// <summary>Vuelve al listado de mesas de examen.</summary>
    bool AbrirExamenes();

    /// <summary>Abre el acta de una mesa de examen.</summary>
    bool AbrirActa(int idExamen);

    NavigationContext Context { get; }
}

public sealed class NavigationService : INavigationService
{
    private INavigationView? _navigationView;

    public NavigationContext Context { get; } = new();

    public void Attach(INavigationView navigationView) => _navigationView = navigationView;

    public bool NavigateTo(Type pageType, Action<NavigationContext>? configure = null)
    {
        // Se limpia el contexto para que no se filtre el detalle anterior.
        Context.PersonaId = null;
        Context.IdComision = null;
        Context.IdExamen = null;
        configure?.Invoke(Context);

        return _navigationView?.Navigate(pageType) ?? false;
    }

    public bool AbrirMiPerfil() => NavigateTo(typeof(MiPerfilPage));

    public bool AbrirPersona(int idPersona)
        => NavigateTo(typeof(PersonaPerfilPage), context => context.PersonaId = idPersona);

    public bool AbrirPersonas() => NavigateTo(typeof(PersonasPage));

    public bool AbrirComisiones() => NavigateTo(typeof(ComisionesPage));

    public bool AbrirComisionInscriptos(int idComision)
        => NavigateTo(typeof(ComisionInscriptosPage), context => context.IdComision = idComision);

    public bool AbrirExamenes() => NavigateTo(typeof(ExamenesPage));

    public bool AbrirActa(int idExamen)
        => NavigateTo(typeof(ActaPage), context => context.IdExamen = idExamen);
}
