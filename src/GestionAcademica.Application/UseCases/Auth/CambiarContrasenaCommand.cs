using GestionAcademica.Application.Interfaces;
using GestionAcademica.Domain.Exceptions;
using GestionAcademica.Shared.Contracts.DTOs;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace GestionAcademica.Application.UseCases.Auth;

/// <summary>
/// Cambio de contraseña del propio usuario autenticado. Verifica la contraseña
/// actual, valida la nueva y la re-hashea con BCrypt.
/// </summary>
public sealed record CambiarContrasenaCommand(int IdPersona, CambiarContrasenaRequest Request)
    : IRequest<Unit>;

public sealed class CambiarContrasenaCommandHandler
    : IRequestHandler<CambiarContrasenaCommand, Unit>
{
    private readonly IApplicationDbContext _db;
    private readonly IPasswordHasher _hasher;

    public CambiarContrasenaCommandHandler(IApplicationDbContext db, IPasswordHasher hasher)
    {
        _db = db;
        _hasher = hasher;
    }

    public async Task<Unit> Handle(CambiarContrasenaCommand command, CancellationToken ct)
    {
        var persona = await _db.Personas
            .FirstOrDefaultAsync(p => p.IdPersona == command.IdPersona, ct)
            ?? throw new NotFoundException($"persona {command.IdPersona}");

        if (!_hasher.Verify(command.Request.ContrasenaActual, persona.PasswordHash))
            throw new ReglaDeNegocioException("La contraseña actual no es correcta.");

        if (string.Equals(
                command.Request.ContrasenaActual,
                command.Request.ContrasenaNueva,
                StringComparison.Ordinal))
            throw new ReglaDeNegocioException("La contraseña nueva debe ser distinta de la actual.");

        persona.PasswordHash = _hasher.Hash(command.Request.ContrasenaNueva);
        await _db.SaveChangesAsync(ct);

        return Unit.Value;
    }
}
