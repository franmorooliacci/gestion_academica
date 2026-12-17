using GestionAcademica.Web;
using GestionAcademica.Web.Services;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Microsoft.FluentUI.AspNetCore.Components;

var builder = WebAssemblyHostBuilder.CreateDefault(args);

builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

var baseUrl = builder.Configuration["Api:BaseUrl"] ?? "http://localhost:5125";
var apiUri = new Uri(baseUrl.TrimEnd('/') + "/");

builder.Services.AddFluentUIComponents();
builder.Services.AddAuthorizationCore();

// En WASM hay una sola sesión por pestaña. Debe ser singleton para que los
// DelegatingHandlers de HttpClientFactory (que resuelven desde su propio scope)
// vean el mismo JWT que la UI.
builder.Services.AddSingleton<SessionService>();
builder.Services.AddScoped<AuthenticationStateProvider, AuthStateProvider>();
builder.Services.AddTransient<NetworkExceptionHandler>();
builder.Services.AddTransient<AuthHeaderHandler>();
builder.Services.AddTransient<TokenRefreshHandler>();
builder.Services.AddTransient<ITokenRefreshService, TokenRefreshService>();

builder.Services.AddHttpClient<IAuthApi, AuthApi>(client => client.BaseAddress = apiUri)
    .AddHttpMessageHandler<NetworkExceptionHandler>();

// Validación pública de certificados: sin token, igual que el endpoint de la API.
builder.Services.AddHttpClient<IValidacionCertificadosApi, ValidacionCertificadosApi>(
        client => client.BaseAddress = apiUri)
    .AddHttpMessageHandler<NetworkExceptionHandler>();

AddAuthenticatedApi<ISessionApi, SessionApi>(builder.Services, apiUri);
AddAuthenticatedApi<ICuentaApi, CuentaApi>(builder.Services, apiUri);
AddAuthenticatedApi<IMateriasApi, MateriasApi>(builder.Services, apiUri);
AddAuthenticatedApi<IPeriodosApi, PeriodosApi>(builder.Services, apiUri);
AddAuthenticatedApi<IComisionesApi, ComisionesApi>(builder.Services, apiUri);
AddAuthenticatedApi<IExamenesApi, ExamenesApi>(builder.Services, apiUri);
AddAuthenticatedApi<IInscripcionesCarreraApi, InscripcionesCarreraApi>(builder.Services, apiUri);
AddAuthenticatedApi<IInscripcionesComisionApi, InscripcionesComisionApi>(builder.Services, apiUri);
AddAuthenticatedApi<IAsignacionesDocentesApi, AsignacionesDocentesApi>(builder.Services, apiUri);
AddAuthenticatedApi<ICertificadosApi, CertificadosApi>(builder.Services, apiUri);

await builder.Build().RunAsync();

static void AddAuthenticatedApi<TClient, TImplementation>(
    IServiceCollection services, Uri apiUri)
    where TClient : class
    where TImplementation : class, TClient
{
    services
        .AddHttpClient<TClient, TImplementation>(client => client.BaseAddress = apiUri)
        .AddHttpMessageHandler<NetworkExceptionHandler>()
        .AddHttpMessageHandler<TokenRefreshHandler>()
        .AddHttpMessageHandler<AuthHeaderHandler>();
}
