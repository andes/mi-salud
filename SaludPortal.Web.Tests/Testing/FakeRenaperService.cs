using XroadssAndesServices.DTOs.Renaper;
using XroadssAndesServices.Interfaces;

namespace SaludPortal.Web.Tests.Testing;

public sealed class FakeRenaperService : IXroadssRenaperService
{
    public Func<string, char, Task<VerificarUsuarioXroadssResponseDto?>>? VerificarUsuarioHandler { get; set; }
    public Exception? VerificarUsuarioException { get; set; }

    public Task<bool> ValidarConexionAsync() => Task.FromResult(true);

    public Task<VerificarUsuarioXroadssResponseDto?> VerificarUsuarioAsync(string dni, char sexo)
    {
        if (VerificarUsuarioException is not null)
            throw VerificarUsuarioException;

        if (VerificarUsuarioHandler is not null)
            return VerificarUsuarioHandler(dni, sexo);

        return Task.FromResult<VerificarUsuarioXroadssResponseDto?>(null);
    }
}