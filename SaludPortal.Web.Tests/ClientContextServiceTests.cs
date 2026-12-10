using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.JSInterop;
using SaludPortal.Web.Services;

namespace SaludPortal.Web.Tests;

public class ClientContextServiceTests
{
    [Fact]
    public async Task BuildClientContextPayloadAsync_circuito_desconectado_no_propaga_excepcion()
    {
        var accessor = new HttpContextAccessor { HttpContext = new DefaultHttpContext() };
        var auth = new FixedAuthStateProvider(new ClaimsPrincipal(new ClaimsIdentity()));
        var service = new ClientContextService(accessor, new DisconnectingJsRuntime(), new UserContext(auth));

        var payload = await service.BuildClientContextPayloadAsync();

        Assert.NotNull(payload);
        Assert.Null(payload.Latitude);
        Assert.Null(payload.Longitude);
        Assert.Null(payload.Browser);
    }

    private sealed class FixedAuthStateProvider(ClaimsPrincipal user) : AuthenticationStateProvider
    {
        public override Task<AuthenticationState> GetAuthenticationStateAsync() =>
            Task.FromResult(new AuthenticationState(user));
    }

    private sealed class DisconnectingJsRuntime : IJSRuntime
    {
        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args) =>
            throw new JSDisconnectedException("Circuit disconnected.");

        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args) =>
            throw new JSDisconnectedException("Circuit disconnected.");
    }
}