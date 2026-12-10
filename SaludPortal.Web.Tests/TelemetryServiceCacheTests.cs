using System.Security.Claims;
using AdminLogsServices.Configuration;
using AdminLogsServices.DTOs;
using AdminLogsServices.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.JSInterop;
using SaludPortal.Web.Services;

namespace SaludPortal.Web.Tests;

public class TelemetryServiceCacheTests
{
    [Fact]
    public async Task TrackClickAsync_encola_igual_si_Update_falla()
    {
        var queue = CreateQueue();
        var services = new ServiceCollection();
        services.AddSingleton(queue);
        var sp = services.BuildServiceProvider();

        var accessor = new HttpContextAccessor
        {
            HttpContext = CreateHttpContext("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa")
        };
        var telemetry = new TelemetryService(
            sp,
            new TestNavigationManager(),
            CreateClientContextService(accessor),
            new BrowserContextCache(new ThrowingMemoryCache(), accessor));

        await telemetry.TrackClickAsync("boton-login", "/login");

        Assert.True(queue.Reader.TryRead(out var item));
        Assert.Equal(IngestionKind.Telemetry, item.Kind);
        Assert.NotNull(item.Telemetry);
        Assert.Equal("click", item.Telemetry.EventType);
        Assert.Equal("/login", item.Telemetry.Route);
    }

    [Fact]
    public async Task TrackClickAsync_encola_con_SessionId_vacio()
    {
        var queue = CreateQueue();
        var services = new ServiceCollection();
        services.AddSingleton(queue);
        var sp = services.BuildServiceProvider();

        var accessor = new HttpContextAccessor { HttpContext = new DefaultHttpContext() };
        var cache = new BrowserContextCache(new MemoryCache(new MemoryCacheOptions()), accessor);
        var telemetry = new TelemetryService(
            sp,
            new TestNavigationManager(),
            CreateClientContextService(accessor),
            cache);

        await telemetry.TrackClickAsync("boton-login", "/login");

        Assert.True(queue.Reader.TryRead(out var item));
        Assert.NotNull(item.Telemetry);
        Assert.True(string.IsNullOrEmpty(item.Telemetry.SessionId));
    }

    private static AdminIngestionQueue CreateQueue() =>
        new(Options.Create(new AdminIngestionOptions { QueueCapacity = 16 }));

    private static ClientContextService CreateClientContextService(IHttpContextAccessor accessor)
    {
        var auth = new FixedAuthStateProvider(new ClaimsPrincipal(new ClaimsIdentity()));
        return new ClientContextService(accessor, new NullJsRuntime(), new UserContext(auth));
    }

    private static DefaultHttpContext CreateHttpContext(string sessionId)
    {
        var context = new DefaultHttpContext();
        context.Items[BrowserSession.ItemsKey] = sessionId;
        return context;
    }

    private sealed class TestNavigationManager : NavigationManager
    {
        public TestNavigationManager() => Initialize("https://localhost/", "https://localhost/");
    }

    private sealed class FixedAuthStateProvider(ClaimsPrincipal user) : AuthenticationStateProvider
    {
        public override Task<AuthenticationState> GetAuthenticationStateAsync() =>
            Task.FromResult(new AuthenticationState(user));
    }

    private sealed class NullJsRuntime : IJSRuntime
    {
        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args) => default;
        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args) => default;
    }

    private sealed class ThrowingMemoryCache : IMemoryCache
    {
        public ICacheEntry CreateEntry(object key) => throw new InvalidOperationException("fallo de prueba");
        public void Dispose() { }
        public void Remove(object key) { }
        public bool TryGetValue(object key, out object? value)
        {
            value = null;
            return false;
        }
    }
}