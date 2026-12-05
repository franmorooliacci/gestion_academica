using System.Text.Json;
using GestionAcademica.Shared.Contracts.Serialization;

namespace GestionAcademica.Web.Services;

/// <summary>
/// Opciones JSON de la API: enums como string y camelCase, igual que el escritorio.
/// Deben usarse en todas las llamadas HTTP del portal web.
/// </summary>
public static class ApiJson
{
    public static JsonSerializerOptions Options { get; } = Create();

    private static JsonSerializerOptions Create()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        options.Converters.Add(new JsonStringEnumMemberConverter());
        return options;
    }
}
