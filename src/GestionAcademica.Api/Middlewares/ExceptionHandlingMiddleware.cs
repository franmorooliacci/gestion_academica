using System.Text.Json;
using FluentValidation;
using GestionAcademica.Domain.Exceptions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

// Nota: ArgumentException/JsonException se producen al deserializar un valor inválido
// (p. ej. un enum inexistente en el body). Se mapean a 400 en lugar de 500.

namespace GestionAcademica.Api.Middlewares;

/// <summary>Convierte excepciones de dominio/validación en ProblemDetails con el código HTTP adecuado.</summary>
public sealed class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            // Un conflicto de datos (FK, unicidad) es un error del cliente, no del servidor.
            if (ex is DbUpdateException)
                _logger.LogWarning(ex, "Conflicto al guardar: {Message}", ex.Message);
            else
                _logger.LogError(ex, "Error no controlado: {Message}", ex.Message);

            await WriteResponseAsync(context, ex);
        }
    }

    private static async Task WriteResponseAsync(HttpContext context, Exception ex)
    {
        var statusCode = ex switch
        {
            CredencialesInvalidasException => StatusCodes.Status401Unauthorized,
            AccesoDenegadoException => StatusCodes.Status403Forbidden,
            NotFoundException => StatusCodes.Status404NotFound,
            CupoExcedidoException => StatusCodes.Status409Conflict,
            ListaEsperaLlenaException => StatusCodes.Status409Conflict,
            CorrelativaIncumplidaException => StatusCodes.Status409Conflict,
            VentanaInscripcionCerradaException => StatusCodes.Status409Conflict,
            ReglaDeNegocioException => StatusCodes.Status400BadRequest,
            // Fallback para futuras subclases de DomainException que no requieran un código propio.
            DomainException => StatusCodes.Status400BadRequest,
            ValidationException => StatusCodes.Status400BadRequest,
            ArgumentException => StatusCodes.Status400BadRequest,
            JsonException => StatusCodes.Status400BadRequest,
            DbUpdateException => StatusCodes.Status409Conflict,
            _ => StatusCodes.Status500InternalServerError,
        };

        var problem = new ProblemDetails
        {
            Status = statusCode,
            Title = ex switch
            {
                ValidationException or ArgumentException or JsonException => "Solicitud inválida",
                DomainException => "Error de negocio",
                DbUpdateException => "Conflicto con los datos actuales",
                _ => "Error interno",
            },
            Detail = ex switch
            {
                ValidationException => "Uno o más campos son inválidos.",
                ArgumentException or JsonException => "El cuerpo de la solicitud contiene un valor inválido.",
                DomainException => ex.Message,
                DbUpdateException => "La operación no se puede completar porque entra en conflicto con datos existentes.",
                _ => "Ocurrió un error inesperado.",
            },
            Instance = context.Request.Path,
        };

        if (ex is ValidationException validationException)
        {
            problem.Extensions["errors"] = validationException.Errors
                .GroupBy(e => e.PropertyName)
                .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray());
        }

        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/problem+json";
        await context.Response.WriteAsync(JsonSerializer.Serialize(problem));
    }
}
